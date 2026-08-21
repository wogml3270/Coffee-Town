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
            var item = GameObject.Find("Work Item")?.GetComponent<RectTransform>();
            if (item == null)
            {
                Debug.LogError("[CoffeeTown.QA] Work item was not found.");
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

        private static StationView FindStation(StationId id)
        {
            foreach (var station in FindObjectsByType<StationView>(FindObjectsSortMode.None))
            {
                if (station.Station == id) return station;
            }
            return null;
        }

    }
}
