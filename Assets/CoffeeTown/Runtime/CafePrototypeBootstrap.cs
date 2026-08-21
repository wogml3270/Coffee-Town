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
            // HUD is deliberately kept off the cafe floor. The cafe itself is the game screen.
            CreatePanel("Top HUD", canvasRect, new Vector2(0f, 486f), new Vector2(1920f, 108f), new Color32(31, 22, 22, 235));
            var level = CreateText("CAFE Lv.1  ·  XP 0/100", canvasRect, new Vector2(-740f, 486f), new Vector2(390f, 44f), 22, Cream, FontStyle.Bold);
            var gold = CreateText("150 G", canvasRect, new Vector2(470f, 486f), new Vector2(190f, 44f), 24, Cream, FontStyle.Bold);

            var orderCard = CreatePanel("Current Order Ticket", canvasRect, new Vector2(-565f, 370f), new Vector2(680f, 118f), new Color32(255, 245, 225, 246));
            CreatePanel("Order Accent", orderCard, new Vector2(-328f, 0f), new Vector2(16f, 118f), Coral);
            CreateText("ORDER 01", orderCard, new Vector2(-220f, 22f), new Vector2(190f, 35f), 20, Coral, FontStyle.Bold);
            CreateText("따뜻한 아메리카노", orderCard, new Vector2(65f, 22f), new Vector2(360f, 40f), 28, Espresso, FontStyle.Bold);
            var timer = CreateText("75s", orderCard, new Vector2(270f, -28f), new Vector2(120f, 40f), 28, Coral, FontStyle.Bold);
            CreateText("주문 취소까지", orderCard, new Vector2(105f, -28f), new Vector2(190f, 30f), 17, Sage, FontStyle.Normal);

            // Fixed cafe fixtures: back bar, central prep island, and a separate pickup counter.
            CreatePanel("Back Bar Shadow", canvasRect, new Vector2(0f, 142f), new Vector2(1710f, 286f), new Color32(45, 27, 24, 220));
            CreatePanel("Back Bar Worktop", canvasRect, new Vector2(0f, 38f), new Vector2(1710f, 42f), new Color32(173, 112, 72, 255));
            CreatePanel("Prep Island", canvasRect, new Vector2(-130f, -180f), new Vector2(790f, 220f), new Color32(73, 43, 35, 142));
            CreatePanel("Prep Island Edge", canvasRect, new Vector2(-130f, -273f), new Vector2(790f, 34f), new Color32(154, 92, 60, 175));
            CreatePanel("Pickup Counter", canvasRect, new Vector2(650f, -195f), new Vector2(300f, 230f), new Color32(65, 39, 34, 150));

            CreateStation(StationId.Grinder, "그라인더", new Vector2(-675f, 150f), animatedEquipmentAtlas, 0, 0, 8, 3, true);
            CreateStation(StationId.EspressoMachine, "에스프레소 머신", new Vector2(-290f, 150f), animatedEquipmentAtlas, 1, 0, 8, 3, true);
            CreateStation(StationId.HotWaterDispenser, "온수", new Vector2(105f, 150f), animatedEquipmentAtlas, 3, 0, 8, 3, true);
            CreateStation(StationId.HotCupShelf, "컵 선반", new Vector2(500f, 150f), animatedEquipmentAtlas, 6, 0, 8, 3, true);
            CreateStation(StationId.Portafilter, "포터필터", new Vector2(-330f, -155f), itemAtlas, 1, 0, 4, 3);
            CreateStation(StationId.Tamper, "탬핑 매트", new Vector2(75f, -155f), equipmentAtlas, 2, 0, 4, 2);
            CreateStation(StationId.ServeCounter, "픽업 벨", new Vector2(650f, -190f), animatedEquipmentAtlas, 7, 0, 8, 3, true);

            var statusPanel = CreatePanel("Context Prompt", canvasRect, new Vector2(0f, -454f), new Vector2(760f, 64f), new Color32(31, 22, 22, 235));
            var status = CreateText("가까운 설비로 이동한 뒤  SPACE", statusPanel, Vector2.zero, new Vector2(710f, 42f), 20, Cream, FontStyle.Bold);

            RawImage character = null;
            if (characterAtlas != null)
            {
                character = CreateRawImage("Barista", canvasRect, new Vector2(-720f, -270f), new Vector2(144f, 192f), characterAtlas, AtlasUv(0, 0, 4, 2));
                character.raycastTarget = false;
                var player = character.gameObject.AddComponent<AtlasAnimationPlayer>();
                player.Configure(character, 4, 2, 0, 6f);
                player.SetClip(0, 0, 1);
            }

            var heldItemPanel = CreatePanel("Held Item HUD", canvasRect, new Vector2(-720f, -444f), new Vector2(330f, 82f), new Color32(31, 22, 22, 235));
            CreateText("보유 작업물", heldItemPanel, new Vector2(-95f, 18f), new Vector2(120f, 24f), 15, new Color32(202, 178, 155, 255), FontStyle.Normal);
            var itemLabel = CreateText("원두", heldItemPanel, new Vector2(-70f, -16f), new Vector2(170f, 34f), 21, Cream, FontStyle.Bold);
            var itemImage = CreateRawImage("Work Item", canvasRect, new Vector2(-720f, -180f), new Vector2(72f, 72f), itemAtlas, AtlasUv(0, 0, 4, 3));

            var exitButton = CreateButton("Exit Shift", canvasRect, new Vector2(700f, 486f), new Vector2(150f, 54f), new Color32(97, 68, 64, 255));
            CreateText("영업 포기", exitButton, Vector2.zero, new Vector2(130f, 42f), 18, Color.white, FontStyle.Bold);
            var settingsButton = CreateButton("Settings", canvasRect, new Vector2(850f, 486f), new Vector2(110f, 54f), new Color32(43, 35, 37, 230));
            CreateText("설정", settingsButton, Vector2.zero, new Vector2(90f, 42f), 18, Cream, FontStyle.Bold);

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
            var target = CreatePanel(id.ToString(), canvasRect, position, new Vector2(245f, 190f), new Color32(35, 22, 20, 8));
            var equipment = CreateRawImage("Equipment", target, new Vector2(0f, 8f), new Vector2(205f, 148f), texture, AtlasUv(column, row, columns, rows));
            CreatePanel("Label Shade", target, new Vector2(0f, -72f), new Vector2(205f, 32f), new Color32(40, 27, 25, 205));
            CreateText(label, target, new Vector2(0f, -72f), new Vector2(190f, 28f), 16, Cream, FontStyle.Bold);
            var progressTrack = CreatePanel("Timing Track", target, new Vector2(0f, 76f), new Vector2(205f, 16f), new Color32(32, 25, 25, 230));
            var fillRect = CreatePanel("Timing Fill", progressTrack, Vector2.zero, new Vector2(195f, 8f), new Color32(232, 156, 79, 255));
            var fill = fillRect.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            progressTrack.gameObject.SetActive(false);
            var progress = CreateText(string.Empty, target, new Vector2(0f, 54f), new Vector2(130f, 30f), 19, Color.white, FontStyle.Bold);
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
