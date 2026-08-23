using CoffeeTown.Core;
using UnityEngine;

namespace CoffeeTown.Runtime
{
    /// <summary>
    /// Scene-authored source of truth for a station position. Move these anchors
    /// outside Play Mode and save the scene; the runtime UI uses the saved values.
    /// </summary>
    public sealed class CafeStationAnchor : MonoBehaviour
    {
        [SerializeField] private StationId station;

        public StationId Station => station;
        public Vector2 LayoutPosition => transform.localPosition;

        public void Configure(StationId value)
        {
            station = value;
            gameObject.name = $"{value} Anchor";
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, .62f, .25f, .9f);
            Gizmos.DrawWireCube(transform.position, new Vector3(96f, 96f, 0f));
            UnityEditor.Handles.color = Color.white;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 58f, station.ToString());
        }
#endif
    }
}
