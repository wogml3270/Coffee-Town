using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using CoffeeTown.Core;

namespace CoffeeTown.Runtime
{
    public sealed class SupabaseAuthService : MonoBehaviour
    {
        public bool IsSignedIn => !string.IsNullOrEmpty(accessToken);
        public string DisplayName { get; private set; } = "게스트 바리스타";
        public string AvatarUrl { get; private set; } = string.Empty;
        public bool IsCloudSyncing { get; private set; }
        public event Action AuthChanged;
        public event Action CloudDataLoaded;
        public event Action<int, int, int> ProgressLoaded;
        public event Action<string, int> UpgradeLoaded;
        public event Action<UpgradeDefinition> UpgradeDefinitionLoaded;

        private string supabaseUrl = string.Empty;
        private string anonKey = string.Empty;
        private string accessToken = string.Empty;
        private string refreshToken = string.Empty;
        private string userId = string.Empty;
        private int pendingGuestGold = -1;
        private int pendingGuestExperience = -1;
        private int pendingGuestLevel = -1;
        private int lastSettledSessionId = -1;
#if UNITY_EDITOR
        private const string EditorRedirectUrl = "http://127.0.0.1:54321/auth/callback";
        private readonly object editorCallbackLock = new object();
        private HttpListener editorOAuthListener;
        private string pendingEditorCallback = string.Empty;
#endif

        private void Awake()
        {
            LoadConfiguration();
            accessToken = PlayerPrefs.GetString("coffee-town.access-token", string.Empty);
            refreshToken = PlayerPrefs.GetString("coffee-town.refresh-token", string.Empty);
            Application.deepLinkActivated += HandleDeepLink;
            if (!string.IsNullOrEmpty(Application.absoluteURL))
            {
                HandleDeepLink(Application.absoluteURL);
            }

            if (IsSignedIn)
            {
                IsCloudSyncing = true;
                StartCoroutine(LoadProfile());
            }
        }

        private void OnDestroy()
        {
            Application.deepLinkActivated -= HandleDeepLink;
#if UNITY_EDITOR
            StopEditorOAuthListener();
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR
            string callback = null;
            lock (editorCallbackLock)
            {
                if (!string.IsNullOrEmpty(pendingEditorCallback))
                {
                    callback = pendingEditorCallback;
                    pendingEditorCallback = string.Empty;
                }
            }

            if (!string.IsNullOrEmpty(callback))
            {
                HandleDeepLink(callback);
            }
#endif
        }

        public bool SignIn(string provider)
        {
            if (string.IsNullOrEmpty(supabaseUrl) || string.IsNullOrEmpty(anonKey))
            {
                return false;
            }

#if UNITY_EDITOR
            if (!StartEditorOAuthListener())
            {
                return false;
            }
            var redirectUrl = EditorRedirectUrl;
#else
            var redirectUrl = "coffeetown://auth/callback";
#endif
            var redirect = UnityWebRequest.EscapeURL(redirectUrl);
            Application.OpenURL($"{supabaseUrl}/auth/v1/authorize?provider={provider}&redirect_to={redirect}");
            return true;
        }

#if UNITY_EDITOR
        private bool StartEditorOAuthListener()
        {
            StopEditorOAuthListener();
            try
            {
                editorOAuthListener = new HttpListener();
                editorOAuthListener.Prefixes.Add("http://127.0.0.1:54321/");
                editorOAuthListener.Start();
                editorOAuthListener.BeginGetContext(HandleEditorOAuthRequest, null);
                Debug.Log($"[CoffeeTown.Auth] Editor OAuth callback listening at {EditorRedirectUrl}");
                return true;
            }
            catch (Exception exception)
            {
                StopEditorOAuthListener();
                Debug.LogError($"[CoffeeTown.Auth] Could not start the Editor OAuth callback listener: {exception.Message}");
                return false;
            }
        }

        private void StopEditorOAuthListener()
        {
            if (editorOAuthListener == null) return;
            try
            {
                editorOAuthListener.Stop();
                editorOAuthListener.Close();
            }
            catch (Exception)
            {
                // The listener may already be disposed while Unity exits Play Mode.
            }
            editorOAuthListener = null;
        }

        private void HandleEditorOAuthRequest(IAsyncResult result)
        {
            HttpListenerContext context;
            try
            {
                if (editorOAuthListener == null || !editorOAuthListener.IsListening) return;
                context = editorOAuthListener.EndGetContext(result);
                if (editorOAuthListener.IsListening)
                {
                    editorOAuthListener.BeginGetContext(HandleEditorOAuthRequest, null);
                }
            }
            catch (Exception)
            {
                return;
            }

            var path = context.Request.Url != null ? context.Request.Url.AbsolutePath : string.Empty;
            if (path == "/auth/callback")
            {
                const string bridgePage = "<!doctype html><meta charset=\"utf-8\"><title>Coffee Town Login</title>" +
                    "<body style=\"font-family:sans-serif;background:#171216;color:#fff;text-align:center;padding:64px\">" +
                    "<h1>Coffee Town</h1><p>로그인 정보를 게임으로 전달하고 있습니다.</p>" +
                    "<script>location.replace('http://127.0.0.1:54321/auth/token?'+location.hash.slice(1))</script></body>";
                WriteEditorOAuthResponse(context.Response, bridgePage);
                return;
            }

            if (path == "/auth/token")
            {
                var query = context.Request.Url != null ? context.Request.Url.Query.TrimStart('?') : string.Empty;
                lock (editorCallbackLock)
                {
                    pendingEditorCallback = "coffeetown://auth/callback#" + query;
                }
                WriteEditorOAuthResponse(context.Response,
                    "<!doctype html><meta charset=\"utf-8\"><title>Coffee Town Login</title>" +
                    "<body style=\"font-family:sans-serif;background:#171216;color:#fff;text-align:center;padding:64px\">" +
                    "<h1>로그인 완료</h1><p>Unity로 돌아가세요. 이 창은 닫아도 됩니다.</p></body>");
                StopEditorOAuthListener();
                return;
            }

            context.Response.StatusCode = 404;
            context.Response.Close();
        }

        private static void WriteEditorOAuthResponse(HttpListenerResponse response, string html)
        {
            var bytes = Encoding.UTF8.GetBytes(html);
            response.StatusCode = 200;
            response.ContentType = "text/html; charset=utf-8";
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes, 0, bytes.Length);
            response.OutputStream.Close();
        }
#endif

        public void SetGuestProgress(int gold, int experience, int level)
        {
            pendingGuestGold = Mathf.Max(0, gold);
            pendingGuestExperience = Mathf.Max(0, experience);
            pendingGuestLevel = Mathf.Max(1, level);
        }

        public void SignOut()
        {
            accessToken = string.Empty;
            userId = string.Empty;
            IsCloudSyncing = false;
            DisplayName = "게스트 바리스타";
            AvatarUrl = string.Empty;
            PlayerPrefs.DeleteKey("coffee-town.access-token");
            PlayerPrefs.DeleteKey("coffee-town.refresh-token");
            PlayerPrefs.Save();
            AuthChanged?.Invoke();
        }

        public bool SaveSessionSettlement(int sessionId, int gold, int experience, int level)
        {
            if (sessionId <= 0) return false;
            if (!IsSignedIn || string.IsNullOrEmpty(userId))
            {
                SetGuestProgress(gold, experience, level);
                return false;
            }
            if (sessionId == lastSettledSessionId) return false;
            lastSettledSessionId = sessionId;
            StartCoroutine(UpdateProgress(gold, experience, level));
            return true;
        }

        public void SaveUpgrade(string upgradeId, int level)
        {
            if (IsSignedIn && !string.IsNullOrEmpty(userId) && !string.IsNullOrWhiteSpace(upgradeId))
            {
                StartCoroutine(UpsertUpgrade(upgradeId, Mathf.Max(0, level)));
            }
        }

        private void HandleDeepLink(string url)
        {
            var hashIndex = url.IndexOf('#');
            var queryIndex = url.IndexOf('?');
            var payloadIndex = hashIndex >= 0 ? hashIndex : queryIndex;
            if (payloadIndex < 0)
            {
                return;
            }

            var values = ParseQuery(url.Substring(payloadIndex + 1));
            if (values.TryGetValue("error_description", out var errorDescription))
            {
                Debug.LogError($"[CoffeeTown.Auth] OAuth callback failed: {errorDescription}");
                return;
            }
            if (!values.TryGetValue("access_token", out accessToken) || string.IsNullOrEmpty(accessToken))
            {
                if (values.ContainsKey("code")) Debug.LogError("[CoffeeTown.Auth] PKCE code callback is not supported by the native REST flow. Configure the Supabase redirect as coffeetown://auth/callback.");
                return;
            }

            values.TryGetValue("refresh_token", out refreshToken);

            PlayerPrefs.SetString("coffee-town.access-token", accessToken);
            if (!string.IsNullOrEmpty(refreshToken)) PlayerPrefs.SetString("coffee-town.refresh-token", refreshToken);
            PlayerPrefs.Save();
            IsCloudSyncing = true;
            StartCoroutine(LoadProfile());
        }

        private IEnumerator LoadProfile()
        {
            using (var request = UnityWebRequest.Get($"{supabaseUrl}/auth/v1/user"))
            {
                request.SetRequestHeader("apikey", anonKey);
                request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    IsCloudSyncing = false;
                    Debug.LogError($"[CoffeeTown.Auth] Profile load failed: {request.error} {request.downloadHandler.text}");
                    yield break;
                }

                var profile = JsonUtility.FromJson<AuthUser>(request.downloadHandler.text);
                if (profile != null)
                {
                    userId = profile.id ?? string.Empty;
                    if (profile.user_metadata != null)
                    {
                        DisplayName = FirstNonEmpty(profile.user_metadata.full_name, profile.user_metadata.name, "Coffee Town 바리스타");
                        AvatarUrl = profile.user_metadata.avatar_url ?? string.Empty;
                    }
                }

                // Progress and upgrades are deliberately loaded in order. The front end
                // must not render stale PlayerPrefs data as if cloud hydration completed.
                yield return MergeAndLoadProgress();
                yield return LoadUpgradeCatalog();
                yield return LoadUpgrades();
                IsCloudSyncing = false;
                AuthChanged?.Invoke();
                CloudDataLoaded?.Invoke();
            }
        }

        private IEnumerator LoadUpgrades()
        {
            var endpoint = $"{supabaseUrl}/rest/v1/user_upgrades?user_id=eq.{UnityWebRequest.EscapeURL(userId)}&select=upgrade_id,level";
            using (var request = UnityWebRequest.Get(endpoint))
            {
                AddApiHeaders(request);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[CoffeeTown.Auth] Upgrade load failed: {request.error} {request.downloadHandler.text}");
                    yield break;
                }
                var wrapped = JsonUtility.FromJson<UpgradeRows>($"{{\"rows\":{request.downloadHandler.text}}}");
                if (wrapped == null || wrapped.rows == null) yield break;
                foreach (var row in wrapped.rows) UpgradeLoaded?.Invoke(row.upgrade_id, row.level);
            }
        }

        private IEnumerator LoadUpgradeCatalog()
        {
            var endpoint = $"{supabaseUrl}/rest/v1/upgrades?select=id,station_id,name,description,effect_type,effect_value,max_level,base_cost,cost_multiplier,unlock_level&order=unlock_level.asc";
            using (var request = UnityWebRequest.Get(endpoint))
            {
                AddApiHeaders(request);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[CoffeeTown.Auth] Upgrade catalog load failed: {request.error} {request.downloadHandler.text}");
                    yield break;
                }
                var wrapped = JsonUtility.FromJson<UpgradeDefinitionRows>($"{{\"rows\":{request.downloadHandler.text}}}");
                if (wrapped == null || wrapped.rows == null) yield break;
                foreach (var definition in wrapped.rows) UpgradeDefinitionLoaded?.Invoke(definition);
            }
        }

        private IEnumerator UpsertUpgrade(string upgradeId, int level)
        {
            var endpoint = $"{supabaseUrl}/rest/v1/user_upgrades?on_conflict=user_id,upgrade_id";
            var escapedId = EscapeJson(upgradeId);
            var body = $"{{\"user_id\":\"{userId}\",\"upgrade_id\":\"{escapedId}\",\"level\":{level}}}";
            using (var request = new UnityWebRequest(endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=minimal");
                AddApiHeaders(request);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) Debug.LogError($"[CoffeeTown.Auth] Upgrade upsert failed: {request.error} {request.downloadHandler.text}");
            }
        }

        private IEnumerator MergeAndLoadProgress()
        {
            if (pendingGuestGold < 0)
            {
                yield return LoadProgress();
                yield break;
            }

            var endpoint = $"{supabaseUrl}/rest/v1/user_progress?user_id=eq.{UnityWebRequest.EscapeURL(userId)}&select=gold,xp,level";
            var remoteGold = 0;
            var remoteExperience = 0;
            var remoteLevel = 1;
            using (var request = UnityWebRequest.Get(endpoint))
            {
                AddApiHeaders(request);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    var wrapped = JsonUtility.FromJson<ProgressRows>($"{{\"rows\":{request.downloadHandler.text}}}");
                    if (wrapped != null && wrapped.rows != null && wrapped.rows.Length > 0)
                    {
                        remoteGold = wrapped.rows[0].gold;
                        remoteExperience = wrapped.rows[0].xp;
                        remoteLevel = wrapped.rows[0].level;
                    }
                }
            }

            yield return UpsertProgress(
                Mathf.Max(remoteGold, pendingGuestGold),
                Mathf.Max(remoteExperience, pendingGuestExperience),
                Mathf.Max(remoteLevel, pendingGuestLevel));
            pendingGuestGold = pendingGuestExperience = pendingGuestLevel = -1;
            yield return LoadProgress();
        }

        private IEnumerator LoadProgress()
        {
            var endpoint = $"{supabaseUrl}/rest/v1/user_progress?user_id=eq.{UnityWebRequest.EscapeURL(userId)}&select=gold,xp,level";
            using (var request = UnityWebRequest.Get(endpoint))
            {
                AddApiHeaders(request);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) yield break;
                var wrapped = JsonUtility.FromJson<ProgressRows>($"{{\"rows\":{request.downloadHandler.text}}}");
                if (wrapped != null && wrapped.rows != null && wrapped.rows.Length > 0)
                {
                    ProgressLoaded?.Invoke(wrapped.rows[0].gold, wrapped.rows[0].xp, wrapped.rows[0].level);
                }
            }
        }

        private IEnumerator UpdateProgress(int gold, int experience, int level)
        {
            yield return UpsertProgress(gold, experience, level);
        }

        private IEnumerator UpsertProgress(int gold, int experience, int level)
        {
            var endpoint = $"{supabaseUrl}/rest/v1/user_progress?on_conflict=user_id";
            var body = $"{{\"user_id\":\"{userId}\",\"gold\":{gold},\"xp\":{experience},\"level\":{level}}}";
            using (var request = new UnityWebRequest(endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=minimal");
                AddApiHeaders(request);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success) Debug.LogError($"[CoffeeTown.Auth] Progress upsert failed: {request.error} {request.downloadHandler.text}");
            }
        }

        private void AddApiHeaders(UnityWebRequest request)
        {
            request.SetRequestHeader("apikey", anonKey);
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
        }

        private void LoadConfiguration()
        {
            supabaseUrl = Environment.GetEnvironmentVariable("VITE_SUPABASE_URL") ?? string.Empty;
            anonKey = Environment.GetEnvironmentVariable("VITE_SUPABASE_ANON_KEY") ?? string.Empty;
            var bundled = Resources.Load<TextAsset>("supabase-config");
            if (string.IsNullOrEmpty(supabaseUrl) && bundled != null)
            {
                var config = JsonUtility.FromJson<RuntimeAuthConfig>(bundled.text);
                supabaseUrl = config != null ? config.url : string.Empty;
                anonKey = config != null ? config.anonKey : string.Empty;
            }
            if (!string.IsNullOrEmpty(supabaseUrl))
            {
                return;
            }

            var candidates = new[]
            {
                Path.Combine(Directory.GetCurrentDirectory(), "legacy-web", ".env"),
                Path.Combine(Application.dataPath, "..", "legacy-web", ".env")
            };
            foreach (var path in candidates)
            {
                if (!File.Exists(path)) continue;
                foreach (var line in File.ReadAllLines(path))
                {
                    var separator = line.IndexOf('=');
                    if (separator <= 0) continue;
                    var key = line.Substring(0, separator).Trim();
                    var value = line.Substring(separator + 1).Trim().Trim('"');
                    if (key == "VITE_SUPABASE_URL") supabaseUrl = value;
                    if (key == "VITE_SUPABASE_ANON_KEY") anonKey = value;
                }
                break;
            }
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            var values = new Dictionary<string, string>();
            foreach (var pair in query.Split('&'))
            {
                var separator = pair.IndexOf('=');
                if (separator <= 0) continue;
                values[Uri.UnescapeDataString(pair.Substring(0, separator))] =
                    Uri.UnescapeDataString(pair.Substring(separator + 1));
            }
            return values;
        }

        private static string FirstNonEmpty(string first, string second, string fallback)
        {
            if (!string.IsNullOrWhiteSpace(first)) return first;
            return !string.IsNullOrWhiteSpace(second) ? second : fallback;
        }

        private static string EscapeJson(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

        [Serializable]
        private sealed class AuthUser
        {
            public string id;
            public UserMetadata user_metadata;
        }

        [Serializable]
        private sealed class ProgressRows
        {
            public ProgressRow[] rows;
        }

        [Serializable]
        private sealed class ProgressRow
        {
            public int gold;
            public int xp;
            public int level;
        }

        [Serializable]
        private sealed class UpgradeRows
        {
            public UpgradeRow[] rows;
        }

        [Serializable]
        private sealed class UpgradeDefinitionRows
        {
            public UpgradeDefinition[] rows;
        }

        [Serializable]
        private sealed class UpgradeRow
        {
            public string upgrade_id;
            public int level;
        }

        [Serializable]
        private sealed class UserMetadata
        {
            public string full_name;
            public string name;
            public string avatar_url;
        }

        [Serializable]
        private sealed class RuntimeAuthConfig
        {
            public string url;
            public string anonKey;
        }
    }
}
