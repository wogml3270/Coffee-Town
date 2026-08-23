using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    /// <summary>
    /// Discrete 3-6 frame presentation shared by equipment and item sprites.
    /// It never re-slices source textures, so irregular atlases cannot crop art.
    /// </summary>
    public sealed class PixelFrameAnimator : MonoBehaviour
    {
        [SerializeField, Range(3, 6)] private int frameCount = 3;
        [SerializeField] private float framesPerSecond = 8f;

        private RectTransform rect;
        private Graphic graphic;
        private Vector2 origin;
        private Color baseColor;
        private bool working;
        private int lastFrame = -1;

        public void Configure(int frames = 3, float fps = 8f)
        {
            frameCount = Mathf.Clamp(frames, 3, 6);
            framesPerSecond = Mathf.Max(1f, fps);
            rect = transform as RectTransform;
            graphic = GetComponent<Graphic>();
            if (rect != null) origin = rect.anchoredPosition;
            if (graphic != null) baseColor = graphic.color;
        }

        public void SetWorking(bool value) => working = value;

        private void OnEnable()
        {
            if (rect == null) Configure(frameCount, framesPerSecond);
        }

        private void Update()
        {
            if (rect == null || graphic == null) return;
            var frame = Mathf.FloorToInt(Time.unscaledTime * framesPerSecond) % frameCount;
            if (frame == lastFrame) return;
            lastFrame = frame;

            var phase = frame / (float)frameCount;
            var lift = working ? (frame % 2 == 0 ? 2f : 0f) : (frame == 1 ? 1f : 0f);
            var pulse = working ? 1f + (frame % 2) * .025f : 1f + (frame == 1 ? .012f : 0f);
            rect.anchoredPosition = origin + Vector2.up * lift;
            rect.localScale = Vector3.one * pulse;
            graphic.color = Color.Lerp(baseColor, Color.white, working ? .08f + phase * .08f : phase * .025f);
        }

        private void OnDisable()
        {
            if (rect != null) { rect.anchoredPosition = origin; rect.localScale = Vector3.one; }
            if (graphic != null) graphic.color = baseColor;
            lastFrame = -1;
        }
    }
}
