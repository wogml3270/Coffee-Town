using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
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

        public void Configure(Canvas gameplayCanvas, ShiftController controller, Font interfaceFont, Texture backgroundTexture)
        {
            gameCanvas = gameplayCanvas;
            shift = controller;
            font = interfaceFont;
            background = backgroundTexture;
            auth = gameObject.AddComponent<SupabaseAuthService>();
            auth.AuthChanged += ShowHub;
            auth.ProgressLoaded += shift.ApplyPersistentProgress;
            shift.ShiftFinished += ShowResult;
            CreateMenuCanvas();
            ShowTitle();
        }

        private void OnDestroy()
        {
            if (auth != null) auth.AuthChanged -= ShowHub;
            if (auth != null && shift != null) auth.ProgressLoaded -= shift.ApplyPersistentProgress;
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
            Panel(new Vector2(0, 0), new Vector2(760, 780), new Color32(35, 25, 29, 242));
            Label("COFFEE TOWN", new Vector2(0, 300), new Vector2(700, 90), 64, Cream, FontStyle.Bold);
            Label("작은 카페에서 시작하는 바리스타 성장 이야기", new Vector2(0, 225), new Vector2(680, 45), 25, Color.white, FontStyle.Normal);
            Label("PROLOGUE  ·  첫 출근", new Vector2(0, 135), new Vector2(500, 42), 22, Coral, FontStyle.Bold);
            Button("게스트로 5분 체험하기", new Vector2(0, 35), new Vector2(580, 78), Coral, ShowHub);
            Button("카카오 1클릭 로그인", new Vector2(0, -70), new Vector2(580, 72), new Color32(254, 229, 0, 255), () => StartAuth("kakao"), Ink);
            Button("Google 로그인", new Vector2(0, -165), new Vector2(580, 72), Color.white, () => StartAuth("google"), Ink);
            Label(string.IsNullOrEmpty(notice) ? "로그인하면 성장 데이터와 상점 구매가 저장됩니다" : notice,
                new Vector2(0, -265), new Vector2(650, 70), 20, Cream, FontStyle.Normal);
        }

        private void ShowHub()
        {
            ResetScreen();
            AddBackdrop();
            Panel(new Vector2(0, 0), new Vector2(1120, 860), new Color32(35, 25, 29, 242));
            Label("COFFEE TOWN", new Vector2(0, 365), new Vector2(650, 70), 48, Cream, FontStyle.Bold);
            Label(auth.IsSignedIn ? $"{auth.DisplayName}의 카페" : "게스트 카페 · 체험 모드", new Vector2(0, 300), new Vector2(650, 45), 25, Color.white, FontStyle.Bold);
            Label($"CAFE Lv.{shift.Level}    {shift.Gold} G", new Vector2(0, 240), new Vector2(600, 48), 27, Coral, FontStyle.Bold);
            Label("오늘의 이야기", new Vector2(-315, 145), new Vector2(330, 44), 25, Cream, FontStyle.Bold);
            Label("동네 손님에게 첫 아메리카노 3잔을\n제시간에 완성해 단골을 만들어 보세요.", new Vector2(-315, 70), new Vector2(430, 100), 23, Color.white, FontStyle.Normal);
            Button("스테이지 선택", new Vector2(260, 105), new Vector2(440, 90), Coral, ShowStages);
            Button("카페 상점", new Vector2(260, -15), new Vector2(440, 82), Sage, ShowShop);
            Button("프로필", new Vector2(260, -125), new Vector2(440, 76), new Color32(101, 78, 71, 255), ShowProfile);
            Label("CHAPTER 1  ·  동네 카페의 아침", new Vector2(-250, -180), new Vector2(500, 42), 22, Coral, FontStyle.Bold);
            Label("스테이지를 완료하면 다음 메뉴와 설비가 해금됩니다.", new Vector2(-180, -235), new Vector2(650, 40), 20, Cream, FontStyle.Normal);
            if (!auth.IsSignedIn) Button("진행 저장을 위해 로그인", new Vector2(0, -330), new Vector2(500, 64), Cream, ShowTitle, Ink);
        }

        private void ShowStages()
        {
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(1240, 850), new Color32(35, 25, 29, 244));
            Label("STAGE SELECT", new Vector2(0, 350), new Vector2(600, 65), 44, Cream, FontStyle.Bold);
            StageCard("1-1  첫 출근", "따뜻한 아메리카노 3잔\n제한시간 5:00", new Vector2(-390, 45), true);
            StageCard("1-2  점심 러시", "아이스 아메리카노 해금\nCAFE Lv.2 필요", new Vector2(0, 45), shift.Level >= 2);
            StageCard("1-3  라떼 연습", "스팀 완드와 우유 해금\nCAFE Lv.3 필요", new Vector2(390, 45), shift.Level >= 3);
            Button("카페로 돌아가기", new Vector2(0, -340), new Vector2(420, 66), Sage, ShowHub);
        }

        private void StageCard(string title, string description, Vector2 position, bool unlocked)
        {
            var card = Panel(position, new Vector2(340, 470), unlocked ? new Color32(255, 238, 204, 245) : new Color32(76, 65, 67, 245));
            Label(title, position + new Vector2(0, 140), new Vector2(310, 60), 29, unlocked ? Ink : Cream, FontStyle.Bold);
            Label(description, position + new Vector2(0, 30), new Vector2(300, 110), 21, unlocked ? Ink : Color.gray, FontStyle.Normal);
            if (unlocked) Button("영업 시작", position + new Vector2(0, -145), new Vector2(260, 64), Coral, StartStage);
            else Label("LOCKED", position + new Vector2(0, -145), new Vector2(250, 55), 23, Color.gray, FontStyle.Bold);
        }

        private void StartStage()
        {
            menuCanvas.gameObject.SetActive(false);
            gameCanvas.gameObject.SetActive(true);
            shift.BeginShift();
        }

        private void ShowResult(bool success, int gold, int experience)
        {
            if (success) auth.SaveProgress(shift.Gold, shift.Experience, shift.Level);
            gameCanvas.gameObject.SetActive(false);
            menuCanvas.gameObject.SetActive(true);
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(760, 650), new Color32(35, 25, 29, 245));
            Label(success ? "SHIFT COMPLETE" : "SHIFT FAILED", new Vector2(0, 220), new Vector2(680, 70), 46, success ? Cream : Coral, FontStyle.Bold);
            Label(success ? "첫 출근을 무사히 마쳤습니다" : "시간 안에 주문을 완성하지 못했습니다", new Vector2(0, 145), new Vector2(650, 45), 24, Color.white, FontStyle.Normal);
            Label(success ? $"획득 골드  +{gold} G\n획득 경험치  +{experience} XP" : "이번 영업에서 획득한 보상은 소실되었습니다",
                new Vector2(0, 25), new Vector2(620, 120), 28, success ? Cream : Color.white, FontStyle.Bold);
            Button("카페로 돌아가기", new Vector2(0, -145), new Vector2(480, 76), Coral, ShowHub);
        }

        private void ShowShop()
        {
            ResetScreen(); AddBackdrop(); Panel(Vector2.zero, new Vector2(1000, 800), new Color32(35, 25, 29, 244));
            Label("CAFE SHOP", new Vector2(0, 330), new Vector2(600, 60), 43, Cream, FontStyle.Bold);
            Label($"보유 골드  {shift.Gold} G", new Vector2(0, 270), new Vector2(480, 45), 25, Coral, FontStyle.Bold);
            Label("그라인더 모터", new Vector2(-230, 120), new Vector2(400, 50), 29, Color.white, FontStyle.Bold);
            Label("원두 분쇄 시간을 단계별로 단축합니다", new Vector2(-170, 65), new Vector2(520, 40), 20, Cream, FontStyle.Normal);
            Button("100G부터 업그레이드", new Vector2(255, 90), new Vector2(390, 72), Sage, () => {
                shift.UpgradeGrinder(); auth.SaveProgress(shift.Gold, shift.Experience, shift.Level); ShowShop();
            });
            Label("Lv.2  에스프레소 머신 압력 조절\nLv.3  스팀 완드 · 재고 선반\nLv.5  반자동 샷 추출", new Vector2(0, -70), new Vector2(700, 150), 23, Color.white, FontStyle.Normal);
            Button("카페로 돌아가기", new Vector2(0, -300), new Vector2(420, 66), Coral, ShowHub);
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
            notice = auth.SignIn(provider) ? "브라우저에서 로그인을 완료하면 게임으로 돌아옵니다" : "Supabase 환경 설정을 찾지 못했습니다";
            ShowTitle();
        }

        private void ResetScreen()
        {
            menuCanvas.gameObject.SetActive(true);
            gameCanvas.gameObject.SetActive(false);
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
            Label(value, position, size - new Vector2(20, 12), 24, textColor ?? Color.white, FontStyle.Bold);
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
