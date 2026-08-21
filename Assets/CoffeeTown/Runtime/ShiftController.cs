using System.Collections;
using System.Collections.Generic;
using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class ShiftController : MonoBehaviour
    {
        private const float OrderLimitSeconds = 75f;

        public bool IsProcessing { get; private set; }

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
        private float remainingSeconds = OrderLimitSeconds;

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
            if (state.Kind != WorkItemKind.Served)
            {
                remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
            }

            if (timerLabel != null)
            {
                timerLabel.text = $"{Mathf.CeilToInt(remainingSeconds):00}s";
                timerLabel.color = remainingSeconds <= 15f ? new Color32(239, 104, 89, 255) : Color.white;
            }
        }

        public bool TryUseStation(StationView station, RectTransform itemTransform)
        {
            if (IsProcessing || state.Kind == WorkItemKind.Served)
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
                state = WorkItemState.NewOrder;
                remainingSeconds = OrderLimitSeconds;
                itemTransform.anchoredPosition = new Vector2(0f, -410f);
                RefreshAll("다음 주문 · 따뜻한 아메리카노");
            }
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
