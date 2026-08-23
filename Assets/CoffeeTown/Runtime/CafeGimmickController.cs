using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class CafeGimmickController : MonoBehaviour
    {
        private static readonly Color CoffeeBrown = new Color32(99, 55, 35, 235);
        private RectTransform worldRoot;
        private ShiftController shift;
        private Font font;
        private RectTransform spill;
        private Coroutine spawnRoutine;

        public void Configure(RectTransform cafeWorld, ShiftController owner, Font interfaceFont)
        {
            worldRoot = cafeWorld;
            shift = owner;
            font = interfaceFont;
            shift.ShiftStarted += HandleShiftStarted;
            shift.ShiftFinished += HandleShiftFinished;
            shift.ContaminationChanged += HandleContaminationChanged;
        }

        private void HandleShiftStarted(int unusedStage)
        {
            ClearSpill();
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private IEnumerator SpawnLoop()
        {
            while (shift != null && shift.HasStarted)
            {
                yield return new WaitForSeconds(Random.Range(14f, 22f));
                if (shift == null || !shift.HasStarted) yield break;
                if (!shift.IsContaminated) SpawnSpill();
            }
        }

        private void SpawnSpill()
        {
            var target = new GameObject("Floor Contamination", typeof(RectTransform), typeof(Image), typeof(Button));
            spill = target.GetComponent<RectTransform>();
            spill.SetParent(worldRoot, false);
            spill.anchorMin = spill.anchorMax = spill.pivot = new Vector2(.5f, .5f);
            spill.anchoredPosition = new Vector2(Random.Range(-520f, 500f), Random.Range(-285f, -70f));
            spill.sizeDelta = new Vector2(176f, 92f);
            target.GetComponent<Image>().color = CoffeeBrown;
            target.GetComponent<Button>().onClick.AddListener(CleanSpill);

            var label = new GameObject("Clean Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(spill, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.font = font;
            label.fontSize = 18;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color32(255, 235, 202, 255);
            label.text = "쏟은 커피\n탭해서 청소";
            label.raycastTarget = false;

            shift.SetContaminationActive(true);
            target.AddComponent<UiMotion>().Configure(true, 0f);
        }

        private void CleanSpill()
        {
            shift.SetContaminationActive(false);
            GameAudio.Instance?.Play("station-complete", 1.2f);
        }

        private void HandleContaminationChanged(bool active)
        {
            if (!active) ClearSpill();
        }

        private void HandleShiftFinished(bool unusedSuccess, int unusedGold, int unusedExperience)
        {
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
            spawnRoutine = null;
            ClearSpill();
        }

        private void ClearSpill()
        {
            if (spill == null) return;
            Destroy(spill.gameObject);
            spill = null;
        }

        private void OnDestroy()
        {
            if (shift == null) return;
            shift.ShiftStarted -= HandleShiftStarted;
            shift.ShiftFinished -= HandleShiftFinished;
            shift.ContaminationChanged -= HandleContaminationChanged;
        }
    }
}
