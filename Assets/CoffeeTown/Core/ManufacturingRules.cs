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
                case (WorkItemKind.WholeBeans, StationId.Grinder):
                    nextKind = WorkItemKind.GroundCoffee;
                    baseDuration = 8f;
                    message = "원두 분쇄 완료";
                    break;
                case (WorkItemKind.GroundCoffee, StationId.Portafilter):
                    nextKind = WorkItemKind.LoadedPortafilter;
                    baseDuration = 2.5f;
                    message = "포터필터 도징 완료";
                    break;
                case (WorkItemKind.LoadedPortafilter, StationId.Tamper):
                    nextKind = WorkItemKind.TampedPortafilter;
                    baseDuration = 4f;
                    message = "탬핑 완료";
                    break;
                case (WorkItemKind.TampedPortafilter, StationId.EspressoMachine):
                    nextKind = WorkItemKind.EspressoShot;
                    baseDuration = 12f;
                    message = "에스프레소 추출 완료";
                    break;
                case (WorkItemKind.EspressoShot, StationId.HotCupShelf):
                    nextKind = WorkItemKind.HotCupWithEspresso;
                    baseDuration = 1.5f;
                    message = "따뜻한 컵 준비 완료";
                    break;
                case (WorkItemKind.HotCupWithEspresso, StationId.HotWaterDispenser):
                    nextKind = WorkItemKind.HotAmericano;
                    baseDuration = 5f;
                    message = "따뜻한 아메리카노 완성";
                    break;
                case (WorkItemKind.HotAmericano, StationId.ServeCounter):
                    nextKind = WorkItemKind.Served;
                    baseDuration = 1f;
                    message = "주문 제공 완료";
                    break;
                default:
                    return new StationResult(false, state, 0f, "현재 재료에는 사용할 수 없는 설비입니다");
            }

            var upgrade = Math.Max(0, stationUpgradeLevel);
            var speedMultiplier = Math.Max(0.35f, 1f - upgrade * 0.12f);
            var next = new WorkItemState(nextKind, state.Quality, state.Mistakes);
            return new StationResult(true, next, baseDuration * speedMultiplier, message);
        }
    }
}
