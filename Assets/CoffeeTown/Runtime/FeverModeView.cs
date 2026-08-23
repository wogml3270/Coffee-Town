using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class FeverModeView : MonoBehaviour
    {
        private readonly List<Image> borders = new List<Image>();
        private readonly List<RectTransform> sparks = new List<RectTransform>();
        private RectTransform root;
        private RectTransform effectsRoot;
        private Text title;
        private Text combo;
        private Text goldPopup;
        private bool active;
        private float remaining;

        public void Configure(RectTransform canvas, Font font)
        {
            root = Rect("Fever Overlay", canvas, Vector2.zero, new Vector2(1920f, 1080f));
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            AddBorder(new Vector2(0f, 532f), new Vector2(1920f, 16f));
            AddBorder(new Vector2(0f, -532f), new Vector2(1920f, 16f));
            AddBorder(new Vector2(-952f, 0f), new Vector2(16f, 1080f));
            AddBorder(new Vector2(952f, 0f), new Vector2(16f, 1080f));
            title = Label("FEVER MODE", root, new Vector2(0f, 395f), new Vector2(520f, 70f), 48, font);
            combo = Label("COMBO 0/5", root, new Vector2(0f, 335f), new Vector2(360f, 42f), 24, font);
            goldPopup = Label(string.Empty, root, new Vector2(610f, 410f), new Vector2(300f, 70f), 38, font);
            goldPopup.gameObject.SetActive(false);
            effectsRoot = Rect("Fever Sparks", root, Vector2.zero, new Vector2(1920f, 1080f));
            for (var i = 0; i < 18; i++)
            {
                var spark = Rect($"Spark {i + 1}", effectsRoot, Vector2.zero, new Vector2(10f, 10f));
                var image = spark.gameObject.AddComponent<Image>();
                image.color = i % 2 == 0 ? new Color32(255, 205, 55, 230) : new Color32(255, 77, 214, 220);
                image.raycastTarget = false;
                sparks.Add(spark);
            }
            SetFever(false, 0f);
        }

        public void SetCombo(int value)
        {
            if (combo != null) combo.text = $"COMBO {Mathf.Clamp(value, 0, 5)}/5";
        }

        public void SetFever(bool value, float seconds)
        {
            active = value;
            remaining = seconds;
            if (root != null) root.gameObject.SetActive(true);
            foreach (var border in borders) border.gameObject.SetActive(value);
            foreach (var spark in sparks) spark.gameObject.SetActive(value);
            if (title != null) title.gameObject.SetActive(value);
        }

        public void ShowReward(int amount, bool tripled)
        {
            if (goldPopup == null) return;
            StopCoroutine(nameof(RewardRoutine));
            StartCoroutine(RewardRoutine(amount, tripled));
        }

        private void Update()
        {
            if (!active) return;
            remaining = Mathf.Max(0f, remaining - Time.unscaledDeltaTime);
            if (title != null) title.text = $"FEVER MODE  {remaining:0.0}s";
            var pulse = .55f + Mathf.PingPong(Time.unscaledTime * 2.2f, .45f);
            for (var i = 0; i < borders.Count; i++)
                borders[i].color = Color.Lerp(new Color32(255, 44, 211, 210), new Color32(255, 218, 52, 245), pulse);
            for (var i = 0; i < sparks.Count; i++)
            {
                var angle = Time.unscaledTime * (35f + i * 2f) + i * 21f;
                var radius = 260f + (i % 5) * 105f;
                sparks[i].anchoredPosition = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * radius;
                sparks[i].localScale = Vector3.one * (.7f + (i % 3) * .35f);
            }
        }

        private IEnumerator RewardRoutine(int amount, bool tripled)
        {
            goldPopup.text = tripled ? $"+{amount}G  x3" : $"+{amount}G";
            goldPopup.color = tripled ? new Color32(255, 230, 72, 255) : Color.white;
            goldPopup.gameObject.SetActive(true);
            var rect = goldPopup.rectTransform;
            var start = new Vector2(610f, 330f);
            var end = new Vector2(610f, 455f);
            for (var elapsed = 0f; elapsed < .8f; elapsed += Time.unscaledDeltaTime)
            {
                var t = Mathf.Clamp01(elapsed / .8f);
                rect.anchoredPosition = Vector2.Lerp(start, end, 1f - Mathf.Pow(1f - t, 3f));
                goldPopup.color = new Color(goldPopup.color.r, goldPopup.color.g, goldPopup.color.b, 1f - t * .7f);
                yield return null;
            }
            goldPopup.gameObject.SetActive(false);
        }

        private void AddBorder(Vector2 position, Vector2 size)
        {
            var rect = Rect("Neon Border", root, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            borders.Add(image);
        }

        private static RectTransform Rect(string name, RectTransform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }

        private static Text Label(string value, RectTransform parent, Vector2 position, Vector2 size, int fontSize, Font font)
        {
            var text = new GameObject(value, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(parent, false); text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(.5f, .5f);
            text.rectTransform.anchoredPosition = position; text.rectTransform.sizeDelta = size;
            text.font = font; text.fontSize = fontSize; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white; text.raycastTarget = false; return text;
        }
    }
}
