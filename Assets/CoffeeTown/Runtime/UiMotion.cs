using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class UiMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private RectTransform rect;
        private Vector3 restingScale;
        private Coroutine motion;
        private bool interactive;

        public void Configure(bool isInteractive, float entranceDelay = 0f)
        {
            rect = transform as RectTransform;
            restingScale = Vector3.one;
            interactive = isInteractive;
            if (entranceDelay >= 0f) StartCoroutine(Entrance(entranceDelay));
        }

        public void Pop(float strength = 1.08f)
        {
            if (!isActiveAndEnabled || rect == null) return;
            Run(ScaleTo(restingScale * strength, .09f, () => Run(ScaleTo(restingScale, .16f, null))));
        }

        public void OnPointerEnter(PointerEventData eventData) { if (interactive) Run(ScaleTo(restingScale * 1.035f, .1f, null)); }
        public void OnPointerExit(PointerEventData eventData) { if (interactive) Run(ScaleTo(restingScale, .12f, null)); }
        public void OnPointerDown(PointerEventData eventData) { if (interactive) Run(ScaleTo(restingScale * .96f, .06f, null)); }
        public void OnPointerUp(PointerEventData eventData) { if (interactive) Run(ScaleTo(restingScale * 1.035f, .08f, null)); }

        private IEnumerator Entrance(float delay)
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            rect.localScale = Vector3.one * .92f;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (var elapsed = 0f; elapsed < .24f; elapsed += Time.unscaledDeltaTime)
            {
                var t = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / .24f), 3f);
                group.alpha = t;
                rect.localScale = Vector3.LerpUnclamped(Vector3.one * .92f, Vector3.one, t);
                yield return null;
            }
            group.alpha = 1f;
            rect.localScale = restingScale;
        }

        private void Run(IEnumerator routine)
        {
            if (rect == null) return;
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(routine);
        }

        private IEnumerator ScaleTo(Vector3 target, float duration, System.Action completed)
        {
            var start = rect.localScale;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                rect.localScale = Vector3.Lerp(start, target, elapsed / duration);
                yield return null;
            }
            rect.localScale = target;
            motion = null;
            completed?.Invoke();
        }
    }
}
