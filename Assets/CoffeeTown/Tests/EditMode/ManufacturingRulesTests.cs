using CoffeeTown.Core;
using NUnit.Framework;

namespace CoffeeTown.Tests
{
    public sealed class ManufacturingRulesTests
    {
        [Test]
        public void WholeBeans_RequireGrinder()
        {
            var state = WorkItemState.NewOrder;
            var wrong = ManufacturingRules.UseStation(state, StationId.EspressoMachine);

            Assert.That(wrong.IsAccepted, Is.False);
            Assert.That(wrong.NextState.Kind, Is.EqualTo(WorkItemKind.WholeBeans));
        }

        [Test]
        public void HotAmericano_FollowsRealStationSequence()
        {
            var state = WorkItemState.NewOrder;
            state = Apply(state, StationId.Grinder);
            state = Apply(state, StationId.Portafilter);
            state = Apply(state, StationId.Tamper);
            state = Apply(state, StationId.EspressoMachine);
            state = Apply(state, StationId.HotCupShelf);
            state = Apply(state, StationId.HotWaterDispenser);

            Assert.That(state.Kind, Is.EqualTo(WorkItemKind.HotAmericano));
        }

        [Test]
        public void Upgrade_ReducesTime_ButKeepsMinimumMultiplier()
        {
            var state = WorkItemState.NewOrder;
            var basic = ManufacturingRules.UseStation(state, StationId.Grinder, 0);
            var upgraded = ManufacturingRules.UseStation(state, StationId.Grinder, 3);
            var maxed = ManufacturingRules.UseStation(state, StationId.Grinder, 99);

            Assert.That(upgraded.DurationSeconds, Is.LessThan(basic.DurationSeconds));
            Assert.That(maxed.DurationSeconds, Is.EqualTo(8f * 0.35f).Within(0.001f));
        }

        private static WorkItemState Apply(WorkItemState state, StationId station)
        {
            var result = ManufacturingRules.UseStation(state, station);
            Assert.That(result.IsAccepted, Is.True);
            return result.NextState;
        }
    }
}
