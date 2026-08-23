using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    /// <summary>
    /// Builds the cafe from a deterministic 32 px tile palette. The resulting map
    /// always covers the full reference frame and changes palette per stage.
    /// </summary>
    public sealed class CafeTileMapView : MonoBehaviour
    {
        public const int TileSize = 32;
        public const int Columns = 60;
        public const int Rows = 34;

        public Texture2D CurrentTexture { get; private set; }

        private RawImage target;
        private Texture2D referenceTexture;
        private bool ownsCurrentTexture;
        private int currentStage = -1;

        public void Configure(RawImage image, Texture2D reference, int stageNumber = 1)
        {
            target = image;
            referenceTexture = reference;
            SetStage(stageNumber);
        }

        public void SetStage(int stageNumber)
        {
            var safeStage = Mathf.Max(1, stageNumber);
            if (currentStage == safeStage && CurrentTexture != null) return;
            currentStage = safeStage;
            if (CurrentTexture != null && ownsCurrentTexture) Destroy(CurrentTexture);
            CurrentTexture = ResolveReferenceTexture(safeStage) ?? referenceTexture;
            ownsCurrentTexture = CurrentTexture == null;
            if (ownsCurrentTexture) CurrentTexture = Build(safeStage);
            if (target != null)
            {
                target.texture = CurrentTexture;
                target.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        private void OnDestroy()
        {
            if (CurrentTexture != null && ownsCurrentTexture) Destroy(CurrentTexture);
        }

        private Texture2D ResolveReferenceTexture(int stageNumber)
        {
            // The authored cafe backgrounds are the visual source of truth. They retain
            // the perspective, lighting and counter joins that procedural color tiles lost.
            // Layout variants need their own station coordinates; until those are authored,
            // keep every stage on the one background that matches the current station layout.
            return Resources.Load<Texture2D>("Art/Backgrounds/cafe-tile-workbar-v1");
        }

        public static Texture2D Build(int stageNumber)
        {
            var texture = new Texture2D(Columns * TileSize, Rows * TileSize, TextureFormat.RGBA32, false)
            {
                name = $"Cafe Tile Map Stage {stageNumber}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var palette = Palette.For(stageNumber);
            var pixels = new Color32[texture.width * texture.height];

            for (var row = 0; row < Rows; row++)
            for (var column = 0; column < Columns; column++)
            {
                var tile = ResolveTile(column, row);
                PaintTile(pixels, texture.width, column, row, tile, palette, stageNumber);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static TileKind ResolveTile(int x, int y)
        {
            if (y >= 28) return y == 28 ? TileKind.WallTrim : TileKind.Wall;
            if (y >= 20) return y == 20 ? TileKind.CounterToe : y == 27 ? TileKind.CounterTop : TileKind.CounterFront;

            var leftCounter = x <= 11 && y >= 3;
            var rightCounter = x >= 48 && y >= 3;
            var serviceCounter = x >= 38 && y >= 2 && y <= 8;
            if (leftCounter || rightCounter || serviceCounter)
            {
                if (y == 19 || y == 8) return TileKind.CounterTop;
                if (x == 11 || x == 48 || y == 3) return TileKind.CounterEdge;
                return TileKind.CounterFront;
            }
            return TileKind.Floor;
        }

        private static void PaintTile(Color32[] pixels, int width, int tileX, int tileY, TileKind kind, Palette palette, int stage)
        {
            var originX = tileX * TileSize;
            var originY = tileY * TileSize;
            for (var py = 0; py < TileSize; py++)
            for (var px = 0; px < TileSize; px++)
            {
                var color = BaseColor(kind, palette);
                var edge = px == 0 || py == 0;
                var highlight = px == 1 || py == TileSize - 2;
                var seed = (tileX * 31 + tileY * 17 + px * 7 + py * 13 + stage * 19) & 31;

                if (edge) color = Darken(color, (byte)(kind == TileKind.Floor ? 10 : 18));
                else if (highlight && kind != TileKind.Floor) color = Lighten(color, 10);
                else if (seed == 0) color = Lighten(color, 5);

                if (kind == TileKind.Floor && (px == 1 || py == 1)) color = Darken(color, 9);
                if (kind == TileKind.Wall && py == 7) color = Darken(color, 7);
                if (kind == TileKind.CounterFront && px > 4 && px < 28 && py == 9) color = palette.Brass;
                if (kind == TileKind.CounterFront && (px == 4 || px == 27)) color = Darken(color, 13);
                if (kind == TileKind.CounterTop && py > 23) color = Darken(color, 16);
                if (kind == TileKind.CounterToe && py < 7) color = Darken(color, 28);

                pixels[(originY + py) * width + originX + px] = color;
            }
        }

        private static Color32 BaseColor(TileKind kind, Palette palette)
        {
            switch (kind)
            {
                case TileKind.Wall: return palette.Wall;
                case TileKind.WallTrim: return palette.Trim;
                case TileKind.CounterTop: return palette.CounterTop;
                case TileKind.CounterFront:
                case TileKind.CounterEdge: return palette.CounterFront;
                case TileKind.CounterToe: return palette.CounterToe;
                default: return palette.Floor;
            }
        }

        private static Color32 Lighten(Color32 value, byte amount) => new Color32(
            (byte)Mathf.Min(255, value.r + amount), (byte)Mathf.Min(255, value.g + amount),
            (byte)Mathf.Min(255, value.b + amount), value.a);

        private static Color32 Darken(Color32 value, byte amount) => new Color32(
            (byte)Mathf.Max(0, value.r - amount), (byte)Mathf.Max(0, value.g - amount),
            (byte)Mathf.Max(0, value.b - amount), value.a);

        private enum TileKind { Floor, Wall, WallTrim, CounterTop, CounterFront, CounterEdge, CounterToe }

        private readonly struct Palette
        {
            public readonly Color32 Floor, Wall, Trim, CounterTop, CounterFront, CounterToe, Brass;

            private Palette(Color32 floor, Color32 wall, Color32 trim, Color32 top, Color32 front, Color32 toe, Color32 brass)
            {
                Floor = floor; Wall = wall; Trim = trim; CounterTop = top; CounterFront = front; CounterToe = toe; Brass = brass;
            }

            public static Palette For(int stage)
            {
                switch ((stage - 1) % 5)
                {
                    case 1: return new Palette(C(201, 184, 157), C(223, 215, 195), C(86, 111, 93), C(166, 122, 82), C(53, 78, 70), C(31, 49, 46), C(213, 166, 73));
                    case 2: return new Palette(C(188, 181, 164), C(215, 211, 197), C(73, 95, 110), C(151, 112, 80), C(46, 65, 82), C(27, 39, 51), C(205, 153, 61));
                    case 3: return new Palette(C(207, 185, 151), C(231, 217, 190), C(116, 80, 72), C(174, 119, 72), C(75, 49, 47), C(43, 29, 30), C(222, 169, 72));
                    case 4: return new Palette(C(182, 177, 158), C(213, 207, 188), C(70, 91, 76), C(143, 106, 72), C(45, 67, 56), C(25, 42, 35), C(193, 151, 69));
                    default: return new Palette(C(212, 193, 164), C(230, 219, 199), C(82, 105, 83), C(164, 113, 72), C(54, 75, 62), C(31, 45, 39), C(218, 168, 73));
                }
            }

            private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);
        }
    }
}
