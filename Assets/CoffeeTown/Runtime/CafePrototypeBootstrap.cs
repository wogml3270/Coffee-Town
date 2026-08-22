using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class CafePrototypeBootstrap : MonoBehaviour
    {
        private static readonly Color Espresso = new Color32(54, 34, 29, 255);
        private static readonly Color Cream = new Color32(255, 234, 199, 255);
        private static readonly Color Sage = new Color32(80, 103, 73, 255);
        private static readonly Color Coral = new Color32(231, 111, 86, 255);

        private Font interfaceFont;
        private RectTransform canvasRect;
        private Canvas gameCanvas;
        private Texture2D equipmentAtlas;
        private Texture2D animatedEquipmentAtlas;
        private Texture2D itemAtlas;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            gameObject.AddComponent<GameAudio>();
            BuildGame();
        }

        private void BuildGame()
        {
            interfaceFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Apple SD Gothic Neo", "AppleGothic", "Arial Unicode MS", "Arial" },
                48);
            equipmentAtlas = Resources.Load<Texture2D>("Art/Atlases/equipment-atlas");
            animatedEquipmentAtlas = Resources.Load<Texture2D>("Art/Atlases/equipment-animation-v2");
            itemAtlas = Resources.Load<Texture2D>("Art/Atlases/item-atlas");
            var background = Resources.Load<Texture2D>("Art/Backgrounds/cafe-floor-empty-v1");
            var grinderArt = Resources.Load<Texture2D>("Art/Equipment/grinder-v1");
            var espressoArt = Resources.Load<Texture2D>("Art/Equipment/espresso-machine-v1");
            var cupArt = Resources.Load<Texture2D>("Art/Equipment/cup-dispenser-v1");
            var hotWaterArt = Resources.Load<Texture2D>("Art/Equipment/hot-water-dispenser-v1");
            var bellArt = Resources.Load<Texture2D>("Art/Equipment/service-bell-v1");
            var milkFridgeArt = Resources.Load<Texture2D>("Art/Equipment/milk-fridge-v1");

            ConfigureTexture(equipmentAtlas);
            ConfigureTexture(animatedEquipmentAtlas);
            ConfigureTexture(itemAtlas);
            ConfigureTexture(background);
            ConfigureTexture(grinderArt);
            ConfigureTexture(espressoArt);
            ConfigureTexture(cupArt);
            ConfigureTexture(hotWaterArt);
            ConfigureTexture(bellArt);
            ConfigureTexture(milkFridgeArt);
            CreateBackgroundCamera();
            CreateCanvas();

            CreateRawImage("Cafe Background", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), background, new Rect(0f, 0f, 1f, 1f));
            // HUD is deliberately kept off the cafe floor. The cafe itself is the game screen.
            CreatePanel("Top HUD", canvasRect, new Vector2(0f, 504f), new Vector2(1920f, 72f), new Color32(31, 22, 22, 225));
            var level = CreateText("Lv.1  ·  XP 0/100", canvasRect, new Vector2(-780f, 504f), new Vector2(300f, 38f), 19, Cream, FontStyle.Bold);
            var gold = CreateText("150 G", canvasRect, new Vector2(610f, 504f), new Vector2(150f, 38f), 21, Cream, FontStyle.Bold);

            var orderCard = CreatePanel("Current Order Ticket", canvasRect, new Vector2(-610f, 422f), new Vector2(500f, 82f), new Color32(43, 31, 29, 238));
            CreatePanel("Order Accent", orderCard, new Vector2(-244f, 0f), new Vector2(12f, 82f), Coral);
            CreateText("01", orderCard, new Vector2(-205f, 0f), new Vector2(48f, 34f), 18, Coral, FontStyle.Bold);
            var orderName = CreateText("따뜻한 아메리카노", orderCard, new Vector2(-40f, 12f), new Vector2(270f, 32f), 22, Cream, FontStyle.Bold);
            var timer = CreateText("75s", orderCard, new Vector2(190f, 12f), new Vector2(80f, 34f), 22, Cream, FontStyle.Bold);
            var patienceTrack = CreatePanel("Patience Track", orderCard, new Vector2(45f, -27f), new Vector2(380f, 9f), new Color32(93, 74, 67, 255));
            var patienceFillRect = CreatePanel("Patience Fill", patienceTrack, Vector2.zero, new Vector2(374f, 5f), Coral);
            var patienceFill = patienceFillRect.GetComponent<Image>();
            patienceFill.type = Image.Type.Filled;
            patienceFill.fillMethod = Image.FillMethod.Horizontal;
            patienceFill.fillOrigin = 0;
            patienceFill.fillAmount = 1f;

            // Stations live on the authored cafe surfaces. Their placement follows work zones,
            // not the order of a recipe: coffee bar, prep island, utility corner and pickup.
            CreateStation(StationId.Grinder, "그라인더", new Vector2(-410f, 305f), new Vector2(135f, 190f), grinderArt, new Vector2(260f, 335f));
            CreateStation(StationId.EspressoMachine, "에스프레소 머신", new Vector2(-195f, 290f), new Vector2(270f, 185f), espressoArt, new Vector2(470f, 310f));
            CreateStation(StationId.SteamWand, "스팀 완드", new Vector2(-85f, 285f), new Vector2(75f, 165f));
            CreateStation(StationId.HotCupShelf, "컵 디스펜서", new Vector2(145f, 305f), new Vector2(110f, 145f), cupArt, new Vector2(270f, 205f));
            CreateStation(StationId.HotWaterDispenser, "온수 디스펜서", new Vector2(255f, 290f), new Vector2(120f, 180f), hotWaterArt, new Vector2(200f, 240f));
            CreateStation(StationId.MilkFridge, "우유 냉장고", new Vector2(145f, 80f), new Vector2(230f, 125f), milkFridgeArt, new Vector2(420f, 250f));
            CreateStation(StationId.IceMaker, "제빙기", new Vector2(-650f, 175f), new Vector2(105f, 105f), itemAtlas, new Vector2(82f, 82f), AtlasUv(3, 0, 4, 3));
            CreateStation(StationId.ColdCupShelf, "아이스 컵", new Vector2(-650f, 55f), new Vector2(105f, 105f), itemAtlas, new Vector2(82f, 82f), AtlasUv(1, 1, 4, 3));
            CreateStation(StationId.ColdWaterDispenser, "냉수 디스펜서", new Vector2(-650f, -65f), new Vector2(105f, 105f), itemAtlas, new Vector2(82f, 82f), AtlasUv(3, 2, 4, 3));
            CreateStation(StationId.SparklingWaterDispenser, "탄산수", new Vector2(-650f, -185f), new Vector2(105f, 105f), itemAtlas, new Vector2(82f, 82f), AtlasUv(3, 2, 4, 3));
            CreateStation(StationId.LemonSyrupDispenser, "레몬청", new Vector2(-520f, -275f), new Vector2(105f, 105f), itemAtlas, new Vector2(82f, 82f), AtlasUv(0, 0, 4, 3));
            CreateStation(StationId.GrapefruitSyrupDispenser, "자몽청", new Vector2(-390f, -275f), new Vector2(105f, 105f), itemAtlas, new Vector2(82f, 82f), AtlasUv(1, 0, 4, 3));
            CreateStation(StationId.ServeCounter, "픽업 벨", new Vector2(510f, -205f), new Vector2(150f, 120f), bellArt, new Vector2(205f, 110f));

            var hintPanel = CreatePanel("Interaction Hint", canvasRect, new Vector2(0f, -502f), new Vector2(820f, 42f), new Color32(31, 22, 22, 225));
            CreateText("생성기는 클릭 · 재료는 설비로 드래그 · 재료끼리는 슬롯 간 드래그", hintPanel, Vector2.zero, new Vector2(790f, 30f), 15, Cream, FontStyle.Bold);

            var toastPanel = CreatePanel("Center Toast", canvasRect, new Vector2(0f, 20f), new Vector2(610f, 70f), new Color32(31, 22, 22, 242));
            var status = CreateText(string.Empty, toastPanel, Vector2.zero, new Vector2(570f, 42f), 20, Cream, FontStyle.Bold);

            var exitButton = CreateButton("Exit Shift", canvasRect, new Vector2(775f, 504f), new Vector2(118f, 42f), new Color32(97, 68, 64, 255));
            CreateText("나가기", exitButton, Vector2.zero, new Vector2(100f, 34f), 16, Color.white, FontStyle.Bold);
            var settingsButton = CreateButton("Settings", canvasRect, new Vector2(880f, 504f), new Vector2(70f, 42f), new Color32(64, 52, 51, 230));
            CreateText("설정", settingsButton, Vector2.zero, new Vector2(58f, 34f), 15, Cream, FontStyle.Bold);

            var controller = gameObject.AddComponent<ShiftController>();
            controller.Configure(status, gold, level, timer, orderName, patienceFill);
            foreach (var station in FindObjectsByType<StationView>(FindObjectsSortMode.None))
            {
                station.BindController(controller);
                controller.RegisterStation(station);
            }
            var inventoryPanel = CreatePanel("Inventory", canvasRect, new Vector2(0f, -420f), new Vector2(900f, 118f), new Color32(31, 22, 22, 238));
            CreateText("INVENTORY", inventoryPanel, new Vector2(-414f, 0f), new Vector2(92f, 90f), 13, new Color32(202, 178, 155, 255), FontStyle.Bold);
            for (var index = 0; index < 6; index++)
            {
                var slot = CreatePanel($"Inventory Slot {index + 1}", inventoryPanel, new Vector2(-300f + index * 126f, 0f), new Vector2(112f, 92f), new Color32(65, 49, 46, 255));
                var icon = CreateRawImage("Item Icon", slot, new Vector2(0f, 12f), new Vector2(54f, 54f), itemAtlas, AtlasUv(0, 0, 4, 3));
                icon.raycastTarget = false;
                var label = CreateText("비어 있음", slot, new Vector2(0f, -32f), new Vector2(104f, 22f), 12, new Color32(139, 122, 115, 255), FontStyle.Bold);
                var view = slot.gameObject.AddComponent<InventorySlotView>();
                view.Configure(index, controller, icon, label, gameCanvas);
                controller.RegisterInventorySlot(view);
            }
            var flow = gameObject.AddComponent<FrontEndFlow>();
            flow.Configure(gameCanvas, controller, interfaceFont, background);
            exitButton.GetComponent<Button>().onClick.AddListener(flow.ExitShift);
            settingsButton.GetComponent<Button>().onClick.AddListener(flow.OpenSettingsFromGame);
        }

        private void CreateCanvas()
        {
            var canvasObject = new GameObject("Game UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            gameCanvas = canvasObject.GetComponent<Canvas>();
            gameCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = canvasObject.GetComponent<RectTransform>();

            var eventSystem = new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(transform, false);
        }

        private void CreateStation(StationId id, string label, Vector2 position, Vector2 hitSize, Texture texture = null, Vector2 visualSize = default, Rect? visualUv = null)
        {
            RawImage visual = null;
            if (texture != null)
            {
                visual = CreateRawImage($"{id} Art", canvasRect, position, visualSize == default ? hitSize : visualSize, texture, visualUv ?? new Rect(0f, 0f, 1f, 1f));
                visual.raycastTarget = false;
            }
            var target = CreatePanel(id.ToString(), canvasRect, position, hitSize, Color.clear);
            var stationName = CreateText(label, target, new Vector2(0f, -66f), new Vector2(184f, 30f), 15, Cream, FontStyle.Bold);
            stationName.gameObject.SetActive(false);
            var progressTrack = CreatePanel("Timing Track", target, new Vector2(0f, 70f), new Vector2(184f, 14f), new Color32(32, 25, 25, 230));
            var fillRect = CreatePanel("Timing Fill", progressTrack, Vector2.zero, new Vector2(174f, 7f), new Color32(232, 156, 79, 255));
            var fill = fillRect.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            progressTrack.gameObject.SetActive(false);
            var progress = CreateText(string.Empty, target, new Vector2(0f, 50f), new Vector2(130f, 28f), 18, Color.white, FontStyle.Bold);
            target.gameObject.AddComponent<StationView>().Configure(id, progress, visual, 0, 1, 1, fill, stationName);
        }

        private static void CreateBackgroundCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Espresso;
            camera.cullingMask = 0;
            camera.orthographic = true;
        }

        private static void ConfigureTexture(Texture2D texture)
        {
            if (texture != null)
            {
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
            }
        }

        private static RectTransform CreatePanel(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
        {
            var target = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = ConfigureRect(target.GetComponent<RectTransform>(), parent, position, size);
            target.GetComponent<Image>().color = color;
            return rect;
        }

        private static RectTransform CreateButton(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
        {
            var target = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = ConfigureRect(target.GetComponent<RectTransform>(), parent, position, size);
            target.GetComponent<Image>().color = color;
            return rect;
        }

        private static RawImage CreateRawImage(string name, RectTransform parent, Vector2 position, Vector2 size, Texture texture, Rect uv)
        {
            var target = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            ConfigureRect(target.GetComponent<RectTransform>(), parent, position, size);
            var image = target.GetComponent<RawImage>();
            image.texture = texture;
            image.uvRect = uv;
            image.raycastTarget = true;
            return image;
        }

        private Text CreateText(string value, RectTransform parent, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style)
        {
            var target = new GameObject(string.IsNullOrEmpty(value) ? "Progress" : value, typeof(RectTransform), typeof(Text));
            ConfigureRect(target.GetComponent<RectTransform>(), parent, position, size);
            var text = target.GetComponent<Text>();
            text.font = interfaceFont;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform ConfigureRect(RectTransform rect, RectTransform parent, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Rect AtlasUv(int column, int rowFromTop, int columns, int rows)
        {
            return new Rect(column / (float)columns, 1f - (rowFromTop + 1f) / rows, 1f / columns, 1f / rows);
        }
    }
}
