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
        private Texture2D characterAtlas;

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
            characterAtlas = Resources.Load<Texture2D>("Art/Characters/barista-animation-v4");
            var background = Resources.Load<Texture2D>("Art/Backgrounds/cafe-workbench");

            ConfigureTexture(equipmentAtlas);
            ConfigureTexture(animatedEquipmentAtlas);
            ConfigureTexture(itemAtlas);
            ConfigureTexture(characterAtlas);
            ConfigureTexture(background);
            CreateBackgroundCamera();
            CreateCanvas();

            CreateRawImage("Cafe Background", canvasRect, Vector2.zero, new Vector2(1920f, 1080f), background, new Rect(0f, 0f, 1f, 1f));
            CreatePanel("Top Shade", canvasRect, new Vector2(0f, 462f), new Vector2(1920f, 156f), new Color32(31, 22, 22, 220));

            CreateText("COFFEE TOWN", canvasRect, new Vector2(-770f, 500f), new Vector2(320f, 46f), 28, Cream, FontStyle.Bold);
            var level = CreateText("CAFE Lv.1  ·  XP 0/100", canvasRect, new Vector2(-660f, 450f), new Vector2(430f, 42f), 23, Color.white, FontStyle.Bold);
            var timer = CreateText("75s", canvasRect, new Vector2(0f, 472f), new Vector2(180f, 58f), 34, Color.white, FontStyle.Bold);
            var gold = CreateText("150 G", canvasRect, new Vector2(610f, 472f), new Vector2(220f, 46f), 25, Cream, FontStyle.Bold);

            CreatePanel("Order Card", canvasRect, new Vector2(0f, 342f), new Vector2(830f, 112f), new Color32(255, 245, 225, 238));
            CreateText("ORDER 01", canvasRect, new Vector2(-275f, 362f), new Vector2(220f, 42f), 24, Coral, FontStyle.Bold);
            CreateText("따뜻한 아메리카노", canvasRect, new Vector2(65f, 360f), new Vector2(430f, 44f), 30, Espresso, FontStyle.Bold);
            var status = CreateText("WASD로 이동 · 설비 앞에서 SPACE로 작업", canvasRect, new Vector2(0f, 320f), new Vector2(760f, 34f), 19, Sage, FontStyle.Normal);

            CreateStation(StationId.Grinder, "그라인더", new Vector2(-705f, 75f), animatedEquipmentAtlas, 0, 0, 8, 3, true);
            CreateStation(StationId.Portafilter, "포터필터", new Vector2(-355f, 75f), itemAtlas, 1, 0, 4, 3);
            CreateStation(StationId.Tamper, "탬핑", new Vector2(-5f, 75f), equipmentAtlas, 2, 0, 4, 2);
            CreateStation(StationId.EspressoMachine, "에스프레소 머신", new Vector2(345f, 75f), animatedEquipmentAtlas, 1, 0, 8, 3, true);
            CreateStation(StationId.HotCupShelf, "따뜻한 컵", new Vector2(695f, 75f), animatedEquipmentAtlas, 6, 0, 8, 3, true);
            CreateStation(StationId.HotWaterDispenser, "온수 디스펜서", new Vector2(-240f, -210f), animatedEquipmentAtlas, 3, 0, 8, 3, true);
            CreateStation(StationId.ServeCounter, "픽업 벨", new Vector2(240f, -210f), animatedEquipmentAtlas, 7, 0, 8, 3, true);

            RawImage character = null;
            if (characterAtlas != null)
            {
                character = CreateRawImage("Barista", canvasRect, new Vector2(-650f, -335f), new Vector2(168f, 224f), characterAtlas, AtlasUv(0, 0, 4, 2));
                character.raycastTarget = false;
                var player = character.gameObject.AddComponent<AtlasAnimationPlayer>();
                player.Configure(character, 4, 2, 0, 6f);
                player.SetClip(0, 0, 1);
            }

            CreatePanel("Tray", canvasRect, new Vector2(0f, -420f), new Vector2(370f, 190f), new Color32(40, 29, 26, 225));
            var itemImage = CreateRawImage("Work Item", canvasRect, new Vector2(0f, -405f), new Vector2(150f, 150f), itemAtlas, AtlasUv(0, 0, 4, 3));
            var itemLabel = CreateText("원두", canvasRect, new Vector2(0f, -500f), new Vector2(340f, 40f), 22, Cream, FontStyle.Bold);

            var exitButton = CreateButton("Exit Shift", canvasRect, new Vector2(-790f, -448f), new Vector2(260f, 70f), new Color32(97, 68, 64, 255));
            CreateText("영업 포기", exitButton, Vector2.zero, new Vector2(230f, 55f), 21, Color.white, FontStyle.Bold);
            var settingsButton = CreateButton("Settings", canvasRect, new Vector2(800f, 472f), new Vector2(160f, 58f), new Color32(43, 35, 37, 230));
            CreateText("설정", settingsButton, Vector2.zero, new Vector2(130f, 44f), 20, Cream, FontStyle.Bold);
            CreateText("WASD 이동  ·  SPACE 상호작용 / 타이밍", canvasRect, new Vector2(620f, -448f), new Vector2(520f, 60f), 20, Cream, FontStyle.Bold);

            var controller = gameObject.AddComponent<ShiftController>();
            controller.Configure(itemLabel, itemImage, status, gold, level, timer, null);
            if (character != null)
            {
                gameObject.AddComponent<PlayerBaristaController>().Configure(
                    controller,
                    character.rectTransform,
                    itemImage.rectTransform,
                    canvasRect);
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

        private void CreateStation(StationId id, string label, Vector2 position, Texture texture, int column, int row, int columns, int rows, bool animatedStates = false)
        {
            var target = CreatePanel(id.ToString(), canvasRect, position, new Vector2(300f, 230f), new Color32(35, 22, 20, 22));
            var equipment = CreateRawImage("Equipment", target, new Vector2(0f, 12f), new Vector2(260f, 188f), texture, AtlasUv(column, row, columns, rows));
            CreatePanel("Label Shade", target, new Vector2(0f, -90f), new Vector2(250f, 38f), new Color32(40, 27, 25, 220));
            CreateText(label, target, new Vector2(0f, -90f), new Vector2(230f, 34f), 18, Cream, FontStyle.Bold);
            var progressTrack = CreatePanel("Timing Track", target, new Vector2(0f, 91f), new Vector2(250f, 18f), new Color32(32, 25, 25, 230));
            var fillRect = CreatePanel("Timing Fill", progressTrack, Vector2.zero, new Vector2(238f, 10f), new Color32(232, 156, 79, 255));
            var fill = fillRect.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            progressTrack.gameObject.SetActive(false);
            var progress = CreateText(string.Empty, target, new Vector2(0f, 68f), new Vector2(150f, 36f), 22, Color.white, FontStyle.Bold);
            target.gameObject.AddComponent<StationView>().Configure(id, progress, animatedStates ? equipment : null, column, columns, rows, fill);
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
