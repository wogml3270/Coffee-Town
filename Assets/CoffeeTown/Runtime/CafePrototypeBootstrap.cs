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
        private RectTransform worldRect;
        private Canvas gameCanvas;
        private Texture2D equipmentAtlas;
        private Texture2D animatedEquipmentAtlas;
        private Texture2D itemAtlas;
        private CafeTileMapView tileMap;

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
            var background = Resources.Load<Texture2D>("Art/Backgrounds/cafe-tile-workbar-v1");
            var grinderArt = Resources.Load<Texture2D>("Art/Equipment/grinder-v1");
            var espressoArt = Resources.Load<Texture2D>("Art/Equipment/espresso-machine-v1");
            var cupArt = Resources.Load<Texture2D>("Art/Equipment/cup-dispenser-v1");
            var hotWaterArt = Resources.Load<Texture2D>("Art/Equipment/hot-water-dispenser-v1");
            var bellArt = Resources.Load<Texture2D>("Art/Equipment/service-bell-v1");
            var milkFridgeArt = Resources.Load<Texture2D>("Art/Equipment/milk-fridge-v2");
            var coldCupDispenserArt = Resources.Load<Texture2D>("Art/Equipment/cold-cup-dispenser-v1");
            var sparklingWaterArt = Resources.Load<Texture2D>("Art/Items/sparkling-water-v1");
            var lemonSyrupArt = Resources.Load<Texture2D>("Art/Items/lemon-syrup-v1");
            var grapefruitSyrupArt = Resources.Load<Texture2D>("Art/Items/grapefruit-syrup-v1");
            var selectedBaristaSheet = BaristaCharacterCatalog.LoadSheet(BaristaCharacterCatalog.Selected);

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
            ConfigureTexture(coldCupDispenserArt);
            ConfigureTexture(sparklingWaterArt);
            ConfigureTexture(lemonSyrupArt);
            ConfigureTexture(grapefruitSyrupArt);
            ConfigureCharacterTexture(selectedBaristaSheet);
            CreateBackgroundCamera();
            CreateCanvas();

            var tileBackground = CreateRawImage("Cafe Tile Map", worldRect, Vector2.zero, new Vector2(1920f, 1088f), null, new Rect(0f, 0f, 1f, 1f));
            tileBackground.raycastTarget = false;
            tileMap = tileBackground.gameObject.AddComponent<CafeTileMapView>();
            tileMap.Configure(tileBackground, background);
            var characterImage = CreateRawImage("Selected Barista", worldRect, new Vector2(230f, -105f), new Vector2(300f, 400f), selectedBaristaSheet, AtlasUv(0, 0, 4, 2));
            characterImage.raycastTarget = false;
            // HUD is deliberately kept off the cafe floor. The cafe itself is the game screen.
            CreatePanel("Top HUD", canvasRect, new Vector2(0f, 504f), new Vector2(1920f, 72f), new Color32(31, 22, 22, 225));
            var level = CreateText("Lv.1  ·  XP 0/100", canvasRect, new Vector2(-780f, 504f), new Vector2(300f, 38f), 19, Cream, FontStyle.Bold);
            var gold = CreateText("150 G", canvasRect, new Vector2(610f, 504f), new Vector2(150f, 38f), 21, Cream, FontStyle.Bold);

            var orderShadow = CreatePanel("Order Ticket Shadow", canvasRect, new Vector2(735f, 315f), new Vector2(350f, 226f), new Color32(34, 22, 18, 130));
            var orderCard = CreatePanel("Current Order Ticket", canvasRect, new Vector2(-7f, 7f), new Vector2(336f, 212f), new Color32(255, 242, 211, 252));
            orderCard.SetParent(orderShadow, false);
            CreatePanel("Order Accent", orderCard, new Vector2(-162f, 0f), new Vector2(12f, 212f), Coral);
            CreateText("ORDER 01", orderCard, new Vector2(-76f, 72f), new Vector2(145f, 28f), 16, Coral, FontStyle.Bold);
            var orderName = CreateText("따뜻한 아메리카노", orderCard, new Vector2(12f, 18f), new Vector2(270f, 48f), 22, Espresso, FontStyle.Bold);
            var timer = CreateText("75s", orderCard, new Vector2(112f, 72f), new Vector2(80f, 30f), 20, Espresso, FontStyle.Bold);
            var patienceTrack = CreatePanel("Patience Track", orderCard, new Vector2(8f, -66f), new Vector2(276f, 12f), new Color32(213, 194, 165, 255));
            var patienceFillRect = CreatePanel("Patience Fill", patienceTrack, Vector2.zero, new Vector2(270f, 7f), Coral);
            var patienceFill = patienceFillRect.GetComponent<Image>();
            patienceFill.type = Image.Type.Filled;
            patienceFill.fillMethod = Image.FillMethod.Horizontal;
            patienceFill.fillOrigin = 0;
            patienceFill.fillAmount = 1f;

            // Stations live on the authored cafe surfaces. Their placement follows work zones,
            // not the order of a recipe: coffee bar, prep island, utility corner and pickup.
            // Every placement snaps to the 32 px tile grid. Loose ingredient icons are never used as equipment.
            CreateStation(StationId.Grinder, "그라인더", Tile(-20, 7), new Vector2(160f, 192f), grinderArt, new Vector2(144f, 208f));
            CreateStation(StationId.EspressoMachine, "에스프레소 머신", Tile(-12, 7), new Vector2(320f, 192f), espressoArt, new Vector2(272f, 181f));
            // The steam wand is physically part of the espresso machine. Keep only an
            // interaction hitbox over the machine's right-side wand; never render the
            // broken atlas crop as a separate appliance.
            CreateStation(StationId.SteamWand, "스팀 완드", new Vector2(-252f, 224f), new Vector2(84f, 160f));
            CreateStation(StationId.HotCupShelf, "컵 워머", Tile(1, 7), new Vector2(128f, 128f), cupArt, new Vector2(144f, 128f));
            CreateStation(StationId.HotWaterDispenser, "온수", Tile(6, 7), new Vector2(112f, 176f), hotWaterArt, new Vector2(112f, 168f));
            CreateStation(StationId.ColdWaterDispenser, "냉수", Tile(10, 7), new Vector2(112f, 176f), animatedEquipmentAtlas, new Vector2(104f, 168f), PixelUv(animatedEquipmentAtlas, 856, 0, 168, 314));
            CreateStation(StationId.IceMaker, "제빙기", Tile(16, 7), new Vector2(176f, 144f), animatedEquipmentAtlas, new Vector2(176f, 144f), PixelUv(animatedEquipmentAtlas, 1018, 0, 250, 314));
            CreateStation(StationId.MilkFridge, "빌트인 우유 냉장고", Tile(15, 1), new Vector2(224f, 128f), milkFridgeArt, new Vector2(238f, 158f));
            CreateStation(StationId.ColdCupShelf, "아이스 컵", Tile(-24, 2), new Vector2(160f, 128f), coldCupDispenserArt, new Vector2(168f, 128f));
            CreateStation(StationId.SparklingWaterDispenser, "탄산수 탭", Tile(-24, -3), new Vector2(128f, 128f), sparklingWaterArt, new Vector2(96f, 128f));
            CreateStation(StationId.LemonSyrupDispenser, "레몬 시럽 펌프", Tile(-24, -8), new Vector2(128f, 128f), lemonSyrupArt, new Vector2(104f, 120f));
            CreateStation(StationId.GrapefruitSyrupDispenser, "자몽 시럽 펌프", Tile(-19, -8), new Vector2(128f, 128f), grapefruitSyrupArt, new Vector2(104f, 120f));
            CreateStation(StationId.ServeCounter, "픽업 벨", Tile(20, -5), new Vector2(160f, 120f), bellArt, new Vector2(112f, 78f));

            var hintPanel = CreatePanel("Interaction Hint", canvasRect, new Vector2(0f, -502f), new Vector2(820f, 42f), new Color32(31, 22, 22, 225));
            CreateText("설비 탭 · 재료 드래그로 PICK & PLACE · 오염 탭 청소 · 과열 기계 연속 탭 수리", hintPanel, Vector2.zero, new Vector2(790f, 30f), 15, Cream, FontStyle.Bold);

            var toastPanel = CreatePanel("Center Toast", canvasRect, new Vector2(0f, 20f), new Vector2(610f, 70f), new Color32(31, 22, 22, 242));
            var status = CreateText(string.Empty, toastPanel, Vector2.zero, new Vector2(570f, 42f), 20, Cream, FontStyle.Bold);

            var exitButton = CreateButton("Exit Shift", canvasRect, new Vector2(775f, 504f), new Vector2(118f, 42f), new Color32(97, 68, 64, 255));
            CreateText("나가기", exitButton, Vector2.zero, new Vector2(100f, 34f), 16, Color.white, FontStyle.Bold);
            var settingsButton = CreateButton("Settings", canvasRect, new Vector2(880f, 504f), new Vector2(70f, 42f), new Color32(64, 52, 51, 230));
            CreateText("설정", settingsButton, Vector2.zero, new Vector2(58f, 34f), 15, Cream, FontStyle.Bold);

            var controller = gameObject.AddComponent<ShiftController>();
            controller.Configure(status, gold, level, timer, orderName, patienceFill);
            var baristaView = gameObject.AddComponent<BaristaCharacterView>();
            baristaView.Configure(characterImage, controller);
            var gimmickController = gameObject.AddComponent<CafeGimmickController>();
            gimmickController.Configure(worldRect, controller, interfaceFont);
            var feverView = gameObject.AddComponent<FeverModeView>();
            feverView.Configure(canvasRect, interfaceFont);
            controller.ComboChanged += feverView.SetCombo;
            controller.FeverChanged += feverView.SetFever;
            controller.OrderRewarded += feverView.ShowReward;
            controller.StageChanged += tileMap.SetStage;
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
            flow.Configure(gameCanvas, controller, interfaceFont, tileMap.CurrentTexture, baristaView);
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

            var worldObject = new GameObject("Cafe World Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            worldRect = ConfigureRect(worldObject.GetComponent<RectTransform>(), canvasRect, Vector2.zero, new Vector2(1920f, 1080f));
            var worldCanvas = worldObject.GetComponent<Canvas>();
            worldCanvas.overrideSorting = true;
            worldCanvas.sortingOrder = 0;
            gameCanvas.sortingOrder = 10;
            worldRect.localScale = Vector3.one;

            var eventSystem = new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(transform, false);
        }

        private void CreateStation(StationId id, string label, Vector2 position, Vector2 hitSize, Texture texture = null, Vector2 visualSize = default, Rect? visualUv = null)
        {
            position = ResolveStationPosition(id, position);
            RawImage visual = null;
            if (texture != null)
            {
                visual = CreateRawImage($"{id} Art", worldRect, position, visualSize == default ? hitSize : visualSize, texture, visualUv ?? new Rect(0f, 0f, 1f, 1f));
                visual.raycastTarget = false;
            }
            var expandedHitSize = new Vector2(Mathf.Max(120f, hitSize.x * 1.1f), Mathf.Max(120f, hitSize.y * 1.1f));
            var target = CreatePanel(id.ToString(), worldRect, position, expandedHitSize, Color.clear);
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
            // The atlas is not a regular grid: every machine has a different source width.
            // Preserve the authored pixel crop instead of re-slicing it as an 8x3 sheet.
            target.gameObject.AddComponent<StationView>().Configure(id, progress, visual, 0, 1, 1, fill, stationName, visualUv);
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

        private static void ConfigureCharacterTexture(Texture2D texture)
        {
            if (texture == null) return;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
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

        private static Rect PixelUv(Texture2D texture, int x, int yFromTop, int width, int height)
        {
            if (texture == null) return new Rect(0f, 0f, 1f, 1f);
            return new Rect(
                x / (float)texture.width,
                1f - (yFromTop + height) / (float)texture.height,
                width / (float)texture.width,
                height / (float)texture.height);
        }

        private Vector2 ResolveStationPosition(StationId station, Vector2 fallback)
        {
            foreach (var anchor in GetComponentsInChildren<CafeStationAnchor>(true))
                if (anchor.Station == station) return anchor.LayoutPosition;
            return fallback;
        }

        private static Vector2 Tile(int x, int y) => new Vector2(x * CafeTileMapView.TileSize, y * CafeTileMapView.TileSize);
    }
}
