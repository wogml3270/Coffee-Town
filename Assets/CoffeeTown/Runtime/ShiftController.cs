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
        public int InventoryCapacity => Mathf.Min(inventory.Length, 4 + inventoryUpgradeLevel);
        public int InventoryUpgradeLevel => inventoryUpgradeLevel;
        public int AutomationLevel => automationLevel;
        public int Combo => combo;
        public bool IsFeverActive => feverRemaining > 0f;
        public float FeverRemaining => feverRemaining;
        public bool IsContaminated { get; private set; }
        public int SessionId => sessionId;
        public event Action ProgressChanged;
        public event Action<int> StageChanged;
        public event Action<int> ShiftStarted;
        public event Action<bool, int, int> ShiftFinished;
        public event Action<int> ComboChanged;
        public event Action<bool, float> FeverChanged;
        public event Action<int, bool> OrderRewarded;
        public event Action<StationId> StationActionStarted;
        public event Action<StationId> StationActionCompleted;
        public event Action<bool> ContaminationChanged;
        public event Action<StationId, int, int> MachineOverheatChanged;

        private readonly Dictionary<StationId, int> upgrades = new Dictionary<StationId, int>();
        private readonly Dictionary<string, UpgradeDefinition> upgradeDefinitions = new Dictionary<string, UpgradeDefinition>();
        private readonly Dictionary<StationId, float> readyTimes = new Dictionary<StationId, float>();
        private readonly Dictionary<StationId, int> machineUses = new Dictionary<StationId, int>();
        private readonly Dictionary<StationId, int> repairTapsRemaining = new Dictionary<StationId, int>();
        private readonly HashSet<StationId> busyStations = new HashSet<StationId>();
        private readonly List<InventorySlotView> slotViews = new List<InventorySlotView>();
        private readonly List<StationView> stationViews = new List<StationView>();
        private readonly WorkItemState?[] inventory = new WorkItemState?[6];
        private Text toastLabel, goldLabel, levelLabel, timerLabel, orderNameLabel;
        private Image patienceFill;
        private int gold = 150, experience, level = 1, ordersServed;
        private int shiftStartGold, shiftStartExperience, shiftStartLevel, toastVersion, reservedSlots;
        private int inventoryUpgradeLevel, automationLevel;
        private int combo, sessionId;
        private float nextAutomationAt;
        private float feverRemaining;
        private StageDefinition currentStage = StageProgression.Get(1);
        private float remainingSeconds = 300f;
        private MenuKind currentOrder = MenuKind.HotAmericano;

        private void Awake()
        {
            foreach (StationId station in Enum.GetValues(typeof(StationId)))
            {
                var value = PlayerPrefs.GetInt($"coffee-town.upgrade.{station}", 0);
                if (value > 0) upgrades[station] = Mathf.Clamp(value, 0, 5);
            }
            inventoryUpgradeLevel = Mathf.Clamp(PlayerPrefs.GetInt("coffee-town.upgrade.inventory", 0), 0, 2);
            automationLevel = Mathf.Clamp(PlayerPrefs.GetInt("coffee-town.upgrade.automation", 0), 0, 3);
        }

        public void Configure(Text toast, Text goldText, Text levelText, Text timer, Text orderName, Image patience)
        {
            toastLabel = toast; goldLabel = goldText; levelLabel = levelText; timerLabel = timer;
            orderNameLabel = orderName; patienceFill = patience; HideToast(); RefreshAll();
        }

        public void RegisterInventorySlot(InventorySlotView view) { slotViews.Add(view); view.Refresh(); }
        public void RegisterStation(StationView view) { stationViews.Add(view); view.SetUnlocked(StageProgression.IsStationUnlocked(view.Station, currentStage.Number)); }
        public bool IsInventorySlotUnlocked(int index) => index >= 0 && index < InventoryCapacity;
        public bool HasInventoryItem(int index) => index >= 0 && index < inventory.Length && inventory[index].HasValue;
        public WorkItemState? GetInventoryItem(int index) => index >= 0 && index < inventory.Length ? inventory[index] : null;
        public int FindInventoryItem(WorkItemKind kind) { for (var i = 0; i < inventory.Length; i++) if (inventory[i]?.Kind == kind) return i; return -1; }
        public void SetOrderForQa(MenuKind menu) { currentOrder = menu; RefreshAll(); }

        public bool TryInteractStation(StationView station)
        {
            if (station == null || !HasStarted) return false;
            if (TryRepairMachine(station.Station)) return true;
            return TryActivateGenerator(station);
        }

        public void SetContaminationActive(bool active)
        {
            if (IsContaminated == active) return;
            IsContaminated = active;
            ContaminationChanged?.Invoke(active);
            ShowToast(active
                ? "바닥 오염 발생 · 청소 전까지 모든 작업 시간이 35% 증가합니다"
                : "바닥 청소 완료 · 작업 속도가 정상으로 돌아왔습니다");
        }

        private void Update()
        {
            if (!HasStarted) return;
            remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
            if (remainingSeconds <= 0f) { FinishShift(true); return; }
            if (feverRemaining > 0f)
            {
                feverRemaining = Mathf.Max(0f, feverRemaining - Time.deltaTime);
                FeverChanged?.Invoke(feverRemaining > 0f, feverRemaining);
            }
            if (timerLabel != null) timerLabel.text = $"{Mathf.CeilToInt(remainingSeconds):00}s";
            if (patienceFill != null)
            {
                patienceFill.fillAmount = remainingSeconds / currentStage.DurationSeconds;
                patienceFill.color = patienceFill.fillAmount < .2f ? new Color32(235, 82, 82, 255) : new Color32(231, 111, 86, 255);
            }
            if (automationLevel > 0 && level >= 5 && Time.time >= nextAutomationAt)
            {
                nextAutomationAt = Time.time + Mathf.Max(2.5f, 8f - automationLevel * 1.5f);
                if (FindInventoryItem(WorkItemKind.GroundCoffee) < 0 && FindInventoryItem(WorkItemKind.EspressoShot) < 0)
                {
                    var grinder = stationViews.Find(view => view.Station == StationId.Grinder);
                    if (grinder != null) TryActivateGenerator(grinder);
                }
            }
        }

        public bool TryActivateGenerator(StationView station)
        {
            if (!HasStarted || !StageProgression.IsStationUnlocked(station.Station, currentStage.Number) || busyStations.Contains(station.Station)) return false;
            if (repairTapsRemaining.ContainsKey(station.Station))
            {
                ShowToast("기계가 과열됐습니다 · 기계를 연속 탭해 수리하세요");
                return false;
            }
            if (!Generator(station.Station, out var output, out var production, out var cooldown)) return false;
            if (readyTimes.TryGetValue(station.Station, out var readyAt) && Time.time < readyAt)
            { ShowToast($"재사용까지 {readyAt - Time.time:0.0}초 남았습니다"); return false; }
            if (EmptySlotCount() <= reservedSlots) { ShowToast("인벤토리가 가득 찼습니다"); return false; }
            var upgrade = GetUpgradeLevel(station.Station);
            reservedSlots++;
            var productionDuration = ApplyContamination(production * Mathf.Max(.4f, 1f - upgrade * .1f));
            StartCoroutine(Generate(station, output, productionDuration, cooldown * Mathf.Max(.35f, 1f - upgrade * .12f)));
            return true;
        }

        public bool TryProcessInventory(int slot, StationView station)
        {
            if (!HasStarted || !StageProgression.IsStationUnlocked(station.Station, currentStage.Number) || busyStations.Contains(station.Station) || !HasInventoryItem(slot)) return false;
            if (repairTapsRemaining.ContainsKey(station.Station))
            {
                ShowToast("기계가 과열됐습니다 · 기계를 연속 탭해 수리하세요");
                return false;
            }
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
            StationActionStarted?.Invoke(station.Station);
            for (var elapsed = 0f; elapsed < production; elapsed += Time.deltaTime)
            { station.SetProgress(Mathf.Clamp01(elapsed / production), false, "생성 중"); yield return null; }
            station.SetProgress(0f); busyStations.Remove(station.Station); reservedSlots--; AddItem(new WorkItemState(output, 1f, 0));
            StationActionCompleted?.Invoke(station.Station);
            ShowToast($"{DisplayName(output)} 생성 완료"); GameAudio.Instance?.Play("station-complete");
            var appliedCooldown = IsFeverActive ? 0f : cooldown;
            readyTimes[station.Station] = Time.time + appliedCooldown;
            if (appliedCooldown > 0f) StartCoroutine(Cooldown(station, appliedCooldown));
            else station.SetCooldown(1f, 0f);
        }

        private IEnumerator Cooldown(StationView station, float duration)
        {
            for (var elapsed = 0f; elapsed < duration && !IsFeverActive; elapsed += Time.deltaTime)
            { station.SetCooldown(Mathf.Clamp01(elapsed / duration), duration - elapsed); yield return null; }
            station.SetCooldown(1f, 0f);
        }

        private IEnumerator Process(StationView station, StationResult result)
        {
            busyStations.Add(station.Station); GameAudio.Instance?.Play("station-start");
            StationActionStarted?.Invoke(station.Station);
            var duration = ApplyContamination(result.DurationSeconds);
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            { station.SetProgress(Mathf.Clamp01(elapsed / duration), false, "작업 중"); yield return null; }
            station.SetProgress(0f); busyStations.Remove(station.Station); AddItem(result.NextState);
            RegisterMachineUse(station.Station);
            StationActionCompleted?.Invoke(station.Station);
            ShowToast(result.Message); GameAudio.Instance?.Play("station-complete");
        }

        private bool Serve(int slot)
        {
            var kind = inventory[slot].Value.Kind;
            if (!MatchesOrder(kind, currentOrder))
            {
                combo = FeverRules.NextCombo(combo, false);
                ComboChanged?.Invoke(combo);
                ShowToast("현재 주문과 다른 음료입니다 · 콤보 중단");
                return false;
            }
            StationActionStarted?.Invoke(StationId.ServeCounter);
            combo = FeverRules.NextCombo(combo, true);
            if (FeverRules.ShouldActivate(combo, IsFeverActive))
            {
                combo = 0;
                ActivateFever();
            }
            ComboChanged?.Invoke(combo);
            var tripled = IsFeverActive;
            var reward = FeverRules.Reward(currentStage.GoldPerOrder, tripled);
            inventory[slot] = null; ordersServed++; gold += reward; experience += currentStage.ExperiencePerOrder; RefreshInventory();
            while (experience >= level * 100) level++;
            GameAudio.Instance?.Play("order-complete", tripled ? 1.18f : 1f);
            OrderRewarded?.Invoke(reward, tripled);
            ShowToast(tripled ? $"FEVER 보너스 · {reward}G x3" : $"주문 완료 · {reward}G · {combo} COMBO");
            NextOrder(); RefreshAll();
            StationActionCompleted?.Invoke(StationId.ServeCounter);
            return true;
        }

        public void BeginShift(int stageNumber = 1)
        {
            currentStage = StageProgression.Get(stageNumber);
            StageChanged?.Invoke(currentStage.Number);
            StopAllCoroutines(); shiftStartGold = gold; shiftStartExperience = experience; shiftStartLevel = level;
            sessionId++;
            Array.Clear(inventory, 0, inventory.Length); readyTimes.Clear(); busyStations.Clear(); reservedSlots = 0; ordersServed = 0;
            ResetGimmicks();
            combo = 0; feverRemaining = 0f; ComboChanged?.Invoke(combo); FeverChanged?.Invoke(false, 0f);
            remainingSeconds = currentStage.DurationSeconds; HasStarted = true; NextOrder(); RefreshAll();
            ShiftStarted?.Invoke(currentStage.Number);
            nextAutomationAt = Time.time + 2f;
            foreach (var station in stationViews)
            {
                station.SetUnlocked(StageProgression.IsStationUnlocked(station.Station, currentStage.Number));
                station.ShowIntroLabel(3f);
            }
            ShowToast("생성기를 클릭해 재료를 준비하세요"); GameAudio.Instance?.Play("shift-open");
        }

        public void AbortShift() { StopAllCoroutines(); gold = shiftStartGold; experience = shiftStartExperience; level = shiftStartLevel; HasStarted = false; reservedSlots = 0; combo = 0; feverRemaining = 0f; ResetGimmicks(); FeverChanged?.Invoke(false, 0f); ComboChanged?.Invoke(0); Array.Clear(inventory, 0, inventory.Length); RefreshAll(); }
        public void ApplyPersistentProgress(int g, int xp, int lv) { if (HasStarted) return; gold = Mathf.Max(0, g); experience = Mathf.Max(0, xp); level = Mathf.Max(1, lv); RefreshAll(); }
        public int GetUpgradeLevel(StationId station) => upgrades.TryGetValue(station, out var value) ? value : 0;
        public int GetUpgradeCost(StationId station) => CostFor(UpgradeId(station), GetUpgradeLevel(station), 100 + GetUpgradeLevel(station) * 80);
        public int GetInventoryUpgradeCost() => CostFor("inventory_storage", inventoryUpgradeLevel, 450 + inventoryUpgradeLevel * 400);
        public int GetAutomationUpgradeCost() => CostFor("grinder_automation", automationLevel, 1400 + automationLevel * 1100);
        public int GetUpgradeMaximum(StationId station) => MaximumFor(UpgradeId(station), 5);
        public int GetUpgradeUnlockLevel(StationId station) => UnlockFor(UpgradeId(station), station == StationId.SteamWand ? 2 : 1);
        public UpgradeDefinition GetUpgradeDefinition(string id) => upgradeDefinitions.TryGetValue(id, out var value) ? value : null;
        public void ApplyUpgradeDefinition(UpgradeDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.id)) return;
            upgradeDefinitions[definition.id] = definition;
            ProgressChanged?.Invoke();
        }
        public void UpgradeGrinder() => TryUpgradeStation(StationId.Grinder);
        public bool TryUpgradeStation(StationId station)
        {
            var current = GetUpgradeLevel(station);
            var cost = GetUpgradeCost(station);
            if (current >= GetUpgradeMaximum(station)) { ShowToast("이미 최고 단계입니다"); return false; }
            if (gold < cost) { ShowToast("골드가 부족합니다"); return false; }
            gold -= cost; upgrades[station] = current + 1;
            PlayerPrefs.SetInt($"coffee-town.upgrade.{station}", current + 1); PlayerPrefs.Save(); RefreshAll(); return true;
        }

        public bool TryUpgradeInventory()
        {
            if (inventoryUpgradeLevel >= 2) { ShowToast("인벤토리가 이미 최대입니다"); return false; }
            var cost = GetInventoryUpgradeCost();
            if (gold < cost) { ShowToast("골드가 부족합니다"); return false; }
            gold -= cost; inventoryUpgradeLevel++; PlayerPrefs.SetInt("coffee-town.upgrade.inventory", inventoryUpgradeLevel); PlayerPrefs.Save(); RefreshAll(); return true;
        }

        public bool TryUpgradeAutomation()
        {
            if (level < 5) { ShowToast("CAFE Lv.5에서 자동화가 해금됩니다"); return false; }
            if (automationLevel >= 3) { ShowToast("자동화가 이미 최대입니다"); return false; }
            var cost = GetAutomationUpgradeCost();
            if (gold < cost) { ShowToast("골드가 부족합니다"); return false; }
            gold -= cost; automationLevel++; PlayerPrefs.SetInt("coffee-town.upgrade.automation", automationLevel); PlayerPrefs.Save(); RefreshAll(); return true;
        }

        public void ApplyPersistentUpgrade(string upgradeId, int value)
        {
            var safe = Mathf.Max(0, value);
            switch (upgradeId)
            {
                case "grinder_speed": upgrades[StationId.Grinder] = Mathf.Clamp(safe, 0, 5); PlayerPrefs.SetInt("coffee-town.upgrade.Grinder", safe); break;
                case "espresso_speed": upgrades[StationId.EspressoMachine] = Mathf.Clamp(safe, 0, 5); PlayerPrefs.SetInt("coffee-town.upgrade.EspressoMachine", safe); break;
                case "steam_speed": upgrades[StationId.SteamWand] = Mathf.Clamp(safe, 0, 5); PlayerPrefs.SetInt("coffee-town.upgrade.SteamWand", safe); break;
                case "inventory_storage": inventoryUpgradeLevel = Mathf.Clamp(safe, 0, 2); PlayerPrefs.SetInt("coffee-town.upgrade.inventory", inventoryUpgradeLevel); break;
                case "grinder_automation": automationLevel = Mathf.Clamp(safe, 0, 3); PlayerPrefs.SetInt("coffee-town.upgrade.automation", automationLevel); break;
                default: return;
            }
            PlayerPrefs.Save();
            RefreshAll();
        }

        private void FinishShift(bool success)
        {
            StopAllCoroutines(); HasStarted = false; busyStations.Clear(); reservedSlots = 0;
            ResetGimmicks();
            feverRemaining = 0f; FeverChanged?.Invoke(false, 0f);
            var earned = Mathf.Max(0, gold - shiftStartGold);
            ShiftFinished?.Invoke(success, earned, Mathf.Max(0, experience - shiftStartExperience));
        }

        private void ActivateFever()
        {
            feverRemaining = FeverRules.DurationSeconds;
            readyTimes.Clear();
            foreach (var station in stationViews) station.SetCooldown(1f, 0f);
            FeverChanged?.Invoke(true, feverRemaining);
            GameAudio.Instance?.Play("order-complete", 1.3f);
            ShowToast("FEVER MODE · 15초 동안 쿨타임 0초 · 골드 3배");
        }

        private void NextOrder()
        {
            var menus = currentStage.Menus;
            currentOrder = menus.Length == 0 ? MenuKind.HotAmericano : menus[UnityEngine.Random.Range(0, menus.Length)];
        }

        private float ApplyContamination(float duration) => GimmickRules.ApplyContamination(duration, IsContaminated);

        private void RegisterMachineUse(StationId station)
        {
            if (station != StationId.EspressoMachine) return;
            var currentUses = machineUses.TryGetValue(station, out var current) ? current : 0;
            var uses = GimmickRules.RegisterEspressoUse(currentUses, out var overheated);
            if (!overheated)
            {
                machineUses[station] = uses;
                return;
            }

            machineUses[station] = 0;
            repairTapsRemaining[station] = GimmickRules.RepairTapCount;
            MachineOverheatChanged?.Invoke(station, GimmickRules.RepairTapCount, GimmickRules.RepairTapCount);
            ShowToast("에스프레소 머신 과열 · 기계를 5번 탭해 수리하세요");
        }

        private bool TryRepairMachine(StationId station)
        {
            if (!repairTapsRemaining.TryGetValue(station, out var remaining)) return false;
            remaining = GimmickRules.ApplyRepairTap(remaining);
            if (remaining <= 0)
            {
                repairTapsRemaining.Remove(station);
                MachineOverheatChanged?.Invoke(station, 0, GimmickRules.RepairTapCount);
                ShowToast("기계 수리 완료 · 다시 사용할 수 있습니다");
                GameAudio.Instance?.Play("station-complete", 1.15f);
                return true;
            }

            repairTapsRemaining[station] = remaining;
            MachineOverheatChanged?.Invoke(station, remaining, GimmickRules.RepairTapCount);
            ShowToast($"과열 수리 중 · {GimmickRules.RepairTapCount - remaining}/{GimmickRules.RepairTapCount}");
            return true;
        }

        private void ResetGimmicks()
        {
            if (IsContaminated)
            {
                IsContaminated = false;
                ContaminationChanged?.Invoke(false);
            }
            if (repairTapsRemaining.Count > 0)
            {
                foreach (var station in new List<StationId>(repairTapsRemaining.Keys))
                    MachineOverheatChanged?.Invoke(station, 0, GimmickRules.RepairTapCount);
            }
            repairTapsRemaining.Clear();
            machineUses.Clear();
        }
        private int EmptySlot() { for (var i = 0; i < InventoryCapacity; i++) if (!inventory[i].HasValue) return i; return -1; }
        private int EmptySlotCount() { var count = 0; for (var i = 0; i < InventoryCapacity; i++) if (!inventory[i].HasValue) count++; return count; }
        private void AddItem(WorkItemState item) { var slot = EmptySlot(); if (slot < 0) { ShowToast("인벤토리가 가득 찼습니다"); return; } inventory[slot] = item; RefreshInventory(); }
        private void RefreshInventory() { foreach (var view in slotViews) view.Refresh(); ProgressChanged?.Invoke(); }
        private void RefreshAll() { if (goldLabel != null) goldLabel.text = $"{gold} G"; if (levelLabel != null) levelLabel.text = $"STAGE {currentStage.Number}  ·  Lv.{level}  ·  XP {experience}/{level * 100}"; if (orderNameLabel != null) orderNameLabel.text = $"{MenuName(currentOrder)}  ·  완료 {ordersServed}"; RefreshInventory(); }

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
                case StationId.IceMaker: output = WorkItemKind.Ice; production = 1.5f; cooldown = 5f; return true;
                case StationId.ColdCupShelf: output = WorkItemKind.EmptyColdCup; production = .8f; cooldown = 3f; return true;
                case StationId.ColdWaterDispenser: output = WorkItemKind.ColdWater; production = 1f; cooldown = 2.5f; return true;
                case StationId.LemonSyrupDispenser: output = WorkItemKind.LemonSyrup; production = 1f; cooldown = 4f; return true;
                case StationId.GrapefruitSyrupDispenser: output = WorkItemKind.GrapefruitSyrup; production = 1f; cooldown = 4f; return true;
                case StationId.SparklingWaterDispenser: output = WorkItemKind.SparklingWater; production = 1.2f; cooldown = 3f; return true;
                default: output = default; production = cooldown = 0f; return false;
            }
        }

        public static string MenuName(MenuKind menu)
        {
            switch (menu)
            {
                case MenuKind.CafeLatte: return "카페라떼";
                case MenuKind.IcedAmericano: return "아이스 아메리카노";
                case MenuKind.IcedCafeLatte: return "아이스 카페라떼";
                case MenuKind.Lemonade: return "레몬에이드";
                case MenuKind.GrapefruitAde: return "자몽에이드";
                default: return "따뜻한 아메리카노";
            }
        }
        public static string DisplayName(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.GroundCoffee: return "분쇄 원두"; case WorkItemKind.EspressoShot: return "에스프레소";
                case WorkItemKind.EmptyHotCup: return "따뜻한 컵"; case WorkItemKind.HotCupWithEspresso: return "에스프레소 컵";
                case WorkItemKind.HotAmericano: return "아메리카노"; case WorkItemKind.Milk: return "우유팩";
                case WorkItemKind.SteamedMilk: return "스팀 우유"; case WorkItemKind.CafeLatte: return "카페라떼";
                case WorkItemKind.Ice: return "얼음"; case WorkItemKind.EmptyColdCup: return "아이스 컵";
                case WorkItemKind.ColdWater: return "차가운 물"; case WorkItemKind.SparklingWater: return "탄산수";
                case WorkItemKind.ColdCupWithIce: return "얼음 컵"; case WorkItemKind.IcedEspressoBase: return "아이스 에스프레소";
                case WorkItemKind.IcedAmericano: return "아이스 아메리카노"; case WorkItemKind.IcedCafeLatte: return "아이스 카페라떼";
                case WorkItemKind.LemonSyrup: return "레몬청"; case WorkItemKind.LemonadeBase: return "레몬 베이스"; case WorkItemKind.Lemonade: return "레몬에이드";
                case WorkItemKind.GrapefruitSyrup: return "자몽청"; case WorkItemKind.GrapefruitAdeBase: return "자몽 베이스"; case WorkItemKind.GrapefruitAde: return "자몽에이드";
                default: return kind.ToString();
            }
        }
        public static Rect ItemUv(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.GroundCoffee: return Uv(2, 0); case WorkItemKind.EspressoShot: return Uv(0, 1);
                case WorkItemKind.EmptyHotCup: return Uv(1, 1); case WorkItemKind.HotCupWithEspresso: return Uv(2, 1);
                case WorkItemKind.HotAmericano: return Uv(3, 1); case WorkItemKind.Milk: return Uv(1, 2);
                case WorkItemKind.SteamedMilk: return Uv(0, 2); case WorkItemKind.CafeLatte: return Uv(2, 2);
                case WorkItemKind.Ice: return Uv(2, 2); case WorkItemKind.EmptyColdCup: return Uv(2, 2);
                case WorkItemKind.LemonSyrup: return Uv(0, 0); case WorkItemKind.GrapefruitSyrup: return Uv(1, 0);
                case WorkItemKind.ColdWater: case WorkItemKind.SparklingWater: return Uv(3, 2);
                case WorkItemKind.ColdCupWithIce: case WorkItemKind.IcedEspressoBase: return Uv(2, 1);
                case WorkItemKind.IcedAmericano: case WorkItemKind.IcedCafeLatte: case WorkItemKind.Lemonade: case WorkItemKind.GrapefruitAde: return Uv(3, 1);
                default: return Uv(3, 2);
            }
        }
        private static bool MatchesOrder(WorkItemKind item, MenuKind menu) =>
            (item == WorkItemKind.HotAmericano && menu == MenuKind.HotAmericano) ||
            (item == WorkItemKind.CafeLatte && menu == MenuKind.CafeLatte) ||
            (item == WorkItemKind.IcedAmericano && menu == MenuKind.IcedAmericano) ||
            (item == WorkItemKind.IcedCafeLatte && menu == MenuKind.IcedCafeLatte) ||
            (item == WorkItemKind.Lemonade && menu == MenuKind.Lemonade) ||
            (item == WorkItemKind.GrapefruitAde && menu == MenuKind.GrapefruitAde);
        private static Rect Uv(int column, int row) => new Rect(column / 4f, 1f - (row + 1f) / 3f, .25f, 1f / 3f);

        private int CostFor(string id, int current, int fallback)
        {
            if (!upgradeDefinitions.TryGetValue(id, out var definition)) return fallback;
            return Mathf.RoundToInt(definition.base_cost * Mathf.Pow(Mathf.Max(1f, definition.cost_multiplier), current));
        }

        private int MaximumFor(string id, int fallback) => upgradeDefinitions.TryGetValue(id, out var definition) ? Mathf.Max(1, definition.max_level) : fallback;
        private int UnlockFor(string id, int fallback) => upgradeDefinitions.TryGetValue(id, out var definition) ? Mathf.Max(1, definition.unlock_level) : fallback;

        private static string UpgradeId(StationId station)
        {
            switch (station)
            {
                case StationId.Grinder: return "grinder_speed";
                case StationId.EspressoMachine: return "espresso_speed";
                case StationId.SteamWand: return "steam_speed";
                default: return station.ToString().ToLowerInvariant() + "_speed";
            }
        }
    }
}
