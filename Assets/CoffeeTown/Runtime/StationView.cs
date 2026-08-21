using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class StationView : MonoBehaviour
    {
        public StationId Station { get; private set; }
        public RectTransform RectTransform => (RectTransform)transform;

        private Text progressLabel;

        public void Configure(StationId station, Text label)
        {
            Station = station;
            progressLabel = label;
        }

        public void SetProgress(float normalized)
        {
            if (progressLabel != null)
            {
                progressLabel.text = normalized <= 0f ? string.Empty : $"{Mathf.RoundToInt(normalized * 100f)}%";
            }
        }
    }
}
