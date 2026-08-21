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
            var candidate = player.anchoredPosition + input * (MoveSpeed * Time.deltaTime);
            candidate = new Vector2(Mathf.Clamp(candidate.x, -760f, 760f), Mathf.Clamp(candidate.y, -365f, 205f));
            if (IsWalkable(candidate)) player.anchoredPosition = candidate;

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

        private static bool IsWalkable(Vector2 position)
        {
            // Counter collision zones match the authored 2.5D floor. The player can walk
            // around every workstation, but not through counters or storage fixtures.
            if (position.y > 170f && position.x > -470f && position.x < 590f) return false;
            if (position.x > 390f && position.y > -245f && position.y < 175f) return false;
            if (position.x > -280f && position.x < 190f && position.y > -125f && position.y < 55f) return false;
            if (position.x < -585f && position.y < -80f) return false;
            if (position.y < -315f && position.x > -520f && position.x < 260f) return false;
            return true;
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
