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
        private Texture2D itemAtlas;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            BuildGame();
        }

        private void BuildGame()
        {
            interfaceFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Apple SD Gothic Neo", "AppleGothic", "Arial Unicode MS", "Arial" },
                48);
            equipmentAtlas = Resources.Load<Texture2D>("Art/Atlases/equipment-atlas");
            itemAtlas = Resources.Load<Texture2D>("Art/Atlases/item-atlas");
            var background = Resources.Load<Texture2D>("Art/Backgrounds/cafe-workbench");

            ConfigureTexture(equipmentAtlas);
            ConfigureTexture(itemAtlas);
            ConfigureTexture(background);
            CreateBackgroundCamera();
            CreateCanvas();

            CreateRawImage("Cafe Background", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), background, new Rect(0f, 0f, 1f, 1f));
            CreatePanel("Top Shade", canvasRect, new Vector2(0f, 440f), new Vector2(1920f, 200f), new Color32(31, 22, 22, 220));

            CreateText("COFFEE TOWN", canvasRect, new Vector2(0f, 500f), new Vector2(700f, 70f), 54, Cream, FontStyle.Bold);
            var level = CreateText("CAFE Lv.1  ·  XP 0/100", canvasRect, new Vector2(-650f, 450f), new Vector2(480f, 52f), 27, Color.white, FontStyle.Bold);
            var timer = CreateText("75s", canvasRect, new Vector2(0f, 450f), new Vector2(180f, 58f), 34, Color.white, FontStyle.Bold);
            var gold = CreateText("150 G", canvasRect, new Vector2(650f, 450f), new Vector2(300f, 52f), 30, Cream, FontStyle.Bold);

            CreatePanel("Order Card", canvasRect, new Vector2(0f, 342f), new Vector2(830f, 112f), new Color32(255, 245, 225, 238));
            CreateText("ORDER 01", canvasRect, new Vector2(-275f, 362f), new Vector2(220f, 42f), 24, Coral, FontStyle.Bold);
            CreateText("따뜻한 아메리카노", canvasRect, new Vector2(65f, 360f), new Vector2(430f, 44f), 30, Espresso, FontStyle.Bold);
            var status = CreateText("주문을 확인하고 원두부터 준비하세요", canvasRect, new Vector2(0f, 320f), new Vector2(760f, 34f), 19, Sage, FontStyle.Normal);

            CreateStation(StationId.Grinder, "그라인더", new Vector2(-705f, 75f), equipmentAtlas, 0, 0, 4, 2);
            CreateStation(StationId.Portafilter, "포터필터", new Vector2(-355f, 75f), itemAtlas, 1, 0, 4, 3);
            CreateStation(StationId.Tamper, "탬핑", new Vector2(-5f, 75f), equipmentAtlas, 2, 0, 4, 2);
            CreateStation(StationId.EspressoMachine, "에스프레소 머신", new Vector2(345f, 75f), equipmentAtlas, 1, 0, 4, 2);
            CreateStation(StationId.HotCupShelf, "따뜻한 컵", new Vector2(695f, 75f), itemAtlas, 1, 1, 4, 3);
            CreateStation(StationId.HotWaterDispenser, "온수 디스펜서", new Vector2(-240f, -210f), equipmentAtlas, 0, 1, 4, 2);
            CreateStation(StationId.ServeCounter, "픽업 벨", new Vector2(240f, -210f), equipmentAtlas, 3, 1, 4, 2);

            CreatePanel("Tray", canvasRect, new Vector2(0f, -420f), new Vector2(370f, 190f), new Color32(40, 29, 26, 225));
            var itemImage = CreateRawImage("Work Item", canvasRect, new Vector2(0f, -405f), new Vector2(150f, 150f), itemAtlas, AtlasUv(0, 0, 4, 3));
            var itemLabel = CreateText("원두", canvasRect, new Vector2(0f, -500f), new Vector2(340f, 40f), 22, Cream, FontStyle.Bold);

            var upgradeButton = CreateButton("Upgrade Grinder", canvasRect, new Vector2(620f, -448f), new Vector2(470f, 70f), Sage);
            var upgradeLabel = CreateText("GRINDER Lv.0  ·  UPGRADE 100G", upgradeButton, Vector2.zero, new Vector2(440f, 55f), 21, Color.white, FontStyle.Bold);
            var exitButton = CreateButton("Exit Shift", canvasRect, new Vector2(-790f, -448f), new Vector2(260f, 70f), new Color32(97, 68, 64, 255));
            CreateText("영업 포기", exitButton, Vector2.zero, new Vector2(230f, 55f), 21, Color.white, FontStyle.Bold);

            var controller = gameObject.AddComponent<ShiftController>();
            itemImage.gameObject.AddComponent<DraggableWorkItem>().Configure(controller, canvasRect);
            controller.Configure(itemLabel, itemImage, status, gold, level, timer, upgradeLabel);
            upgradeButton.GetComponent<Button>().onClick.AddListener(controller.UpgradeGrinder);
            var flow = gameObject.AddComponent<FrontEndFlow>();
            flow.Configure(gameCanvas, controller, interfaceFont, background);
            exitButton.GetComponent<Button>().onClick.AddListener(flow.ExitShift);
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

        private void CreateStation(StationId id, string label, Vector2 position, Texture texture, int column, int row, int columns, int rows)
        {
            var target = CreatePanel(id.ToString(), canvasRect, position, new Vector2(300f, 220f), new Color32(255, 244, 221, 215));
            CreateRawImage("Equipment", target, new Vector2(0f, 18f), new Vector2(220f, 168f), texture, AtlasUv(column, row, columns, rows));
            CreatePanel("Label Shade", target, new Vector2(0f, -82f), new Vector2(270f, 42f), new Color32(48, 33, 29, 230));
            CreateText(label, target, new Vector2(0f, -82f), new Vector2(250f, 38f), 20, Cream, FontStyle.Bold);
            var progress = CreateText(string.Empty, target, new Vector2(0f, 70f), new Vector2(150f, 42f), 25, Color.white, FontStyle.Bold);
            target.gameObject.AddComponent<StationView>().Configure(id, progress);
        }

        private static void CreateBackgroundCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera));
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
