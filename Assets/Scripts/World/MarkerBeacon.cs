using UnityEngine;

namespace Rimbara.World
{
    /// <summary>
    /// Animates a world-space pickup or task marker. The icon badge bobs and
    /// gently breathes, the ground rings pulse and the light beam hides when the
    /// player stands on the marker so it never blocks the prop. All motion is
    /// transform-only, so markers keep sharing their materials.
    /// </summary>
    public sealed class MarkerBeacon : MonoBehaviour
    {
        [SerializeField] private Transform badge;
        [SerializeField] private Transform icon;
        [SerializeField] private Transform halo;
        [SerializeField] private Transform ringInner;
        [SerializeField] private Transform ringOuter;
        [SerializeField] private Transform pillar;
        [SerializeField] private Transform disc;

        [SerializeField] private float bobAmplitude = 0.09f;
        [SerializeField] private float bobSpeed = 1.6f;
        [SerializeField] private float pulseSpeed = 1.9f;
        [SerializeField] private float pulseAmount = 0.09f;
        [SerializeField] private float haloPulseAmount = 0.10f;
        [SerializeField] private float iconBreath = 0.04f;
        [SerializeField] private float closeHideDistance = 4.0f;

        private Vector3 badgeBase;
        private Vector3 iconBaseScale;
        private Vector3 haloBaseScale;
        private Vector3 ringInnerBase;
        private Vector3 ringOuterBase;
        private Vector3 discBaseScale;
        private float phase;
        private bool beamVisible = true;
        private Camera view;

        private void Awake()
        {
            phase = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.61f, Mathf.PI * 2f);
            if (badge != null) badgeBase = badge.localPosition;
            if (icon != null) iconBaseScale = icon.localScale;
            if (halo != null) haloBaseScale = halo.localScale;
            if (ringInner != null) ringInnerBase = ringInner.localScale;
            if (ringOuter != null) ringOuterBase = ringOuter.localScale;
            if (disc != null) discBaseScale = disc.localScale;
        }

        private void Update()
        {
            float t = Time.time + phase;
            float bob = Mathf.Sin(t * bobSpeed) * bobAmplitude;

            if (badge != null) badge.localPosition = badgeBase + Vector3.up * bob;
            if (icon != null) icon.localScale = iconBaseScale * (1f + Mathf.Sin(t * pulseSpeed * 1.3f) * iconBreath);
            if (halo != null) halo.localScale = haloBaseScale * (1f + Mathf.Sin(t * pulseSpeed) * haloPulseAmount);
            if (ringInner != null) ringInner.localScale = ringInnerBase * (1f + Mathf.Sin(t * pulseSpeed) * pulseAmount);
            if (ringOuter != null) ringOuter.localScale = ringOuterBase * (1f + Mathf.Sin(t * pulseSpeed + 1.4f) * pulseAmount);
            if (disc != null) disc.localScale = discBaseScale * (1f + Mathf.Sin(t * pulseSpeed * 0.8f) * 0.025f);

            UpdateNearbyVisibility();
        }

        private void UpdateNearbyVisibility()
        {
            if (pillar == null && halo == null) return;
            if (view == null) view = Camera.main;
            if (view == null) return;

            bool far = (view.transform.position - transform.position).sqrMagnitude > closeHideDistance * closeHideDistance;
            if (far == beamVisible) return;
            beamVisible = far;
            if (pillar != null) pillar.gameObject.SetActive(far);
            if (halo != null) halo.gameObject.SetActive(far);
        }
    }
}
