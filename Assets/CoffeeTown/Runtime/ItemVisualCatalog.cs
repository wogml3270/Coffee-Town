using CoffeeTown.Core;
using UnityEngine;

namespace CoffeeTown.Runtime
{
    public readonly struct ItemVisual
    {
        public readonly Texture Texture;
        public readonly Rect Uv;

        public ItemVisual(Texture texture, Rect uv)
        {
            Texture = texture;
            Uv = uv;
        }
    }

    /// <summary>
    /// Keeps inventory meaning independent from atlas coordinates. Items with no
    /// semantically correct atlas cell use a dedicated transparent sprite.
    /// </summary>
    public static class ItemVisualCatalog
    {
        public static ItemVisual Get(WorkItemKind kind, Texture atlas)
        {
            var path = DedicatedPath(kind);
            if (!string.IsNullOrEmpty(path))
            {
                var texture = Resources.Load<Texture2D>(path);
                if (texture != null)
                {
                    texture.filterMode = FilterMode.Point;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    return new ItemVisual(texture, new Rect(0f, 0f, 1f, 1f));
                }
            }

            return new ItemVisual(atlas, ShiftController.ItemUv(kind));
        }

        private static string DedicatedPath(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.GroundCoffee: return "Art/Items/ground-coffee-v1";
                case WorkItemKind.CafeLatte: return "Art/Items/cafe-latte-hot-v1";
                case WorkItemKind.Ice: return "Art/Items/ice-cubes-v1";
                case WorkItemKind.EmptyColdCup: return "Art/Items/empty-cold-cup-v1";
                case WorkItemKind.ColdWater: return "Art/Items/cold-water-v1";
                case WorkItemKind.SparklingWater: return "Art/Items/sparkling-water-v1";
                case WorkItemKind.ColdCupWithIce: return "Art/Items/ice-cubes-v1";
                case WorkItemKind.IcedEspressoBase:
                case WorkItemKind.IcedAmericano: return "Art/Items/iced-americano-v1";
                case WorkItemKind.IcedCafeLatte: return "Art/Items/cafe-latte-iced-v1";
                case WorkItemKind.LemonSyrup:
                case WorkItemKind.LemonadeBase: return "Art/Items/lemon-syrup-v1";
                case WorkItemKind.Lemonade: return "Art/Items/lemonade-v1";
                case WorkItemKind.GrapefruitSyrup:
                case WorkItemKind.GrapefruitAdeBase: return "Art/Items/grapefruit-syrup-v1";
                case WorkItemKind.GrapefruitAde: return "Art/Items/grapefruit-ade-v1";
                default: return null;
            }
        }
    }
}
