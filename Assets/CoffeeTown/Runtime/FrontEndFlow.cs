using System.Collections;
using System;
using UnityEngine;
using UnityEngine.Networking;
using CoffeeTown.Core;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class FrontEndFlow : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(39, 28, 31, 255);
        private static readonly Color Cream = new Color32(255, 235, 202, 255);
        private static readonly Color Coral = new Color32(231, 111, 86, 255);
        private static readonly Color Sage = new Color32(76, 105, 75, 255);

        private Font font;
        private Canvas gameCanvas;
        private Canvas menuCanvas;
        private RectTransform root;
        private ShiftController shift;
        private SupabaseAuthService auth;
        private Texture background;
        private string notice = string.Empty;
        private bool settingsOpenedInGame;
        private int selectedStage = 1;

        public void Configure(Canvas gameplayCanvas, ShiftController controller, Font interfaceFont, Texture backgroundTexture)
        {
            gameCanvas = gameplayCanvas;
            shift = controller;
            font = interfaceFont;
            background = backgroundTexture;
            auth = gameObject.AddComponent<SupabaseAuthService>();
            auth.AuthChanged += ShowHub;
            auth.ProgressLoaded += shift.ApplyPersistentProgress;
            auth.UpgradeLoaded += shift.ApplyPersistentUpgrade;
            shift.ShiftFinished += ShowResult;
            CreateMenuCanvas();
            ShowTitle();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-stage") >= 0)
            {
                StartCoroutine(OpenQaStage());
            }
        }

        private IEnumerator OpenQaStage()
        {
            yield return null;
            StartStage(Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-playthrough") >= 0 ? 5 : 1);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-settings") >= 0)
            {
                OpenSettingsFromGame();
                yield return new WaitForSecondsRealtime(.5f);
                ScreenCapture.CaptureScreenshot("/private/tmp/coffee-town-settings.png");
                yield return new WaitForSecondsRealtime(.8f);
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-playthrough") >= 0)
            {
                gameObject.AddComponent<QaPlaythroughDriver>().Begin(shift);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-capture") >= 0)
            {
                yield return new WaitForSeconds(1f);
                ScreenCapture.CaptureScreenshot("/private/tmp/coffee-town-layout.png");
                yield return new WaitForSeconds(1f);
                Application.Quit();
            }
        }

        private void OnDestroy()
        {
            if (auth != null) auth.AuthChanged -= ShowHub;
            if (auth != null && shift != null) auth.ProgressLoaded -= shift.ApplyPersistentProgress;
            if (auth != null && shift != null) auth.UpgradeLoaded -= shift.ApplyPersistentUpgrade;
            if (shift != null) shift.ShiftFinished -= ShowResult;
        }

        public void ExitShift()
        {
            shift.AbortShift();
            ShowHub();
        }

        private void CreateMenuCanvas()
        {
            var target = new GameObject("Front End UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            target.transform.SetParent(transform, false);
            menuCanvas = target.GetComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 20;
            var scaler = target.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            root = target.GetComponent<RectTransform>();
        }

        private void ShowTitle()
        {
            ResetScreen();
            AddBackdrop();
            Panel(new Vector2(0, 365), new Vector2(1920, 350), new Color32(26, 18, 22, 190));
            Label("COFFEE TOWN", new Vector2(0, 405), new Vector2(900, 110), 76, Cream, FontStyle.Bold);
            Label("첫 출근 · 낡은 동네 카페를 다시 열어 보세요", new Vector2(0, 315), new Vector2(800, 50), 27, Color.white, FontStyle.Normal);
            Panel(new Vector2(0, -380), new Vector2(1920, 320), new Color32(26, 18, 22, 220));
            Button("카페 문 열기 · 게스트 체험", new Vector2(0, -300), new Vector2(620, 86), Coral, ShowHub);
            Button("카카오 로그인", new Vector2(-210, -410), new Vector2(380, 66), new Color32(254, 229, 0, 255), () => StartAuth("kakao"), Ink);
            Button("Google 로그인", new Vector2(210, -410), new Vector2(380, 66), Color.white, () => StartAuth("google"), Ink);
            Button("설정", new Vector2(720, -455), new Vector2(210, 58), new Color32(74, 61, 64, 245), ShowSettings);
            Label(string.IsNullOrEmpty(notice) ? "로그인하면 성장 데이터와 상점 구매가 저장됩니다" : notice,
                new Vector2(0, -485), new Vector2(760, 45), 18, Cream, FontStyle.Normal);
        }

        private void ShowHub()
        {
            ResetScreen();
            AddBackdrop();
            Panel(new Vector2(0, 465), new Vector2(1920, 150), new Color32(26, 18, 22, 220));
            var hubAvatar = new GameObject("Hub Avatar", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Rect(hubAvatar.rectTransform, new Vector2(-900, 475), new Vector2(72, 72));
            hubAvatar.color = new Color32(210, 176, 146, 255);
            if (auth.IsSignedIn && !string.IsNullOrEmpty(auth.AvatarUrl)) StartCoroutine(LoadAvatar(hubAvatar, auth.AvatarUrl));
            Label(auth.IsSignedIn ? $"{auth.DisplayName}의 COFFEE TOWN" : "COFFEE TOWN · GUEST", new Vector2(-520, 475), new Vector2(750, 60), 36, Cream, FontStyle.Bold);
            Label($"CAFE Lv.{shift.Level}   ·   {shift.Gold} G", new Vector2(580, 475), new Vector2(520, 55), 27, Coral, FontStyle.Bold);
            var hero = Panel(new Vector2(-500, 35), new Vector2(720, 420), new Color32(35, 25, 29, 235));
            hero.gameObject.AddComponent<UiMotion>().Configure(false, .04f);
            Label("CHAPTER 1", new Vector2(-500, 180), new Vector2(560, 38), 19, Coral, FontStyle.Bold);
            Label("동네 카페의 아침", new Vector2(-500, 120), new Vector2(620, 62), 39, Cream, FontStyle.Bold);
            Label("주문을 완성하고 카페 레벨을 올려\n새로운 영업 스테이지를 해금하세요.", new Vector2(-500, 35), new Vector2(600, 80), 21, Color.white, FontStyle.Normal);
            Button("영업 스테이지 선택", new Vector2(-500, -105), new Vector2(520, 78), Coral, ShowStages);
            var progressCard = Panel(new Vector2(430, 120), new Vector2(660, 250), new Color32(255, 238, 204, 242));
            progressCard.gameObject.AddComponent<UiMotion>().Configure(false, .1f);
            Label($"CAFE LEVEL {shift.Level}", new Vector2(430, 190), new Vector2(560, 45), 27, Ink, FontStyle.Bold);
            Label($"XP {shift.Experience} / {shift.Level * 100}", new Vector2(430, 135), new Vector2(520, 35), 18, Ink, FontStyle.Normal);
            ProgressBar(new Vector2(430, 80), new Vector2(520, 20), StageProgression.LevelProgress(shift.Experience, shift.Level), Coral);
            Button("설비 업그레이드", new Vector2(280, -90), new Vector2(300, 72), Sage, ShowShop);
            Button("바리스타 기록", new Vector2(590, -90), new Vector2(300, 72), new Color32(101, 78, 71, 255), ShowProfile);
            Button("설정", new Vector2(820, 475), new Vector2(170, 54), new Color32(74, 61, 64, 245), ShowSettings);
            Label($"다음 스테이지 해금까지 CAFE Lv.{Mathf.Min(5, shift.Level + 1)}", new Vector2(430, -175), new Vector2(620, 40), 19, Cream, FontStyle.Normal);
            if (!auth.IsSignedIn) Button("진행 저장 연결", new Vector2(520, -215), new Vector2(390, 60), Cream, ShowTitle, Ink);
        }

        private void ShowStages()
        {
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(1510, 900), new Color32(28, 20, 24, 247));
            Label("CHAPTER 1 · STAGE SELECT", new Vector2(0, 390), new Vector2(850, 65), 42, Cream, FontStyle.Bold);
            Label("레벨을 올려 다음 영업을 해금하세요", new Vector2(0, 335), new Vector2(700, 40), 20, Coral, FontStyle.Normal);
            for (var index = 1; index <= StageProgression.Count; index++)
            {
                var column = (index - 1) % 3;
                var row = (index - 1) / 3;
                StageCard(StageProgression.Get(index), new Vector2(-440 + column * 440, 120 - row * 285), StageProgression.IsUnlocked(index, shift.Level));
            }
            Button("카페로 돌아가기", new Vector2(0, -395), new Vector2(380, 58), Sage, ShowHub);
        }

        private void StageCard(StageDefinition stage, Vector2 position, bool unlocked)
        {
            var card = Panel(position, new Vector2(390, 250), unlocked ? new Color32(255, 238, 204, 248) : new Color32(66, 57, 60, 248));
            card.gameObject.AddComponent<UiMotion>().Configure(false, stage.Number * .045f);
            Label($"STAGE {stage.Number}", position + new Vector2(0, 88), new Vector2(330, 32), 17, unlocked ? Coral : Color.gray, FontStyle.Bold);
            Label(stage.Title, position + new Vector2(0, 45), new Vector2(350, 44), 27, unlocked ? Ink : Cream, FontStyle.Bold);
            Label($"{stage.Subtitle}\n주문 {stage.TargetOrders}건 · {Mathf.RoundToInt(stage.DurationSeconds / 60f)}분", position + new Vector2(0, -15), new Vector2(350, 72), 17, unlocked ? Ink : Color.gray, FontStyle.Normal);
            if (unlocked) Button("영업 시작", position + new Vector2(0, -88), new Vector2(230, 48), Coral, () => StartStage(stage.Number));
            else Label($"CAFE Lv.{stage.RequiredLevel} 필요", position + new Vector2(0, -88), new Vector2(280, 42), 17, Color.gray, FontStyle.Bold);
        }

        private void StartStage(int stageNumber = 1)
        {
            selectedStage = stageNumber;
            Time.timeScale = 1f;
            menuCanvas.gameObject.SetActive(false);
            gameCanvas.gameObject.SetActive(true);
            shift.BeginShift(selectedStage);
        }

        public void OpenSettingsFromGame()
        {
            settingsOpenedInGame = true;
            Time.timeScale = 0f;
            ShowSettings();
        }

        private void ShowSettings()
        {
            var fromGame = settingsOpenedInGame;
            if (fromGame)
            {
                ClearMenu(false);
                Panel(Vector2.zero, new Vector2(1920, 1080), new Color32(20, 14, 17, 160));
            }
            else
            {
                ResetScreen();
                AddBackdrop();
            }
            Panel(Vector2.zero, new Vector2(640, 540), new Color32(255, 235, 202, 255));
            Panel(Vector2.zero, new Vector2(620, 520), new Color32(45, 33, 32, 252));
            Label("설정", new Vector2(0, 205), new Vector2(500, 54), 34, Cream, FontStyle.Bold);
            Label("배경 음악", new Vector2(-205, 95), new Vector2(150, 40), 21, Color.white, FontStyle.Bold);
            AddVolumeSlider(new Vector2(40, 95), GameAudio.Instance != null ? GameAudio.Instance.MusicVolume : .45f,
                value => GameAudio.Instance?.SetMusicVolume(value));
            AddMuteButton(new Vector2(240, 95), true);
            Label("효과음", new Vector2(-205, -25), new Vector2(150, 40), 21, Color.white, FontStyle.Bold);
            AddVolumeSlider(new Vector2(40, -25), GameAudio.Instance != null ? GameAudio.Instance.EffectsVolume : .75f,
                value => GameAudio.Instance?.SetEffectsVolume(value));
            AddMuteButton(new Vector2(240, -25), false);
            Label("설정은 자동으로 저장됩니다", new Vector2(0, -105), new Vector2(420, 32), 16, new Color32(198, 181, 168, 255), FontStyle.Normal);
            Button(fromGame ? "계속하기" : "돌아가기", new Vector2(0, -195), new Vector2(300, 58), Sage, () => CloseSettings(fromGame));
        }

        private void AddVolumeSlider(Vector2 position, float value, UnityEngine.Events.UnityAction<float> changed)
        {
            var sliderObject = new GameObject("Volume Slider", typeof(RectTransform), typeof(Slider));
            var slider = sliderObject.GetComponent<Slider>();
            Rect(slider.GetComponent<RectTransform>(), position, new Vector2(260, 42));
            var track = new GameObject("Track", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            track.rectTransform.SetParent(slider.transform, false);
            track.rectTransform.anchorMin = new Vector2(0, .40f); track.rectTransform.anchorMax = new Vector2(1, .60f);
            track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;
            track.color = new Color32(89, 73, 75, 255);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(slider.transform, false); fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(10, 0); fillArea.offsetMax = new Vector2(-10, 0);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.rectTransform.SetParent(fillArea, false);
            fill.rectTransform.anchorMin = new Vector2(0f, .34f); fill.rectTransform.anchorMax = new Vector2(1f, .66f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.color = Coral;
            var handleArea = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(slider.transform, false); handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            handle.rectTransform.SetParent(handleArea, false);
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(.5f, .5f);
            handle.rectTransform.sizeDelta = new Vector2(22, 32); handle.color = Cream;
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = value; slider.onValueChanged.AddListener(changed);
        }

        private void AddMuteButton(Vector2 position, bool music)
        {
            var muted = music ? GameAudio.Instance != null && GameAudio.Instance.MusicMuted : GameAudio.Instance != null && GameAudio.Instance.EffectsMuted;
            Button(muted ? "켜기" : "끄기", position, new Vector2(90, 44), muted ? Sage : new Color32(101, 78, 71, 255), () => {
                if (music) GameAudio.Instance?.SetMusicMuted(!GameAudio.Instance.MusicMuted);
                else GameAudio.Instance?.SetEffectsMuted(!GameAudio.Instance.EffectsMuted);
                ShowSettings();
            });
        }

        private void CloseSettings(bool returnToGame)
        {
            settingsOpenedInGame = false;
            Time.timeScale = 1f;
            if (returnToGame)
            {
                menuCanvas.gameObject.SetActive(false);
                gameCanvas.gameObject.SetActive(true);
                return;
            }
            ShowHub();
        }

        private void ShowResult(bool success, int gold, int experience)
        {
            if (success) auth.SaveProgress(shift.Gold, shift.Experience, shift.Level);
            gameCanvas.gameObject.SetActive(false);
            menuCanvas.gameObject.SetActive(true);
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(760, 650), new Color32(35, 25, 29, 245));
            Label(success ? "SHIFT COMPLETE" : "SHIFT FAILED", new Vector2(0, 220), new Vector2(680, 70), 46, success ? Cream : Coral, FontStyle.Bold);
            selectedStage = shift.CurrentStage;
            var stage = StageProgression.Get(selectedStage);
            var stars = success ? StageProgression.Stars(shift.RemainingSeconds, stage.DurationSeconds) : 0;
            Label(success ? $"STAGE {selectedStage} · {new string('★', stars)}{new string('☆', 3 - stars)}" : "시간 안에 주문을 완성하지 못했습니다", new Vector2(0, 145), new Vector2(650, 45), 24, success ? new Color32(247, 190, 76, 255) : Color.white, FontStyle.Bold);
            Label(success ? $"획득 골드  +{gold} G\n획득 경험치  +{experience} XP" : "이번 영업에서 획득한 보상은 소실되었습니다",
                new Vector2(0, 25), new Vector2(620, 120), 28, success ? Cream : Color.white, FontStyle.Bold);
            Button("카페로 돌아가기", new Vector2(0, -145), new Vector2(480, 76), Coral, ShowHub);
        }

        private void ShowShop()
        {
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(1540, 940), new Color32(35, 25, 29, 247));
            Label("CAFE WORKSHOP", new Vector2(0, 405), new Vector2(700, 60), 43, Cream, FontStyle.Bold);
            Label($"영업 전에 설비를 정비하세요   ·   보유 골드 {shift.Gold} G", new Vector2(0, 350), new Vector2(820, 45), 24, Coral, FontStyle.Bold);
            UpgradeCard(StationId.Grinder, "그라인더 모터", "생성·재사용 시간 단축", new Vector2(-490, 155), 1);
            UpgradeCard(StationId.EspressoMachine, "추출 보일러", "에스프레소 추출 단축", new Vector2(0, 155), 1);
            UpgradeCard(StationId.SteamWand, "파워 스팀", "우유 스팀 시간 단축", new Vector2(490, 155), 2);
            UtilityUpgradeCard("인벤토리 선반", $"슬롯 {shift.InventoryCapacity}/6", "보관 슬롯을 1칸 확장", new Vector2(-245, -150),
                shift.InventoryUpgradeLevel, 2, shift.GetInventoryUpgradeCost(), 2, shift.TryUpgradeInventory);
            UtilityUpgradeCard("반자동 그라인더", $"자동화 Lv.{shift.AutomationLevel}/3", "영업 중 원두 자동 보충", new Vector2(245, -150),
                shift.AutomationLevel, 3, shift.GetAutomationUpgradeCost(), 5, shift.TryUpgradeAutomation);
            Label("속도 업그레이드는 제조 시간과 생성기 쿨다운을 함께 줄입니다", new Vector2(0, -330), new Vector2(980, 38), 18, Cream, FontStyle.Normal);
            Button("카페로 돌아가기", new Vector2(0, -405), new Vector2(420, 62), Coral, ShowHub);
        }

        private void UpgradeCard(StationId station, string title, string effect, Vector2 position, int requiredLevel)
        {
            Panel(position, new Vector2(430, 260), new Color32(255, 238, 204, 242));
            var current = shift.GetUpgradeLevel(station);
            Label(title, position + new Vector2(0, 82), new Vector2(390, 42), 24, Ink, FontStyle.Bold);
            Label($"Lv.{current} / 5", position + new Vector2(0, 42), new Vector2(250, 34), 20, Coral, FontStyle.Bold);
            Label(effect, position + new Vector2(0, 3), new Vector2(390, 38), 17, Ink, FontStyle.Normal);
            if (shift.Level < requiredLevel)
            {
                Label($"CAFE Lv.{requiredLevel} 필요", position + new Vector2(0, -78), new Vector2(300, 48), 19, Color.gray, FontStyle.Bold);
                return;
            }
            var cost = shift.GetUpgradeCost(station);
            Button(current >= 5 ? "MAX" : $"{cost}G 업그레이드", position + new Vector2(0, -82), new Vector2(280, 50), current >= 5 ? Color.gray : Sage, () => {
                var purchased = current < 5 && shift.TryUpgradeStation(station);
                if (purchased)
                {
                    auth.SaveUpgrade(UpgradeId(station), shift.GetUpgradeLevel(station));
                    auth.SaveProgress(shift.Gold, shift.Experience, shift.Level);
                }
                ShowShop();
            });
        }

        private void UtilityUpgradeCard(string title, string levelText, string effect, Vector2 position,
            int current, int maximum, int cost, int requiredLevel, Func<bool> purchase)
        {
            Panel(position, new Vector2(430, 260), new Color32(255, 238, 204, 242));
            Label(title, position + new Vector2(0, 82), new Vector2(390, 42), 24, Ink, FontStyle.Bold);
            Label(levelText, position + new Vector2(0, 42), new Vector2(300, 34), 20, Coral, FontStyle.Bold);
            Label(effect, position + new Vector2(0, 3), new Vector2(390, 38), 17, Ink, FontStyle.Normal);
            if (shift.Level < requiredLevel)
            {
                Label($"CAFE Lv.{requiredLevel} 필요", position + new Vector2(0, -78), new Vector2(300, 48), 19, Color.gray, FontStyle.Bold);
                return;
            }
            Button(current >= maximum ? "MAX" : $"{cost}G 업그레이드", position + new Vector2(0, -82), new Vector2(280, 50), current >= maximum ? Color.gray : Sage, () => {
                var purchased = current < maximum && purchase();
                if (purchased)
                {
                    auth.SaveUpgrade(title == "인벤토리 선반" ? "inventory_storage" : "grinder_automation",
                        title == "인벤토리 선반" ? shift.InventoryUpgradeLevel : shift.AutomationLevel);
                    auth.SaveProgress(shift.Gold, shift.Experience, shift.Level);
                }
                ShowShop();
            });
        }

        private static string UpgradeId(StationId station)
        {
            switch (station)
            {
                case StationId.Grinder: return "grinder_speed";
                case StationId.EspressoMachine: return "espresso_speed";
                case StationId.SteamWand: return "steam_speed";
                default: return station.ToString().ToLowerInvariant() + "_speed";
            }
        }

        private void ShowProfile()
        {
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(760, 700), new Color32(35, 25, 29, 244));
            Label("BARISTA PROFILE", new Vector2(0, 280), new Vector2(650, 60), 42, Cream, FontStyle.Bold);
            var portrait = new GameObject("Profile Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Rect(portrait.rectTransform, new Vector2(0, 155), new Vector2(120, 120));
            portrait.color = new Color32(210, 176, 146, 255);
            if (auth.IsSignedIn && !string.IsNullOrEmpty(auth.AvatarUrl)) StartCoroutine(LoadAvatar(portrait, auth.AvatarUrl));
            Label(auth.IsSignedIn ? auth.DisplayName : "게스트 바리스타", new Vector2(0, 70), new Vector2(600, 55), 31, Color.white, FontStyle.Bold);
            Label(auth.IsSignedIn ? "소셜 계정 연결됨 · 클라우드 저장 사용" : "게스트 진행은 기기에만 임시 저장됩니다", new Vector2(0, 15), new Vector2(650, 45), 20, Coral, FontStyle.Normal);
            Label($"CAFE Lv.{shift.Level}\n보유 골드 {shift.Gold} G", new Vector2(0, -80), new Vector2(500, 100), 25, Cream, FontStyle.Bold);
            if (auth.IsSignedIn) Button("로그아웃", new Vector2(0, -165), new Vector2(360, 62), new Color32(101, 78, 71, 255), () => { auth.SignOut(); ShowTitle(); });
            Button("카페로 돌아가기", new Vector2(0, -260), new Vector2(420, 66), Sage, ShowHub);
        }

        private IEnumerator LoadAvatar(RawImage target, string url)
        {
            using (var request = UnityWebRequestTexture.GetTexture(url))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success && target != null)
                {
                    target.texture = DownloadHandlerTexture.GetContent(request);
                    target.color = Color.white;
                }
            }
        }

        private void StartAuth(string provider)
        {
            auth.SetGuestProgress(shift.Gold, shift.Experience, shift.Level);
            notice = auth.SignIn(provider) ? "브라우저에서 로그인을 완료하면 게임으로 돌아옵니다" : "Supabase 환경 설정을 찾지 못했습니다";
            ShowTitle();
        }

        private void ResetScreen()
        {
            ClearMenu(true);
        }

        private void ClearMenu(bool hideGame)
        {
            menuCanvas.gameObject.SetActive(true);
            gameCanvas.gameObject.SetActive(!hideGame);
            for (var index = root.childCount - 1; index >= 0; index--) Destroy(root.GetChild(index).gameObject);
        }

        private void AddBackdrop()
        {
            var image = new GameObject("Background", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Rect(image.rectTransform, Vector2.zero, new Vector2(1920, 1080)); image.texture = background; image.color = new Color32(190, 170, 160, 255);
        }

        private RectTransform Panel(Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Rect(image.rectTransform, position, size); image.color = color; return image.rectTransform;
        }

        private void Button(string value, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action, Color? textColor = null)
        {
            var image = new GameObject(value, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Image>();
            Rect(image.rectTransform, position, size); image.color = color; image.GetComponent<Button>().onClick.AddListener(action);
            image.gameObject.AddComponent<UiMotion>().Configure(true, .03f);
            Label(value, position, size - new Vector2(20, 12), 24, textColor ?? Color.white, FontStyle.Bold);
        }

        private void ProgressBar(Vector2 position, Vector2 size, float progress, Color fillColor)
        {
            var track = Panel(position, size, new Color32(87, 69, 63, 255));
            var fill = new GameObject("Progress Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.rectTransform.SetParent(track, false);
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            fill.color = fillColor;
        }

        private void Label(string value, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style)
        {
            var label = new GameObject(value, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Rect(label.rectTransform, position, size); label.font = font; label.text = value; label.fontSize = fontSize;
            label.fontStyle = style; label.color = color; label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Overflow; label.raycastTarget = false;
        }

        private void Rect(RectTransform target, Vector2 position, Vector2 size)
        {
            target.SetParent(root, false); target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
            target.anchoredPosition = position; target.sizeDelta = size;
        }
    }
}
