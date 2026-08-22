using System.Collections;
using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class QaPlaythroughDriver : MonoBehaviour
    {
        public void Begin(ShiftController shift) => StartCoroutine(PlayBothMenus(shift));

        private IEnumerator PlayBothMenus(ShiftController shift)
        {
            yield return new WaitForSeconds(.5f);
            yield return MakeEspressoBase(shift);
            shift.SetOrderForQa(MenuKind.HotAmericano);
            yield return Process(shift, WorkItemKind.HotCupWithEspresso, StationId.HotWaterDispenser, WorkItemKind.HotAmericano);
            yield return Serve(shift, WorkItemKind.HotAmericano);

            yield return WaitForGeneratorReady(shift, StationId.Grinder, WorkItemKind.GroundCoffee);
            yield return MakeEspressoBaseFromGroundCoffee(shift);
            yield return WaitForGeneratorReady(shift, StationId.MilkFridge, WorkItemKind.Milk);
            yield return Process(shift, WorkItemKind.Milk, StationId.SteamWand, WorkItemKind.SteamedMilk);
            Combine(shift, WorkItemKind.HotCupWithEspresso, WorkItemKind.SteamedMilk, WorkItemKind.CafeLatte);
            shift.SetOrderForQa(MenuKind.CafeLatte);
            yield return Serve(shift, WorkItemKind.CafeLatte);

            Debug.Log($"[CoffeeTown.QA] BOTH MENUS COMPLETE. Served={shift.OrdersServed}, Gold={shift.Gold}");
            ScreenCapture.CaptureScreenshot("/private/tmp/coffee-town-playthrough.png");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        private IEnumerator MakeEspressoBase(ShiftController shift)
        {
            yield return WaitForGeneratorReady(shift, StationId.Grinder, WorkItemKind.GroundCoffee);
            yield return MakeEspressoBaseFromGroundCoffee(shift);
        }

        private IEnumerator MakeEspressoBaseFromGroundCoffee(ShiftController shift)
        {
            yield return Process(shift, WorkItemKind.GroundCoffee, StationId.EspressoMachine, WorkItemKind.EspressoShot);
            yield return WaitForGeneratorReady(shift, StationId.HotCupShelf, WorkItemKind.EmptyHotCup);
            Combine(shift, WorkItemKind.EspressoShot, WorkItemKind.EmptyHotCup, WorkItemKind.HotCupWithEspresso);
        }

        private static IEnumerator WaitForGeneratorReady(ShiftController shift, StationId stationId, WorkItemKind output)
        {
            var station = FindStation(stationId);
            var deadline = Time.time + 20f;
            while (shift.FindInventoryItem(output) < 0 && Time.time < deadline)
            {
                shift.TryActivateGenerator(station);
                yield return new WaitForSeconds(.1f);
            }
            Require(shift.FindInventoryItem(output) >= 0, $"Generator failed: {stationId}");
            Require(!shift.TryActivateGenerator(station), $"Cooldown did not block immediate reuse: {stationId}");
            Debug.Log($"[CoffeeTown.QA] Generated: {output}");
        }

        private static IEnumerator Process(ShiftController shift, WorkItemKind input, StationId stationId, WorkItemKind output)
        {
            var slot = shift.FindInventoryItem(input);
            Require(slot >= 0, $"Missing input: {input}");
            DragToStation(slot, FindStation(stationId));
            Require(shift.FindInventoryItem(input) < 0, $"Consumed item remained in inventory: {input}");
            var deadline = Time.time + 25f;
            while (shift.FindInventoryItem(output) < 0 && Time.time < deadline) yield return null;
            Require(shift.FindInventoryItem(output) >= 0, $"Processing timed out: {stationId}");
            Debug.Log($"[CoffeeTown.QA] Processed: {input} -> {output}");
        }

        private static void Combine(ShiftController shift, WorkItemKind first, WorkItemKind second, WorkItemKind output)
        {
            DragToSlot(shift.FindInventoryItem(first), shift.FindInventoryItem(second));
            Require(shift.FindInventoryItem(first) < 0 && shift.FindInventoryItem(second) < 0, $"Combined ingredients remained: {first} + {second}");
            Require(shift.FindInventoryItem(output) >= 0, $"Combine output missing: {output}");
            Debug.Log($"[CoffeeTown.QA] Combined: {output}");
        }

        private static IEnumerator Serve(ShiftController shift, WorkItemKind drink)
        {
            DragToStation(shift.FindInventoryItem(drink), FindStation(StationId.ServeCounter));
            Require(shift.FindInventoryItem(drink) < 0, $"Served drink remained in inventory: {drink}");
            yield return null;
            Debug.Log($"[CoffeeTown.QA] Served: {drink}");
        }

        private static StationView FindStation(StationId id)
        {
            foreach (var station in FindObjectsByType<StationView>(FindObjectsSortMode.None)) if (station.Station == id) return station;
            throw new System.InvalidOperationException($"Missing station: {id}");
        }

        private static InventorySlotView FindSlot(int index)
        {
            foreach (var slot in FindObjectsByType<InventorySlotView>(FindObjectsSortMode.None)) if (slot.Index == index) return slot;
            throw new System.InvalidOperationException($"Missing inventory slot: {index}");
        }

        private static void DragToStation(int sourceIndex, StationView station)
        {
            var source = FindSlot(sourceIndex);
            var pointer = new PointerEventData(EventSystem.current) { pointerDrag = source.gameObject };
            source.OnBeginDrag(pointer);
            station.OnDrop(pointer);
            source.OnEndDrag(pointer);
            Require(GameObject.Find("Dragged Item") == null, "Drag ghost remained after station drop");
        }

        private static void DragToSlot(int sourceIndex, int targetIndex)
        {
            var source = FindSlot(sourceIndex);
            var target = FindSlot(targetIndex);
            var pointer = new PointerEventData(EventSystem.current) { pointerDrag = source.gameObject };
            source.OnBeginDrag(pointer);
            target.OnDrop(pointer);
            source.OnEndDrag(pointer);
            Require(GameObject.Find("Dragged Item") == null, "Drag ghost remained after slot drop");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new System.InvalidOperationException($"[CoffeeTown.QA] {message}");
        }
    }
}
