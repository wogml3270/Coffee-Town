using CoffeeTown.Core;
using CoffeeTown.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace CoffeeTown.Tests
{
    public sealed class ManufacturingRulesTests
    {
        [Test]
        public void GroundCoffee_RequiresEspressoMachine()
        {
            var state = WorkItemState.NewOrder;
            var wrong = ManufacturingRules.UseStation(state, StationId.SteamWand);

            Assert.That(wrong.IsAccepted, Is.False);
            Assert.That(wrong.NextState.Kind, Is.EqualTo(WorkItemKind.GroundCoffee));
        }

        [Test]
        public void HotAmericano_FollowsRealStationSequence()
        {
            var state = WorkItemState.NewOrder;
            state = Apply(state, StationId.EspressoMachine);
            Assert.That(ManufacturingRules.TryCombine(state, new WorkItemState(WorkItemKind.EmptyHotCup, 1f, 0), out state), Is.True);
            state = Apply(state, StationId.HotWaterDispenser);

            Assert.That(state.Kind, Is.EqualTo(WorkItemKind.HotAmericano));
        }

        [Test]
        public void Upgrade_ReducesTime_ButKeepsMinimumMultiplier()
        {
            var state = new WorkItemState(WorkItemKind.GroundCoffee, 1f, 0);
            var basic = ManufacturingRules.UseStation(state, StationId.EspressoMachine, 0);
            var upgraded = ManufacturingRules.UseStation(state, StationId.EspressoMachine, 3);
            var maxed = ManufacturingRules.UseStation(state, StationId.EspressoMachine, 99);

            Assert.That(upgraded.DurationSeconds, Is.LessThan(basic.DurationSeconds));
            Assert.That(maxed.DurationSeconds, Is.EqualTo(12f * 0.35f).Within(0.001f));
        }

        [Test]
        public void StageProgression_UnlocksByCafeLevel()
        {
            Assert.That(StageProgression.IsUnlocked(1, 1), Is.True);
            Assert.That(StageProgression.IsUnlocked(2, 1), Is.False);
            Assert.That(StageProgression.IsUnlocked(2, 2), Is.True);
        }

        [Test]
        public void StageProgression_AwardsStarsFromRemainingTime()
        {
            Assert.That(StageProgression.Stars(160f, 300f), Is.EqualTo(3));
            Assert.That(StageProgression.Stars(80f, 300f), Is.EqualTo(2));
            Assert.That(StageProgression.Stars(20f, 300f), Is.EqualTo(1));
        }

        [Test]
        public void StageMenus_UnlockExactlyOneNewDrinkPerStage()
        {
            Assert.That(StageProgression.Get(1).Menus, Is.EquivalentTo(new[] { MenuKind.HotAmericano, MenuKind.CafeLatte }));
            Assert.That(StageProgression.Get(2).Menus, Does.Contain(MenuKind.IcedAmericano));
            Assert.That(StageProgression.Get(3).Menus, Does.Contain(MenuKind.Lemonade));
            Assert.That(StageProgression.Get(4).Menus, Does.Contain(MenuKind.IcedCafeLatte));
            Assert.That(StageProgression.Get(5).Menus, Does.Contain(MenuKind.GrapefruitAde));
        }

        [Test]
        public void IcedAmericano_RequiresCupIceEspressoAndColdWater()
        {
            Assert.That(ManufacturingRules.TryCombine(Item(WorkItemKind.EmptyColdCup), Item(WorkItemKind.Ice), out var state), Is.True);
            Assert.That(ManufacturingRules.TryCombine(state, Item(WorkItemKind.EspressoShot), out state), Is.True);
            Assert.That(ManufacturingRules.TryCombine(state, Item(WorkItemKind.ColdWater), out state), Is.True);
            Assert.That(state.Kind, Is.EqualTo(WorkItemKind.IcedAmericano));
        }

        [Test]
        public void Lemonade_UsesSparklingWater_NotMilk()
        {
            Assert.That(ManufacturingRules.TryCombine(Item(WorkItemKind.EmptyColdCup), Item(WorkItemKind.Ice), out var state), Is.True);
            Assert.That(ManufacturingRules.TryCombine(state, Item(WorkItemKind.LemonSyrup), out state), Is.True);
            Assert.That(ManufacturingRules.TryCombine(state, Item(WorkItemKind.Milk), out _), Is.False);
            Assert.That(ManufacturingRules.TryCombine(state, Item(WorkItemKind.SparklingWater), out state), Is.True);
            Assert.That(state.Kind, Is.EqualTo(WorkItemKind.Lemonade));
        }

        [Test]
        public void EquipmentUnlocksFollowStageContent()
        {
            Assert.That(StageProgression.IsStationUnlocked(StationId.IceMaker, 1), Is.False);
            Assert.That(StageProgression.IsStationUnlocked(StationId.IceMaker, 2), Is.True);
            Assert.That(StageProgression.IsStationUnlocked(StationId.LemonSyrupDispenser, 2), Is.False);
            Assert.That(StageProgression.IsStationUnlocked(StationId.LemonSyrupDispenser, 3), Is.True);
        }

        [Test]
        public void EveryStage_IsNinetySecondTimeAttack()
        {
            for (var stage = 1; stage <= StageProgression.Count; stage++)
                Assert.That(StageProgression.Get(stage).DurationSeconds, Is.EqualTo(90f));
        }

        [Test]
        public void Fever_ActivatesAtFiveSuccessfulOrders_AndTriplesGold()
        {
            var combo = 0;
            for (var index = 0; index < FeverRules.RequiredCombo; index++)
                combo = FeverRules.NextCombo(combo, true);

            Assert.That(FeverRules.ShouldActivate(combo, false), Is.True);
            Assert.That(FeverRules.Reward(180, true), Is.EqualTo(540));
            Assert.That(FeverRules.DurationSeconds, Is.EqualTo(15f));
        }

        [Test]
        public void FailedOrder_ResetsCombo()
        {
            Assert.That(FeverRules.NextCombo(4, false), Is.Zero);
        }

        [Test]
        public void Contamination_IncreasesActionDurationByThirtyFivePercent()
        {
            Assert.That(GimmickRules.ApplyContamination(10f, false), Is.EqualTo(10f));
            Assert.That(GimmickRules.ApplyContamination(10f, true), Is.EqualTo(13.5f).Within(.001f));
        }

        [Test]
        public void EspressoMachine_OverheatsOnThirdUse()
        {
            var uses = GimmickRules.RegisterEspressoUse(0, out var overheated);
            Assert.That(overheated, Is.False);
            uses = GimmickRules.RegisterEspressoUse(uses, out overheated);
            Assert.That(overheated, Is.False);
            uses = GimmickRules.RegisterEspressoUse(uses, out overheated);
            Assert.That(overheated, Is.True);
            Assert.That(uses, Is.Zero);
        }

        [Test]
        public void OverheatedMachine_RequiresFiveRepairTaps()
        {
            var remaining = GimmickRules.RepairTapCount;
            for (var tap = 0; tap < GimmickRules.RepairTapCount; tap++)
                remaining = GimmickRules.ApplyRepairTap(remaining);
            Assert.That(remaining, Is.Zero);
        }

        [Test]
        public void CafeTileMaps_FillReferenceFrame_AndChangePerStage()
        {
            var first = CafeTileMapView.Build(1);
            var second = CafeTileMapView.Build(2);
            try
            {
                Assert.That(first.width, Is.EqualTo(1920));
                Assert.That(first.height, Is.EqualTo(1088));
                Assert.That(second.GetPixel(16, 16), Is.Not.EqualTo(first.GetPixel(16, 16)));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        private static WorkItemState Item(WorkItemKind kind) => new WorkItemState(kind, 1f, 0);

        private static WorkItemState Apply(WorkItemState state, StationId station)
        {
            var result = ManufacturingRules.UseStation(state, station);
            Assert.That(result.IsAccepted, Is.True);
            return result.NextState;
        }
    }
}
