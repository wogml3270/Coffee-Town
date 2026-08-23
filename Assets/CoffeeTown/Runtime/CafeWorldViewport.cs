using UnityEngine;

namespace CoffeeTown.Runtime
{
    /// <summary>
    /// Keeps the authored 16:9 cafe world large enough to fill the play area while
    /// leaving HUD elements in an unscaled overlay canvas.
    /// </summary>
    public sealed class CafeWorldViewport : MonoBehaviour
    {
        private const float AuthoredContentWidth = .76f;
        private const float TargetScreenWidth = .93f;
        private const float MinimumScale = 1.12f;
        private const float MaximumScale = 1.28f;

        private RectTransform rootCanvas;
        private RectTransform world;
        private Vector2 lastCanvasSize;

        public void Configure(RectTransform canvas, RectTransform cafeWorld)
        {
            rootCanvas = canvas;
            world = cafeWorld;
            Fit();
        }

        private void LateUpdate()
        {
            if (rootCanvas == null || world == null) return;
            if ((rootCanvas.rect.size - lastCanvasSize).sqrMagnitude > .01f) Fit();
        }

        private void Fit()
        {
            if (rootCanvas == null || world == null) return;
            lastCanvasSize = rootCanvas.rect.size;
            var authoredWidth = Mathf.Max(1f, world.rect.width) * AuthoredContentWidth;
            var scale = Mathf.Clamp(lastCanvasSize.x * TargetScreenWidth / authoredWidth, MinimumScale, MaximumScale);
            world.localScale = new Vector3(scale, scale, 1f);
            world.anchoredPosition = new Vector2(0f, -18f * scale);
        }
    }
}
