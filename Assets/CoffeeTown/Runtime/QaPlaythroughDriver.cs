using System.Collections;
using CoffeeTown.Core;
using UnityEngine;

namespace CoffeeTown.Runtime
{
    public sealed class QaPlaythroughDriver : MonoBehaviour
    {
        private static readonly StationId[] Recipe =
        {
            StationId.Grinder,
            StationId.Portafilter,
            StationId.Tamper,
            StationId.EspressoMachine,
            StationId.HotCupShelf,
            StationId.HotWaterDispenser,
            StationId.ServeCounter
        };

        private static readonly float[] Durations = { 8f, 2.5f, 4f, 12f, 1.5f, 5f, 1f };

        public void Begin(ShiftController shift)
        {
            StartCoroutine(PlayOrder(shift));
        }

        private IEnumerator PlayOrder(ShiftController shift)
        {
            yield return new WaitForSeconds(.5f);
            ValidateCollisionMap();
            var item = GameObject.Find("Work Item")?.GetComponent<RectTransform>();
            var player = GameObject.Find("Barista")?.GetComponent<RectTransform>();
            if (item == null || player == null)
            {
                Debug.LogError("[CoffeeTown.QA] Player or carried item was not found.");
                yield break;
            }

            for (var index = 0; index < Recipe.Length; index++)
            {
                var station = FindStation(Recipe[index]);
                if (station == null)
                {
                    Debug.LogError($"[CoffeeTown.QA] Missing station: {Recipe[index]}");
                    yield break;
                }

                // Follow a spatial route around authored counters instead of teleporting through them.
                yield return MoveAlongRoute(player, Recipe[index]);
                if (!shift.TryUseStation(station, item))
                {
                    Debug.LogError($"[CoffeeTown.QA] Interaction rejected: {Recipe[index]}");
                    yield break;
                }
                yield return new WaitForSeconds(Durations[index] * .78f);
                shift.TryLockTiming(station);
                while (shift.IsProcessing) yield return null;
                Debug.Log($"[CoffeeTown.QA] Completed: {Recipe[index]}");
            }

            var settlementDeadline = Time.time + 2.5f;
            while (shift.OrdersServed < 1 && Time.time < settlementDeadline) yield return null;
            Debug.Log($"[CoffeeTown.QA] ORDER COMPLETE. Served={shift.OrdersServed}, Gold={shift.Gold}");
            ScreenCapture.CaptureScreenshot("/private/tmp/coffee-town-playthrough.png");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        private static void ValidateCollisionMap()
        {
            var blocked = new[]
            {
                new Vector2(-820f, 0f),  // left wall
                new Vector2(0f, 180f),   // rear counter
                new Vector2(0f, 0f),     // prep island
                new Vector2(500f, 0f),   // right service counter
                new Vector2(0f, -340f)   // lower storage
            };
            var open = new[]
            {
                new Vector2(-520f, -210f),
                new Vector2(-350f, 105f),
                new Vector2(300f, -180f),
                new Vector2(330f, -260f)
            };
            foreach (var point in blocked)
            {
                if (PlayerBaristaController.IsWalkable(point))
                    Debug.LogError($"[CoffeeTown.QA] Collision leak at {point}");
            }
            foreach (var point in open)
            {
                if (!PlayerBaristaController.IsWalkable(point))
                    Debug.LogError($"[CoffeeTown.QA] Walkable route blocked at {point}");
            }
            Debug.Log("[CoffeeTown.QA] Wall and counter collision samples validated.");
        }

        private static IEnumerator MoveAlongRoute(RectTransform player, StationId station)
        {
            foreach (var target in ApproachPath(station))
            {
                while (Vector2.Distance(player.anchoredPosition, target) > 8f)
                {
                    player.anchoredPosition = Vector2.MoveTowards(player.anchoredPosition, target, 360f * Time.deltaTime);
                    yield return null;
                }
            }
        }

        private static StationView FindStation(StationId id)
        {
            foreach (var station in FindObjectsByType<StationView>(FindObjectsSortMode.None))
            {
                if (station.Station == id) return station;
            }
            return null;
        }

        private static Vector2[] ApproachPath(StationId id)
        {
            switch (id)
            {
                case StationId.Grinder: return new[] { new Vector2(-570f, 105f), new Vector2(-350f, 105f) };
                case StationId.Portafilter: return new[] { new Vector2(-520f, 90f), new Vector2(-330f, -75f) };
                case StationId.Tamper: return new[] { new Vector2(-330f, -180f), new Vector2(300f, -180f), new Vector2(300f, -75f) };
                case StationId.EspressoMachine: return new[] { new Vector2(300f, 105f), new Vector2(-35f, 105f) };
                case StationId.HotCupShelf: return new[] { new Vector2(315f, 115f) };
                case StationId.HotWaterDispenser: return new[] { new Vector2(330f, 55f) };
                case StationId.ServeCounter: return new[] { new Vector2(330f, -260f) };
                default: return new[] { Vector2.zero };
            }
        }
    }
}
