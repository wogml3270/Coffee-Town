using System;

namespace CoffeeTown.Core
{
    public static class GimmickRules
    {
        public const float ContaminationDurationMultiplier = 1.35f;
        public const int EspressoUsesBeforeOverheat = 3;
        public const int RepairTapCount = 5;

        public static float ApplyContamination(float durationSeconds, bool contaminated) =>
            Math.Max(0f, durationSeconds) * (contaminated ? ContaminationDurationMultiplier : 1f);

        public static int RegisterEspressoUse(int currentUses, out bool overheated)
        {
            var next = Math.Max(0, currentUses) + 1;
            overheated = next >= EspressoUsesBeforeOverheat;
            return overheated ? 0 : next;
        }

        public static int ApplyRepairTap(int remainingTaps) => Math.Max(0, remainingTaps - 1);
    }
}
