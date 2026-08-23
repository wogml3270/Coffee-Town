using UnityEngine;

namespace CoffeeTown.Runtime
{
    public enum BaristaCharacterId
    {
        Jieun = 0,
        Jaehee = 1
    }

    public static class BaristaCharacterCatalog
    {
        private const string SelectionKey = "coffee-town.barista.selected";

        public static BaristaCharacterId Selected =>
            (BaristaCharacterId)Mathf.Clamp(PlayerPrefs.GetInt(SelectionKey, 0), 0, 1);

        public static void Select(BaristaCharacterId id)
        {
            PlayerPrefs.SetInt(SelectionKey, (int)id);
            PlayerPrefs.Save();
        }

        public static string DisplayName(BaristaCharacterId id) =>
            id == BaristaCharacterId.Jieun ? "지은" : "재희";

        public static Texture2D LoadSheet(BaristaCharacterId id) =>
            Resources.Load<Texture2D>(id == BaristaCharacterId.Jieun
                ? "Art/Characters/barista-jieun-sheet-black-v1"
                : "Art/Characters/barista-jaehee-sheet-black-v1");

        public static Rect PoseUv(int column, int rowFromTop)
        {
            const int columns = 4;
            const int rows = 2;
            return new Rect(
                Mathf.Clamp(column, 0, columns - 1) / (float)columns,
                1f - (Mathf.Clamp(rowFromTop, 0, rows - 1) + 1f) / rows,
                1f / columns,
                1f / rows);
        }
    }
}
