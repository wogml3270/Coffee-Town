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

        public StageDefinition(int number, string title, string subtitle, int requiredLevel,
            int targetOrders, float durationSeconds, int goldPerOrder, int experiencePerOrder)
        {
            Number = number;
            Title = title;
            Subtitle = subtitle;
            RequiredLevel = requiredLevel;
            TargetOrders = targetOrders;
            DurationSeconds = durationSeconds;
            GoldPerOrder = goldPerOrder;
            ExperiencePerOrder = experiencePerOrder;
        }
    }

    public static class StageProgression
    {
        private static readonly StageDefinition[] Stages =
        {
            new StageDefinition(1, "첫 영업", "아메리카노 · 카페라떼", 1, 3, 300f, 180, 35),
            new StageDefinition(2, "오전 단골", "주문 속도가 조금 빨라집니다", 2, 4, 270f, 205, 42),
            new StageDefinition(3, "점심 러시", "더 많은 주문 · 더 높은 보상", 3, 5, 255f, 235, 50),
            new StageDefinition(4, "골든 아워", "설비 업그레이드가 중요해집니다", 4, 6, 240f, 270, 58),
            new StageDefinition(5, "동네의 명물", "CHAPTER 1 최종 영업", 5, 7, 225f, 320, 70)
        };

        public static int Count => Stages.Length;
        public static StageDefinition Get(int stageNumber) => Stages[Math.Max(0, Math.Min(Stages.Length - 1, stageNumber - 1))];
        public static bool IsUnlocked(int stageNumber, int cafeLevel) => cafeLevel >= Get(stageNumber).RequiredLevel;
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
