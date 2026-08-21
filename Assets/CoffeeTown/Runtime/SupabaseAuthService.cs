using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace CoffeeTown.Runtime
{
    public sealed class SupabaseAuthService : MonoBehaviour
    {
        public bool IsSignedIn => !string.IsNullOrEmpty(accessToken);
        public string DisplayName { get; private set; } = "게스트 바리스타";
        public string AvatarUrl { get; private set; } = string.Empty;
        public event Action AuthChanged;
        public event Action<int, int, int> ProgressLoaded;

        private string supabaseUrl = string.Empty;
        private string anonKey = string.Empty;
        private string accessToken = string.Empty;
        private string userId = string.Empty;

        private void Awake()
        {
            LoadConfiguration();
            accessToken = PlayerPrefs.GetString("coffee-town.access-token", string.Empty);
            Application.deepLinkActivated += HandleDeepLink;
            if (!string.IsNullOrEmpty(Application.absoluteURL))
            {
                HandleDeepLink(Application.absoluteURL);
            }

            if (IsSignedIn)
            {
                StartCoroutine(LoadProfile());
            }
        }

        private void OnDestroy()
        {
            Application.deepLinkActivated -= HandleDeepLink;
        }

        public bool SignIn(string provider)
        {
            if (string.IsNullOrEmpty(supabaseUrl) || string.IsNullOrEmpty(anonKey))
            {
                return false;
            }

            var redirect = UnityWebRequest.EscapeURL("coffeetown://auth/callback");
            Application.OpenURL($"{supabaseUrl}/auth/v1/authorize?provider={provider}&redirect_to={redirect}");
            return true;
        }

        public void SignOut()
        {
            accessToken = string.Empty;
            DisplayName = "게스트 바리스타";
            AvatarUrl = string.Empty;
            PlayerPrefs.DeleteKey("coffee-town.access-token");
            AuthChanged?.Invoke();
        }

        public void SaveProgress(int gold, int experience, int level)
        {
            if (IsSignedIn && !string.IsNullOrEmpty(userId))
            {
                StartCoroutine(UpdateProgress(gold, experience, level));
            }
        }

        private void HandleDeepLink(string url)
        {
            var hashIndex = url.IndexOf('#');
            if (hashIndex < 0)
            {
                return;
            }

            var values = ParseQuery(url.Substring(hashIndex + 1));
            if (!values.TryGetValue("access_token", out accessToken) || string.IsNullOrEmpty(accessToken))
            {
                return;
            }

            PlayerPrefs.SetString("coffee-town.access-token", accessToken);
            PlayerPrefs.Save();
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

                AuthChanged?.Invoke();
                StartCoroutine(LoadProgress());
            }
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
            var endpoint = $"{supabaseUrl}/rest/v1/user_progress?user_id=eq.{UnityWebRequest.EscapeURL(userId)}";
            var json = JsonUtility.ToJson(new ProgressRow { gold = gold, xp = experience, level = level });
            using (var request = new UnityWebRequest(endpoint, "PATCH"))
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Prefer", "return=minimal");
                AddApiHeaders(request);
                yield return request.SendWebRequest();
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
