using System;

namespace CoffeeTown.Core
{
    public static class ManufacturingRules
    {
        public static StationResult UseStation(
            WorkItemState state,
            StationId station,
            int stationUpgradeLevel = 0)
        {
            var baseDuration = 0f;
            var nextKind = state.Kind;
            var message = string.Empty;

            switch (state.Kind, station)
            {
                case (WorkItemKind.GroundCoffee, StationId.EspressoMachine):
                    nextKind = WorkItemKind.EspressoShot;
                    baseDuration = 12f;
                    message = "도징·탬핑·에스프레소 추출 완료";
                    break;
                case (WorkItemKind.HotCupWithEspresso, StationId.HotWaterDispenser):
                    nextKind = WorkItemKind.HotAmericano;
                    baseDuration = 5f;
                    message = "따뜻한 아메리카노 완성";
                    break;
                case (WorkItemKind.Milk, StationId.SteamWand):
                    nextKind = WorkItemKind.SteamedMilk;
                    baseDuration = 7f;
                    message = "우유 스팀 완료";
                    break;
                default:
                    return new StationResult(false, state, 0f, "현재 재료에는 사용할 수 없는 설비입니다");
            }

            var upgrade = Math.Max(0, stationUpgradeLevel);
            var speedMultiplier = Math.Max(0.35f, 1f - upgrade * 0.12f);
            var next = new WorkItemState(nextKind, state.Quality, state.Mistakes);
            return new StationResult(true, next, baseDuration * speedMultiplier, message);
        }

        public static bool TryCombine(WorkItemState first, WorkItemState second, out WorkItemState combined)
        {
            if (Matches(first.Kind, second.Kind, WorkItemKind.EmptyHotCup, WorkItemKind.EspressoShot))
            {
                combined = Merge(first, second, WorkItemKind.HotCupWithEspresso);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.HotCupWithEspresso, WorkItemKind.SteamedMilk))
            {
                combined = Merge(first, second, WorkItemKind.CafeLatte);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.EmptyColdCup, WorkItemKind.Ice))
            {
                combined = Merge(first, second, WorkItemKind.ColdCupWithIce);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.ColdCupWithIce, WorkItemKind.EspressoShot))
            {
                combined = Merge(first, second, WorkItemKind.IcedEspressoBase);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.IcedEspressoBase, WorkItemKind.ColdWater))
            {
                combined = Merge(first, second, WorkItemKind.IcedAmericano);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.IcedEspressoBase, WorkItemKind.Milk))
            {
                combined = Merge(first, second, WorkItemKind.IcedCafeLatte);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.ColdCupWithIce, WorkItemKind.LemonSyrup))
            {
                combined = Merge(first, second, WorkItemKind.LemonadeBase);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.LemonadeBase, WorkItemKind.SparklingWater))
            {
                combined = Merge(first, second, WorkItemKind.Lemonade);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.ColdCupWithIce, WorkItemKind.GrapefruitSyrup))
            {
                combined = Merge(first, second, WorkItemKind.GrapefruitAdeBase);
                return true;
            }
            if (Matches(first.Kind, second.Kind, WorkItemKind.GrapefruitAdeBase, WorkItemKind.SparklingWater))
            {
                combined = Merge(first, second, WorkItemKind.GrapefruitAde);
                return true;
            }
            combined = first;
            return false;
        }

        private static bool Matches(WorkItemKind first, WorkItemKind second, WorkItemKind a, WorkItemKind b) =>
            (first == a && second == b) || (first == b && second == a);

        private static WorkItemState Merge(WorkItemState first, WorkItemState second, WorkItemKind output) =>
            new WorkItemState(output, Math.Min(first.Quality, second.Quality), first.Mistakes + second.Mistakes);
    }
}
