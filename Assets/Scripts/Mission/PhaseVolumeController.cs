using UnityEngine;
using UnityEngine.Rendering;

namespace Rimbara.Mission
{
    // Crossfades the phase volumes when a chapter reports a stage change.
    public sealed class PhaseVolumeController : MonoBehaviour
    {
        [SerializeField] private DisasterChapter disaster;
        [SerializeField] private RecoveryChapter recovery;
        [SerializeField] private RestoredChapter restored;
        [SerializeField] private Volume disasterVolume;
        [SerializeField] private Volume recoveryVolume;
        [SerializeField] private Volume restoredVolume;
        [SerializeField, Min(0f)] private float blendSeconds = 1.5f;

        private float disasterTarget;
        private float recoveryTarget;
        private float restoredTarget;
        private float disasterCurrent;
        private float recoveryCurrent;
        private float restoredCurrent;

        private void OnEnable()
        {
            if (disaster != null) disaster.Changed += RefreshTargets;
            if (recovery != null) recovery.Changed += RefreshTargets;
            if (restored != null) restored.Changed += RefreshTargets;
            RefreshTargets();
            SnapToTargets();
        }

        private void OnDisable()
        {
            if (disaster != null) disaster.Changed -= RefreshTargets;
            if (recovery != null) recovery.Changed -= RefreshTargets;
            if (restored != null) restored.Changed -= RefreshTargets;
        }

        private void RefreshTargets()
        {
            DisasterStage disasterStage = disaster != null && disaster.Progress != null
                ? disaster.Progress.Stage : DisasterStage.Briefing;
            RecoveryStage recoveryStage = recovery != null && recovery.Progress != null
                ? recovery.Progress.Stage : RecoveryStage.Dormant;
            RestoredStage restoredStage = restored != null && restored.Progress != null
                ? restored.Progress.Stage : RestoredStage.Dormant;

            PhaseVolumeController.WeightsFor(disasterStage, recoveryStage, restoredStage,
                out disasterTarget, out recoveryTarget, out restoredTarget);
        }

        public static void WeightsFor(DisasterStage disaster, RecoveryStage recovery, RestoredStage restored,
            out float disasterWeight, out float recoveryWeight, out float restoredWeight)
        {
            if (restored != RestoredStage.Dormant)
            {
                disasterWeight = 0f;
                recoveryWeight = 0f;
                restoredWeight = 1f;
            }
            else if (recovery != RecoveryStage.Dormant)
            {
                disasterWeight = 0f;
                recoveryWeight = 1f;
                restoredWeight = 0f;
            }
            else
            {
                disasterWeight = 1f;
                recoveryWeight = 0f;
                restoredWeight = 0f;
            }
        }

        private void Update()
        {
            if (Mathf.Approximately(disasterCurrent, disasterTarget)
                && Mathf.Approximately(recoveryCurrent, recoveryTarget)
                && Mathf.Approximately(restoredCurrent, restoredTarget))
                return;

            float step = blendSeconds <= 0f ? 1f : Time.unscaledDeltaTime / blendSeconds;
            disasterCurrent = Mathf.MoveTowards(disasterCurrent, disasterTarget, step);
            recoveryCurrent = Mathf.MoveTowards(recoveryCurrent, recoveryTarget, step);
            restoredCurrent = Mathf.MoveTowards(restoredCurrent, restoredTarget, step);
            Apply();
        }

        private void SnapToTargets()
        {
            disasterCurrent = disasterTarget;
            recoveryCurrent = recoveryTarget;
            restoredCurrent = restoredTarget;
            Apply();
        }

        private void Apply()
        {
            if (disasterVolume != null) disasterVolume.weight = disasterCurrent;
            if (recoveryVolume != null) recoveryVolume.weight = recoveryCurrent;
            if (restoredVolume != null) restoredVolume.weight = restoredCurrent;
        }
    }
}
