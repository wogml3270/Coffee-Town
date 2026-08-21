using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class PlayerBaristaController : MonoBehaviour
    {
        private const float MoveSpeed = 410f;
        private const float InteractionDistance = 245f;

        private ShiftController shift;
        private RectTransform player;
        private RectTransform carriedItem;
        private RectTransform playArea;
        private AtlasAnimationPlayer animationPlayer;
        private StationView nearestStation;

        // Inset walkable floor outline. Coordinates follow the authored cafe-floor-v2 map
        // and use the barista's feet as the collision point, keeping the sprite away from walls.
        private static readonly Vector2[] WalkableFloor =
        {
            new Vector2(-790f, 190f),
            new Vector2(690f, 190f),
            new Vector2(735f, 105f),
            new Vector2(735f, -285f),
            new Vector2(620f, -365f),
            new Vector2(-690f, -365f),
            new Vector2(-790f, -255f)
        };

        public void Configure(ShiftController controller, RectTransform character, RectTransform item, RectTransform area)
        {
            shift = controller;
            player = character;
            carriedItem = item;
            playArea = area;
            animationPlayer = character.GetComponent<AtlasAnimationPlayer>();
        }

        private void Update()
        {
            if (shift == null || !shift.HasStarted || player == null) return;

            if (shift.IsProcessing)
            {
                UpdateNearestStation();
                if (Input.GetKeyDown(KeyCode.Space) && nearestStation != null)
                {
                    shift.TryLockTiming(nearestStation);
                }
                return;
            }

            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();
            var delta = input * (MoveSpeed * Time.deltaTime);
            player.anchoredPosition = ResolveMovement(player.anchoredPosition, delta);

            if (input.sqrMagnitude > .01f && !shift.IsProcessing)
            {
                animationPlayer?.SetClip(0, 1, 2);
                var scale = player.localScale;
                scale.x = Mathf.Abs(scale.x) * (input.x < -.01f ? -1f : 1f);
                player.localScale = scale;
            }
            else if (!shift.IsProcessing)
            {
                animationPlayer?.SetClip(0, 0, 1);
            }

            if (!shift.IsProcessing && carriedItem != null)
            {
                carriedItem.anchoredPosition = player.anchoredPosition + new Vector2(0f, 105f);
                player.SetAsLastSibling();
                carriedItem.SetAsLastSibling();
            }

            UpdateNearestStation();
            if (Input.GetKeyDown(KeyCode.Space) && nearestStation != null)
            {
                shift.TryUseStation(nearestStation, carriedItem);
            }
        }

        private static Vector2 ResolveMovement(Vector2 current, Vector2 delta)
        {
            var combined = current + delta;
            if (IsWalkable(combined)) return combined;

            // Axis fallback gives natural wall sliding instead of freezing diagonal movement.
            var horizontal = current + new Vector2(delta.x, 0f);
            if (IsWalkable(horizontal)) current = horizontal;
            var vertical = current + new Vector2(0f, delta.y);
            if (IsWalkable(vertical)) current = vertical;
            return current;
        }

        internal static bool IsWalkable(Vector2 position)
        {
            if (!IsInsidePolygon(position, WalkableFloor)) return false;

            // Solid architecture and furniture, expanded slightly for the character's feet.
            if (Inside(position, -485f, 600f, 155f, 220f)) return false;  // rear L-counter
            if (Inside(position, 375f, 625f, -245f, 180f)) return false;  // right service counter
            if (Inside(position, -300f, 205f, -130f, 65f)) return false;  // central prep island
            if (Inside(position, -805f, -570f, -285f, -65f)) return false; // left storage wall
            if (Inside(position, -535f, 275f, -390f, -305f)) return false; // lower ingredient shelf
            if (Inside(position, 405f, 660f, -365f, -255f)) return false;  // pickup counter front
            return true;
        }

        private static bool Inside(Vector2 point, float minX, float maxX, float minY, float maxY) =>
            point.x >= minX && point.x <= maxX && point.y >= minY && point.y <= maxY;

        private static bool IsInsidePolygon(Vector2 point, Vector2[] polygon)
        {
            var inside = false;
            for (int current = 0, previous = polygon.Length - 1; current < polygon.Length; previous = current++)
            {
                var a = polygon[current];
                var b = polygon[previous];
                var crosses = (a.y > point.y) != (b.y > point.y)
                    && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
                if (crosses) inside = !inside;
            }
            return inside;
        }

        private void UpdateNearestStation()
        {
            StationView next = null;
            var bestDistance = InteractionDistance;
            foreach (var station in FindObjectsByType<StationView>(FindObjectsSortMode.None))
            {
                var distance = Vector2.Distance(player.anchoredPosition, station.RectTransform.anchoredPosition);
                station.SetNearby(false);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    next = station;
                }
            }
            nearestStation = next;
            nearestStation?.SetNearby(true);
        }
    }
}
