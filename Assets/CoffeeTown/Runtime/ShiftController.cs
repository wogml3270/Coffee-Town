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
        private Vector2 itemHomePosition;
        private Image patienceFill;
        private int gold = 150;
        private int experience;
        private int level = 1;
        private int ordersServed;
        private int shiftStartGold;
        private int shiftStartExperience;
        private int shiftStartLevel;
        private float remainingSeconds = ShiftLimitSeconds;
        private StationView activeStation;
        private float timingProgress;
        private bool timingLocked;
        private float timingScore;
        private int combo;
        private AtlasAnimationPlayer baristaAnimation;

        public void Configure(
            Text workItemLabel,
            RawImage workItemImage,
            Text shiftStatusLabel,
            Text currentGoldLabel,
            Text currentLevelLabel,
            Text orderTimerLabel,
            Text grinderUpgradeLabel,
            Image orderPatienceFill)
        {
            itemLabel = workItemLabel;
            itemImage = workItemImage;
            itemHomePosition = workItemImage != null ? workItemImage.rectTransform.anchoredPosition : Vector2.zero;
            statusLabel = shiftStatusLabel;
            goldLabel = currentGoldLabel;
            levelLabel = currentLevelLabel;
            timerLabel = orderTimerLabel;
            upgradeLabel = grinderUpgradeLabel;
            patienceFill = orderPatienceFill;
            baristaAnimation = FindFirstObjectByType<AtlasAnimationPlayer>();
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
            if (patienceFill != null)
            {
                patienceFill.fillAmount = remainingSeconds / ShiftLimitSeconds;
                patienceFill.color = remainingSeconds <= 45f ? new Color32(239, 104, 89, 255) : new Color32(231, 111, 86, 255);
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
            TryUpgradeStation(StationId.Grinder);
        }

        public int GetUpgradeLevel(StationId station)
        {
            return upgrades.TryGetValue(station, out var value) ? value : 0;
        }

        public int GetUpgradeCost(StationId station)
        {
            var baseCost = station == StationId.Grinder ? 100 : station == StationId.EspressoMachine ? 180 : 140;
            return baseCost + GetUpgradeLevel(station) * Mathf.RoundToInt(baseCost * .8f);
        }

        public bool TryUpgradeStation(StationId station)
        {
            var current = GetUpgradeLevel(station);
            if (current >= 5)
            {
                RefreshAll("이미 최고 단계까지 업그레이드했습니다");
                return false;
            }

            var cost = GetUpgradeCost(station);
            if (gold < cost)
            {
                RefreshAll($"골드가 부족합니다 · 필요 {cost}G");
                return false;
            }

            gold -= cost;
            upgrades[station] = current + 1;
            RefreshAll($"{StationName(station)} Lv.{current + 1} · 작업 시간이 단축되었습니다");
            return true;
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
            RefreshAll("영업 시작 · 그라인더를 클릭하세요");
            baristaAnimation?.SetClip(0, 0, 1);
            GameAudio.Instance?.Play("shift-open");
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

        public void TryLockTiming(StationView station)
        {
            if (!IsProcessing || timingLocked || station != activeStation) return;
            if (timingProgress < .55f)
            {
                RefreshAll("아직 준비되지 않았습니다 · 초록색 타이밍 존을 노리세요");
                return;
            }

            timingLocked = true;
            timingScore = Mathf.Clamp01(1f - Mathf.Abs(timingProgress - .82f) * 2.4f);
        }

        private IEnumerator Process(StationView station, RectTransform itemTransform, StationResult result)
        {
            IsProcessing = true;
            baristaAnimation?.SetClip(1, 0, 2);
            GameAudio.Instance?.Play("station-start", 1f + UnityEngine.Random.Range(-.04f, .04f));
            activeStation = station;
            timingProgress = 0f;
            timingLocked = false;
            timingScore = .55f;
            itemTransform.position = station.RectTransform.position;
            RefreshAll("설비 작동 중 · 초록색 구간에서 설비를 클릭하세요");

            var elapsed = 0f;
            while (elapsed < result.DurationSeconds && !timingLocked)
            {
                elapsed += Time.deltaTime;
                timingProgress = Mathf.Clamp01(elapsed / result.DurationSeconds);
                station.SetProgress(timingProgress, timingProgress >= .72f && timingProgress <= .9f);
                yield return null;
            }

            station.SetProgress(0f);
            var perfect = timingScore >= .9f;
            combo = perfect ? combo + 1 : 0;
            state = new WorkItemState(
                result.NextState.Kind,
                Mathf.Clamp01(state.Quality * Mathf.Lerp(.78f, 1f, timingScore)),
                state.Mistakes + (timingScore < .7f ? 1 : 0));
            IsProcessing = false;
            activeStation = null;
            itemTransform.anchoredPosition = itemHomePosition;
            baristaAnimation?.SetClip(state.Kind == WorkItemKind.Served ? 1 : 0, state.Kind == WorkItemKind.Served ? 3 : 3, 1);
            GameAudio.Instance?.Play(perfect ? "perfect" : "station-complete", perfect ? 1.08f : 1f);
            RefreshAll(perfect ? $"PERFECT · 콤보 {combo} · {result.Message}" : $"품질 {Mathf.RoundToInt(state.Quality * 100f)}% · {result.Message}");

            if (state.Kind == WorkItemKind.Served)
            {
                var timeBonus = Mathf.CeilToInt(remainingSeconds) * 2;
                var qualityBonus = Mathf.RoundToInt(100f * state.Quality) + combo * 15;
                gold += 120 + timeBonus + qualityBonus;
                experience += 35;
                while (experience >= level * 100)
                {
                    experience -= level * 100;
                    level += 1;
                }

                RefreshAll($"주문 완료 · 품질 보너스 {qualityBonus}G · {120 + timeBonus + qualityBonus}G 획득");
                GameAudio.Instance?.Play("order-complete");
                yield return new WaitForSeconds(1.5f);
                ordersServed += 1;
                if (ordersServed >= TargetOrders)
                {
                    FinishShift(true);
                    yield break;
                }

                state = WorkItemState.NewOrder;
                baristaAnimation?.SetClip(0, 0, 1);
                itemTransform.anchoredPosition = itemHomePosition;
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

        private static string StationName(StationId station)
        {
            switch (station)
            {
                case StationId.Grinder: return "그라인더 모터";
                case StationId.EspressoMachine: return "에스프레소 보일러";
                case StationId.HotWaterDispenser: return "온수 디스펜서";
                default: return station.ToString();
            }
        }
    }
}
