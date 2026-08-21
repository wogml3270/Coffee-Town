using System.Collections;
using System.Collections.Generic;
using System;
using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class ShiftController : MonoBehaviour
    {
        private const float ShiftLimitSeconds = 300f;
        private const int TargetOrders = 3;

        public bool IsProcessing { get; private set; }
        public bool HasStarted { get; private set; }
        public int Gold => gold;
        public int Experience => experience;
        public int Level => level;
        public int OrdersServed => ordersServed;
        public event Action ProgressChanged;
        public event Action<bool, int, int> ShiftFinished;

        private readonly Dictionary<StationId, int> upgrades = new Dictionary<StationId, int>();
        private WorkItemState state = WorkItemState.NewOrder;
        private Text itemLabel;
        private Text statusLabel;
        private Text goldLabel;
        private Text levelLabel;
        private Text timerLabel;
        private Text upgradeLabel;
        private RawImage itemImage;
        private int gold = 150;
        private int experience;
        private int level = 1;
        private int ordersServed;
        private int shiftStartGold;
        private int shiftStartExperience;
        private int shiftStartLevel;
        private float remainingSeconds = ShiftLimitSeconds;

        public void Configure(
            Text workItemLabel,
            RawImage workItemImage,
            Text shiftStatusLabel,
            Text currentGoldLabel,
            Text currentLevelLabel,
            Text orderTimerLabel,
            Text grinderUpgradeLabel)
        {
            itemLabel = workItemLabel;
            itemImage = workItemImage;
            statusLabel = shiftStatusLabel;
            goldLabel = currentGoldLabel;
            levelLabel = currentLevelLabel;
            timerLabel = orderTimerLabel;
            upgradeLabel = grinderUpgradeLabel;
            RefreshAll("주문을 확인하고 원두부터 준비하세요");
        }

        private void Update()
        {
            if (!HasStarted)
            {
                return;
            }

            if (state.Kind != WorkItemKind.Served)
            {
                remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
                if (remainingSeconds <= 0f)
                {
                    FinishShift(false);
                    return;
                }
            }

            if (timerLabel != null)
            {
                timerLabel.text = $"{Mathf.CeilToInt(remainingSeconds):00}s";
                timerLabel.color = remainingSeconds <= 15f ? new Color32(239, 104, 89, 255) : Color.white;
            }
        }

        public bool TryUseStation(StationView station, RectTransform itemTransform)
        {
            if (!HasStarted || IsProcessing || state.Kind == WorkItemKind.Served)
            {
                return false;
            }

            var upgradeLevel = upgrades.TryGetValue(station.Station, out var value) ? value : 0;
            var result = ManufacturingRules.UseStation(state, station.Station, upgradeLevel);
            if (!result.IsAccepted)
            {
                RefreshAll(result.Message);
                return false;
            }

            StartCoroutine(Process(station, itemTransform, result));
            return true;
        }

        public void UpgradeGrinder()
        {
            var current = upgrades.TryGetValue(StationId.Grinder, out var value) ? value : 0;
            var cost = 100 + current * 80;
            if (gold < cost)
            {
                RefreshAll($"골드가 부족합니다 · 필요 {cost}G");
                return;
            }

            gold -= cost;
            upgrades[StationId.Grinder] = current + 1;
            RefreshAll($"그라인더 Lv.{current + 1} · 분쇄 시간이 단축되었습니다");
        }

        public void BeginShift()
        {
            StopAllCoroutines();
            shiftStartGold = gold;
            shiftStartExperience = experience;
            shiftStartLevel = level;
            state = WorkItemState.NewOrder;
            ordersServed = 0;
            remainingSeconds = ShiftLimitSeconds;
            IsProcessing = false;
            HasStarted = true;
            RefreshAll("영업 시작 · 첫 주문을 제조하세요");
        }

        public void ApplyPersistentProgress(int savedGold, int savedExperience, int savedLevel)
        {
            if (HasStarted) return;
            gold = Mathf.Max(0, savedGold);
            experience = Mathf.Max(0, savedExperience);
            level = Mathf.Max(1, savedLevel);
            RefreshAll("클라우드 진행도를 불러왔습니다");
        }

        public void AbortShift()
        {
            StopAllCoroutines();
            gold = shiftStartGold;
            experience = shiftStartExperience;
            level = shiftStartLevel;
            IsProcessing = false;
            HasStarted = false;
            state = WorkItemState.NewOrder;
            RefreshAll("영업이 취소되었습니다");
        }

        private IEnumerator Process(StationView station, RectTransform itemTransform, StationResult result)
        {
            IsProcessing = true;
            itemTransform.position = station.RectTransform.position;
            RefreshAll("설비 작동 중 · 완료될 때까지 기다리세요");

            var elapsed = 0f;
            while (elapsed < result.DurationSeconds)
            {
                elapsed += Time.deltaTime;
                station.SetProgress(Mathf.Clamp01(elapsed / result.DurationSeconds));
                yield return null;
            }

            station.SetProgress(0f);
            state = result.NextState;
            IsProcessing = false;
            RefreshAll(result.Message);

            if (state.Kind == WorkItemKind.Served)
            {
                var timeBonus = Mathf.CeilToInt(remainingSeconds) * 2;
                gold += 120 + timeBonus;
                experience += 35;
                while (experience >= level * 100)
                {
                    experience -= level * 100;
                    level += 1;
                }

                RefreshAll($"주문 완료 · {120 + timeBonus}G 획득");
                yield return new WaitForSeconds(1.5f);
                ordersServed += 1;
                if (ordersServed >= TargetOrders)
                {
                    FinishShift(true);
                    yield break;
                }

                state = WorkItemState.NewOrder;
                itemTransform.anchoredPosition = new Vector2(0f, -410f);
                RefreshAll($"다음 주문 · 따뜻한 아메리카노 ({ordersServed + 1}/{TargetOrders})");
            }
        }

        private void FinishShift(bool success)
        {
            StopAllCoroutines();
            HasStarted = false;
            IsProcessing = false;
            var earnedGold = gold - shiftStartGold;
            var earnedExperience = success ? 35 * ordersServed : 0;
            if (!success)
            {
                gold = shiftStartGold;
                experience = shiftStartExperience;
                level = shiftStartLevel;
            }

            RefreshAll(success ? "스테이지 완료" : "시간 초과 · 획득 보상이 소실되었습니다");
            ShiftFinished?.Invoke(success, success ? earnedGold : 0, earnedExperience);
        }

        private void RefreshAll(string status)
        {
            if (itemLabel != null)
            {
                itemLabel.text = DisplayName(state.Kind);
            }

            if (itemImage != null)
            {
                itemImage.uvRect = ItemUv(state.Kind);
            }

            if (statusLabel != null)
            {
                statusLabel.text = status;
            }

            if (goldLabel != null)
            {
                goldLabel.text = $"{gold} G";
            }

            if (levelLabel != null)
            {
                levelLabel.text = $"CAFE Lv.{level}  ·  XP {experience}/{level * 100}";
            }

            if (upgradeLabel != null)
            {
                var grinderLevel = upgrades.TryGetValue(StationId.Grinder, out var value) ? value : 0;
                upgradeLabel.text = $"GRINDER Lv.{grinderLevel}  ·  UPGRADE {100 + grinderLevel * 80}G";
            }

            ProgressChanged?.Invoke();
        }

        private static Rect ItemUv(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.WholeBeans: return AtlasUv(0, 0, 4, 3);
                case WorkItemKind.GroundCoffee: return AtlasUv(2, 0, 4, 3);
                case WorkItemKind.LoadedPortafilter: return AtlasUv(2, 0, 4, 3);
                case WorkItemKind.TampedPortafilter: return AtlasUv(3, 0, 4, 3);
                case WorkItemKind.EspressoShot: return AtlasUv(0, 1, 4, 3);
                case WorkItemKind.HotCupWithEspresso: return AtlasUv(2, 1, 4, 3);
                case WorkItemKind.HotAmericano:
                case WorkItemKind.Served: return AtlasUv(3, 1, 4, 3);
                default: return AtlasUv(0, 0, 4, 3);
            }
        }

        private static Rect AtlasUv(int column, int rowFromTop, int columns, int rows)
        {
            return new Rect(
                column / (float)columns,
                1f - (rowFromTop + 1f) / rows,
                1f / columns,
                1f / rows);
        }

        private static string DisplayName(WorkItemKind kind)
        {
            switch (kind)
            {
                case WorkItemKind.WholeBeans: return "원두";
                case WorkItemKind.GroundCoffee: return "분쇄 원두";
                case WorkItemKind.LoadedPortafilter: return "도징된 포터필터";
                case WorkItemKind.TampedPortafilter: return "탬핑된 포터필터";
                case WorkItemKind.EspressoShot: return "에스프레소 샷";
                case WorkItemKind.HotCupWithEspresso: return "에스프레소 컵";
                case WorkItemKind.HotAmericano: return "따뜻한 아메리카노";
                case WorkItemKind.Served: return "제공 완료";
                default: return kind.ToString();
            }
        }
    }
}
