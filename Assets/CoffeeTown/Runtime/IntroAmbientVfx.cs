using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class IntroAmbientVfx : MonoBehaviour
    {
        private RectTransform[] wisps;
        private Vector2[] origins;
        private Image glow;

        public void Configure(RectTransform parent)
        {
            wisps = new RectTransform[5];
            origins = new Vector2[wisps.Length];
            for (var index = 0; index < wisps.Length; index++)
            {
                var image = new GameObject($"Steam Wisp {index + 1}", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.rectTransform.SetParent(parent, false);
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(.5f, .5f);
                origins[index] = new Vector2(430f + index * 22f, 160f + (index % 2) * 20f);
                image.rectTransform.anchoredPosition = origins[index];
                image.rectTransform.sizeDelta = new Vector2(18f + index * 2f, 70f);
                image.color = new Color(1f, .94f, .82f, .12f);
                image.raycastTarget = false;
                wisps[index] = image.rectTransform;
            }

            glow = new GameObject("Window Light Sweep", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            glow.rectTransform.SetParent(parent, false);
            glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = glow.rectTransform.pivot = new Vector2(.5f, .5f);
            glow.rectTransform.sizeDelta = new Vector2(420f, 1080f);
            glow.color = new Color(1f, .78f, .42f, .055f);
            glow.raycastTarget = false;
        }

        private void Update()
        {
            if (wisps == null) return;
            var time = Time.unscaledTime;
            for (var index = 0; index < wisps.Length; index++)
            {
                if (wisps[index] == null) continue;
                var phase = time * (.45f + index * .04f) + index * .8f;
                var rise = Mathf.Repeat(phase, 1f) * 95f;
                wisps[index].anchoredPosition = origins[index] + new Vector2(Mathf.Sin(phase * 5f) * 12f, rise);
                var image = wisps[index].GetComponent<Image>();
                image.color = new Color(1f, .94f, .82f, Mathf.Sin(Mathf.Repeat(phase, 1f) * Mathf.PI) * .16f);
            }
            if (glow != null) glow.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(time * .13f) * 720f, 0f);
        }
    }
}
