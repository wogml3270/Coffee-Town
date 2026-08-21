using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class AtlasAnimationPlayer : MonoBehaviour
    {
        private RawImage image;
        private int columns;
        private int rows;
        private int row;
        private float framesPerSecond;
        private float elapsed;

        public void Configure(RawImage target, int atlasColumns, int atlasRows, int animationRow, float fps)
        {
            image = target;
            columns = atlasColumns;
            rows = atlasRows;
            row = animationRow;
            framesPerSecond = fps;
            ApplyFrame(0);
        }

        public void SetRow(int animationRow)
        {
            var nextRow = Mathf.Clamp(animationRow, 0, rows - 1);
            if (row == nextRow) return;
            row = nextRow;
            elapsed = 0f;
            ApplyFrame(0);
        }

        private void Update()
        {
            if (image == null || columns <= 0) return;
            elapsed += Time.deltaTime;
            ApplyFrame(Mathf.FloorToInt(elapsed * framesPerSecond) % columns);
        }

        private void ApplyFrame(int column)
        {
            if (image == null) return;
            image.uvRect = new Rect(
                column / (float)columns,
                1f - (row + 1f) / rows,
                1f / columns,
                1f / rows);
        }
    }
}
