using System.Collections;
using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class BaristaCharacterView : MonoBehaviour
    {
        private RawImage image;
        private AtlasAnimationPlayer animationPlayer;
        private ShiftController shift;
        private Material blackKeyMaterial;
        private Coroutine celebrationRoutine;
        private bool actionPlaying;

        public void Configure(RawImage target, ShiftController owner)
        {
            image = target;
            shift = owner;
            animationPlayer = image.GetComponent<AtlasAnimationPlayer>();
            if (animationPlayer == null) animationPlayer = image.gameObject.AddComponent<AtlasAnimationPlayer>();
            animationPlayer.Configure(image, 4, 2, 0, 5f);
            ApplyBlackKeyMaterial();
            SetSelectedCharacter(BaristaCharacterCatalog.Selected, false);

            shift.ProgressChanged += RefreshInventoryPose;
            shift.ShiftStarted += HandleShiftStarted;
            shift.StationActionStarted += HandleStationActionStarted;
            shift.StationActionCompleted += HandleStationActionCompleted;
            shift.OrderRewarded += HandleOrderRewarded;
            shift.ShiftFinished += HandleShiftFinished;
        }

        public void SetSelectedCharacter(BaristaCharacterId id, bool persist = true)
        {
            if (persist) BaristaCharacterCatalog.Select(id);
            if (image == null) return;
            image.texture = BaristaCharacterCatalog.LoadSheet(id);
            SetIdle();
        }

        private void HandleShiftStarted(int unusedStage)
        {
            actionPlaying = false;
            SetSelectedCharacter(BaristaCharacterCatalog.Selected, false);
        }

        private void HandleStationActionStarted(StationId station)
        {
            actionPlaying = true;
            switch (station)
            {
                case StationId.EspressoMachine:
                case StationId.HotWaterDispenser:
                    animationPlayer.SetClip(1, 0, 1);
                    break;
                case StationId.SteamWand:
                    animationPlayer.SetClip(1, 1, 1);
                    break;
                case StationId.ServeCounter:
                    animationPlayer.SetClip(1, 2, 1);
                    break;
                default:
                    animationPlayer.SetClip(0, 1, 2);
                    break;
            }
        }

        private void HandleStationActionCompleted(StationId unusedStation)
        {
            actionPlaying = false;
            RefreshInventoryPose();
        }

        private void HandleOrderRewarded(int unusedReward, bool unusedTripled)
        {
            if (celebrationRoutine != null) StopCoroutine(celebrationRoutine);
            celebrationRoutine = StartCoroutine(Celebrate());
        }

        private IEnumerator Celebrate()
        {
            actionPlaying = true;
            animationPlayer.SetClip(1, 3, 1);
            yield return new WaitForSeconds(.9f);
            actionPlaying = false;
            RefreshInventoryPose();
            celebrationRoutine = null;
        }

        private void RefreshInventoryPose()
        {
            if (actionPlaying || shift == null || !shift.HasStarted) return;
            for (var index = 0; index < shift.InventoryCapacity; index++)
            {
                if (!shift.HasInventoryItem(index)) continue;
                animationPlayer.SetClip(0, 3, 1);
                return;
            }
            SetIdle();
        }

        private void HandleShiftFinished(bool unusedSuccess, int unusedGold, int unusedExperience)
        {
            actionPlaying = false;
            SetIdle();
        }

        private void SetIdle() => animationPlayer?.SetClip(0, 0, 1);

        private void ApplyBlackKeyMaterial()
        {
            var shader = Shader.Find("CoffeeTown/UI/BlackKey");
            if (shader == null) return;
            blackKeyMaterial = new Material(shader) { name = "Barista Black Key (Runtime)" };
            image.material = blackKeyMaterial;
        }

        private void OnDestroy()
        {
            if (shift != null)
            {
                shift.ProgressChanged -= RefreshInventoryPose;
                shift.ShiftStarted -= HandleShiftStarted;
                shift.StationActionStarted -= HandleStationActionStarted;
                shift.StationActionCompleted -= HandleStationActionCompleted;
                shift.OrderRewarded -= HandleOrderRewarded;
                shift.ShiftFinished -= HandleShiftFinished;
            }
            if (blackKeyMaterial != null) Destroy(blackKeyMaterial);
        }
    }
}
