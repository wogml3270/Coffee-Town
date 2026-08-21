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
        private int startColumn;
        private int frameCount;
        private float framesPerSecond;
        private float elapsed;

        public void Configure(RawImage target, int atlasColumns, int atlasRows, int animationRow, float fps)
        {
            image = target;
            columns = atlasColumns;
            rows = atlasRows;
            row = animationRow;
            framesPerSecond = fps;
            startColumn = 0;
            frameCount = columns;
            ApplyFrame(0);
        }

        public void SetClip(int animationRow, int firstColumn, int frames)
        {
            var nextRow = Mathf.Clamp(animationRow, 0, rows - 1);
            var nextStart = Mathf.Clamp(firstColumn, 0, columns - 1);
            var nextCount = Mathf.Clamp(frames, 1, columns - nextStart);
            if (row == nextRow && startColumn == nextStart && frameCount == nextCount) return;
            row = nextRow;
            startColumn = nextStart;
            frameCount = nextCount;
            elapsed = 0f;
            ApplyFrame(0);
        }

        public void SetRow(int animationRow) => SetClip(animationRow, 0, columns);

        private void Update()
        {
            if (image == null || columns <= 0) return;
            elapsed += Time.deltaTime;
            ApplyFrame(Mathf.FloorToInt(elapsed * framesPerSecond) % frameCount);
        }

        private void ApplyFrame(int column)
        {
            if (image == null) return;
            image.uvRect = new Rect(
                (startColumn + column) / (float)columns,
                1f - (row + 1f) / rows,
                1f / columns,
                1f / rows);
        }
    }
}
