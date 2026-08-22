using System;
using System.Collections;
using System.Collections.Generic;
using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class ShiftController : MonoBehaviour
    {
        public bool IsProcessing => busyStations.Count > 0;
        public bool HasStarted { get; private set; }
        public int Gold => gold;
        public int Experience => experience;
        public int Level => level;
        public int OrdersServed => ordersServed;
        public MenuKind CurrentOrder => currentOrder;
        public int CurrentStage => currentStage.Number;
        public int TargetOrders => currentStage.TargetOrders;
        public float RemainingSeconds => remainingSeconds;
        public event Action ProgressChanged;
        public event Action<bool, int, int> ShiftFinished;

        private readonly Dictionary<StationId, int> upgrades = new Dictionary<StationId, int>();
        private readonly Dictionary<StationId, float> readyTimes = new Dictionary<StationId, float>();
        private readonly HashSet<StationId> busyStations = new HashSet<StationId>();
        private readonly List<InventorySlotView> slotViews = new List<InventorySlotView>();
        private readonly WorkItemState?[] inventory = new WorkItemState?[6];
        private Text toastLabel, goldLabel, levelLabel, timerLabel, orderNameLabel;
        private Image patienceFill;
        private int gold = 150, experience, level = 1, ordersServed;
        private int shiftStartGold, shiftStartExperience, shiftStartLevel, toastVersion, reservedSlots;
        private StageDefinition currentStage = StageProgression.Get(1);
        private float remainingSeconds = 300f;
        private MenuKind currentOrder = MenuKind.HotAmericano;

        public void Configure(Text toast, Text goldText, Text levelText, Text timer, Text orderName, Image patience)
        {
            toastLabel = toast; goldLabel = goldText; levelLabel = levelText; timerLabel = timer;
            orderNameLabel = orderName; patienceFill = patience; HideToast(); RefreshAll();
        }

        public void RegisterInventorySlot(InventorySlotView view) { slotViews.Add(view); view.Refresh(); }
        public bool HasInventoryItem(int index) => index >= 0 && index < inventory.Length && inventory[index].HasValue;
        public WorkItemState? GetInventoryItem(int index) => index >= 0 && index < inventory.Length ? inventory[index] : null;
        public int FindInventoryItem(WorkItemKind kind) { for (var i = 0; i < inventory.Length; i++) if (inventory[i]?.Kind == kind) return i; return -1; }
        public void SetOrderForQa(MenuKind menu) { currentOrder = menu; RefreshAll(); }

        private void Update()
        {
            if (!HasStarted) return;
            remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
            if (remainingSeconds <= 0f) { FinishShift(false); return; }
            if (timerLabel != null) timerLabel.text = $"{Mathf.CeilToInt(remainingSeconds):00}s";
            if (patienceFill != null)
            {
                patienceFill.fillAmount = remainingSeconds / currentStage.DurationSeconds;
                patienceFill.color = patienceFill.fillAmount < .2f ? new Color32(235, 82, 82, 255) : new Color32(231, 111, 86, 255);
            }
        }

        public bool TryActivateGenerator(StationView station)
        {
            if (!HasStarted || busyStations.Contains(station.Station)) return false;
            if (!Generator(station.Station, out var output, out var production, out var cooldown)) return false;
            if (readyTimes.TryGetValue(station.Station, out var readyAt) && Time.time < readyAt)
            { ShowToast($"재사용까지 {readyAt - Time.time:0.0}초 남았습니다"); return false; }
            if (EmptySlotCount() <= reservedSlots) { ShowToast("인벤토리가 가득 찼습니다"); return false; }
            var upgrade = GetUpgradeLevel(station.Station);
            reservedSlots++;
            StartCoroutine(Generate(station, output, production * Mathf.Max(.4f, 1f - upgrade * .1f), cooldown * Mathf.Max(.35f, 1f - upgrade * .12f)));
            return true;
        }

        public bool TryProcessInventory(int slot, StationView station)
        {
            if (!HasStarted || busyStations.Contains(station.Station) || !HasInventoryItem(slot)) return false;
            if (station.Station == StationId.ServeCounter) return Serve(slot);
            var result = ManufacturingRules.UseStation(inventory[slot].Value, station.Station, GetUpgradeLevel(station.Station));
            if (!result.IsAccepted) { ShowToast(result.Message); return false; }
            inventory[slot] = null; RefreshInventory(); StartCoroutine(Process(station, result)); return true;
        }

        public bool TryCombineInventory(int source, int target)
        {
            if (!HasInventoryItem(source) || !HasInventoryItem(target)) return false;
            if (!ManufacturingRules.TryCombine(inventory[source].Value, inventory[target].Value, out var result))
            { ShowToast("두 아이템은 조합할 수 없습니다"); return false; }
            inventory[source] = null; inventory[target] = result; RefreshInventory();
            ShowToast($"{DisplayName(result.Kind)} 완성"); return true;
        }

        private IEnumerator Generate(StationView station, WorkItemKind output, float production, float cooldown)
        {
            busyStations.Add(station.Station); GameAudio.Instance?.Play("station-start");
            for (var elapsed = 0f; elapsed < production; elapsed += Time.deltaTime)
            { station.SetProgress(Mathf.Clamp01(elapsed / production), false, "생성 중"); yield return null; }
            station.SetProgress(0f); busyStations.Remove(station.Station); reservedSlots--; AddItem(new WorkItemState(output, 1f, 0));
            ShowToast($"{DisplayName(output)} 생성 완료"); GameAudio.Instance?.Play("station-complete");
            readyTimes[station.Station] = Time.time + cooldown; StartCoroutine(Cooldown(station, cooldown));
        }

        private IEnumerator Cooldown(StationView station, float duration)
        {
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            { station.SetCooldown(Mathf.Clamp01(elapsed / duration), duration - elapsed); yield return null; }
            station.SetCooldown(1f, 0f);
        }

        private IEnumerator Process(StationView station, StationResult result)
        {
            busyStations.Add(station.Station); GameAudio.Instance?.Play("station-start");
            for (var elapsed = 0f; elapsed < result.DurationSeconds; elapsed += Time.deltaTime)
            { station.SetProgress(Mathf.Clamp01(elapsed / result.DurationSeconds), false, "작업 중"); yield return null; }
            station.SetProgress(0f); busyStations.Remove(station.Station); AddItem(result.NextState);
            ShowToast(result.Message); GameAudio.Instance?.Play("station-complete");
        }

        private bool Serve(int slot)
        {
            var kind = inventory[slot].Value.Kind;
            if (!((kind == WorkItemKind.HotAmericano && currentOrder == MenuKind.HotAmericano) || (kind == WorkItemKind.CafeLatte && currentOrder == MenuKind.CafeLatte)))
            { ShowToast("현재 주문과 다른 음료입니다"); return false; }
            inventory[slot] = null; ordersServed++; gold += currentStage.GoldPerOrder; experience += currentStage.ExperiencePerOrder; RefreshInventory();
            while (experience >= level * 100) level++;
            GameAudio.Instance?.Play("order-complete"); ShowToast($"주문 완료 · {currentStage.GoldPerOrder}G ({ordersServed}/{TargetOrders})");
            if (ordersServed >= TargetOrders) FinishShift(true); else { NextOrder(); RefreshAll(); }
            return true;
        }

        public void BeginShift(int stageNumber = 1)
        {
            currentStage = StageProgression.Get(stageNumber);
            StopAllCoroutines(); shiftStartGold = gold; shiftStartExperience = experience; shiftStartLevel = level;
            Array.Clear(inventory, 0, inventory.Length); readyTimes.Clear(); busyStations.Clear(); reservedSlots = 0; ordersServed = 0;
            remainingSeconds = currentStage.DurationSeconds; HasStarted = true; NextOrder(); RefreshAll();
            ShowToast("생성기를 클릭해 재료를 준비하세요"); GameAudio.Instance?.Play("shift-open");
        }

        public void AbortShift() { StopAllCoroutines(); gold = shiftStartGold; experience = shiftStartExperience; level = shiftStartLevel; HasStarted = false; reservedSlots = 0; Array.Clear(inventory, 0, inventory.Length); RefreshAll(); }
        public void ApplyPersistentProgress(int g, int xp, int lv) { if (HasStarted) return; gold = Mathf.Max(0, g); experience = Mathf.Max(0, xp); level = Mathf.Max(1, lv); RefreshAll(); }
        public int GetUpgradeLevel(StationId station) => upgrades.TryGetValue(station, out var value) ? value : 0;
        public int GetUpgradeCost(StationId station) => 100 + GetUpgradeLevel(station) * 80;
        public void UpgradeGrinder() => TryUpgradeStation(StationId.Grinder);
        public bool TryUpgradeStation(StationId station)
        {
            var current = GetUpgradeLevel(station);
            var cost = GetUpgradeCost(station);
            if (current >= 5) { ShowToast("이미 최고 단계입니다"); return false; }
            if (gold < cost) { ShowToast("골드가 부족합니다"); return false; }
            gold -= cost; upgrades[station] = current + 1; RefreshAll(); return true;
        }

        private void FinishShift(bool success)
        {
            StopAllCoroutines(); HasStarted = false; busyStations.Clear(); reservedSlots = 0; var earned = gold - shiftStartGold;
            if (!success) { gold = shiftStartGold; experience = shiftStartExperience; level = shiftStartLevel; }
            ShiftFinished?.Invoke(success, success ? earned : 0, success ? currentStage.ExperiencePerOrder * ordersServed : 0);
        }

        private void NextOrder() => currentOrder = UnityEngine.Random.value < .5f ? MenuKind.HotAmericano : MenuKind.CafeLatte;
        private int EmptySlot() { for (var i = 0; i < inventory.Length; i++) if (!inventory[i].HasValue) return i; return -1; }
        private int EmptySlotCount() { var count = 0; for (var i = 0; i < inventory.Length; i++) if (!inventory[i].HasValue) count++; return count; }
        private void AddItem(WorkItemState item) { var slot = EmptySlot(); if (slot < 0) { ShowToast("인벤토리가 가득 찼습니다"); return; } inventory[slot] = item; RefreshInventory(); }
        private void RefreshInventory() { foreach (var view in slotViews) view.Refresh(); ProgressChanged?.Invoke(); }
        private void RefreshAll() { if (goldLabel != null) goldLabel.text = $"{gold} G"; if (levelLabel != null) levelLabel.text = $"STAGE {currentStage.Number}  ·  Lv.{level}  ·  XP {experience}/{level * 100}"; if (orderNameLabel != null) orderNameLabel.text = $"{MenuName(currentOrder)}  ·  {ordersServed + 1}/{TargetOrders}"; RefreshInventory(); }

        private void ShowToast(string message) { toastVersion++; StartCoroutine(Toast(message, toastVersion)); }
        private IEnumerator Toast(string message, int version) { if (toastLabel == null) yield break; toastLabel.text = message; toastLabel.transform.parent.gameObject.SetActive(true); yield return new WaitForSeconds(2f); if (version == toastVersion) HideToast(); }
        private void HideToast() { if (toastLabel != null) toastLabel.transform.parent.gameObject.SetActive(false); }

        private static bool Generator(StationId id, out WorkItemKind output, out float production, out float cooldown)
        {
            switch (id)
            {
                case StationId.Grinder: output = WorkItemKind.GroundCoffee; production = 4f; cooldown = 6f; return true;
                case StationId.HotCupShelf: output = WorkItemKind.EmptyHotCup; production = .8f; cooldown = 3f; return true;
                case StationId.MilkFridge: output = WorkItemKind.Milk; production = 1f; cooldown = 4f; return true;
                default: output = default; production = cooldown = 0f; return false;
            }
        }

        public static string MenuName(MenuKind menu) => menu == MenuKind.CafeLatte ? "카페라떼" : "따뜻한 아메리카노";
        public static string DisplayName(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.GroundCoffee: return "분쇄 원두"; case WorkItemKind.EspressoShot: return "에스프레소";
                case WorkItemKind.EmptyHotCup: return "따뜻한 컵"; case WorkItemKind.HotCupWithEspresso: return "에스프레소 컵";
                case WorkItemKind.HotAmericano: return "아메리카노"; case WorkItemKind.Milk: return "우유";
                case WorkItemKind.SteamedMilk: return "스팀 우유"; case WorkItemKind.CafeLatte: return "카페라떼";
                default: return kind.ToString();
            }
        }
        public static Rect ItemUv(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.GroundCoffee: return Uv(2, 0); case WorkItemKind.EspressoShot: return Uv(0, 1);
                case WorkItemKind.EmptyHotCup: return Uv(1, 1); case WorkItemKind.HotCupWithEspresso: return Uv(2, 1);
                case WorkItemKind.HotAmericano: return Uv(3, 1); case WorkItemKind.Milk: return Uv(0, 2);
                case WorkItemKind.SteamedMilk: return Uv(1, 2); case WorkItemKind.CafeLatte: return Uv(2, 2);
                default: return Uv(3, 2);
            }
        }
        private static Rect Uv(int column, int row) => new Rect(column / 4f, 1f - (row + 1f) / 3f, .25f, 1f / 3f);
    }
}
