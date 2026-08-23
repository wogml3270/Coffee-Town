namespace CoffeeTown.Core
{
    public static class FeverRules
    {
        public const int RequiredCombo = 5;
        public const float DurationSeconds = 15f;
        public const int GoldMultiplier = 3;

        public static int NextCombo(int currentCombo, bool orderSucceeded) =>
            orderSucceeded ? currentCombo + 1 : 0;

        public static bool ShouldActivate(int combo, bool isAlreadyActive) =>
            !isAlreadyActive && combo >= RequiredCombo;

        public static int Reward(int baseGold, bool feverActive) =>
            baseGold * (feverActive ? GoldMultiplier : 1);
    }
}
