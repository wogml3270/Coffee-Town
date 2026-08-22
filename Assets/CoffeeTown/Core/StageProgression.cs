using System;

namespace CoffeeTown.Core
{
    public readonly struct StageDefinition
    {
        public int Number { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public int RequiredLevel { get; }
        public int TargetOrders { get; }
        public float DurationSeconds { get; }
        public int GoldPerOrder { get; }
        public int ExperiencePerOrder { get; }
        public MenuKind[] Menus { get; }

        public StageDefinition(int number, string title, string subtitle, int requiredLevel,
            int targetOrders, float durationSeconds, int goldPerOrder, int experiencePerOrder, params MenuKind[] menus)
        {
            Number = number;
            Title = title;
            Subtitle = subtitle;
            RequiredLevel = requiredLevel;
            TargetOrders = targetOrders;
            DurationSeconds = durationSeconds;
            GoldPerOrder = goldPerOrder;
            ExperiencePerOrder = experiencePerOrder;
            Menus = menus ?? Array.Empty<MenuKind>();
        }
    }

    public static class StageProgression
    {
        private static readonly StageDefinition[] Stages =
        {
            new StageDefinition(1, "첫 영업", "아메리카노 · 카페라떼", 1, 3, 300f, 180, 35,
                MenuKind.HotAmericano, MenuKind.CafeLatte),
            new StageDefinition(2, "차가운 첫 주문", "아이스 아메리카노 해금", 2, 4, 285f, 205, 42,
                MenuKind.HotAmericano, MenuKind.CafeLatte, MenuKind.IcedAmericano),
            new StageDefinition(3, "상큼한 오후", "레몬에이드 해금", 3, 5, 275f, 235, 50,
                MenuKind.HotAmericano, MenuKind.CafeLatte, MenuKind.IcedAmericano, MenuKind.Lemonade),
            new StageDefinition(4, "점심 러시", "아이스 카페라떼 해금", 4, 6, 265f, 270, 58,
                MenuKind.HotAmericano, MenuKind.CafeLatte, MenuKind.IcedAmericano, MenuKind.Lemonade, MenuKind.IcedCafeLatte),
            new StageDefinition(5, "동네의 명물", "자몽에이드 · CHAPTER 1 피날레", 5, 7, 255f, 320, 70,
                MenuKind.HotAmericano, MenuKind.CafeLatte, MenuKind.IcedAmericano, MenuKind.Lemonade, MenuKind.IcedCafeLatte, MenuKind.GrapefruitAde)
        };

        public static int Count => Stages.Length;
        public static StageDefinition Get(int stageNumber) => Stages[Math.Max(0, Math.Min(Stages.Length - 1, stageNumber - 1))];
        public static bool IsUnlocked(int stageNumber, int cafeLevel) => cafeLevel >= Get(stageNumber).RequiredLevel;
        public static bool IsStationUnlocked(StationId station, int stageNumber)
        {
            switch (station)
            {
                case StationId.IceMaker:
                case StationId.ColdCupShelf:
                case StationId.ColdWaterDispenser: return stageNumber >= 2;
                case StationId.LemonSyrupDispenser:
                case StationId.SparklingWaterDispenser: return stageNumber >= 3;
                case StationId.GrapefruitSyrupDispenser: return stageNumber >= 5;
                default: return true;
            }
        }
        public static int ExperienceFloor(int level) => Math.Max(0, level - 1) * 100;
        public static int ExperienceCeiling(int level) => Math.Max(1, level) * 100;

        public static float LevelProgress(int experience, int level)
        {
            var floor = ExperienceFloor(level);
            var ceiling = ExperienceCeiling(level);
            return Math.Max(0f, Math.Min(1f, (experience - floor) / (float)Math.Max(1, ceiling - floor)));
        }

        public static int Stars(float remainingSeconds, float durationSeconds)
        {
            if (durationSeconds <= 0f) return 1;
            var ratio = remainingSeconds / durationSeconds;
            return ratio >= .5f ? 3 : ratio >= .2f ? 2 : 1;
        }
    }
}
