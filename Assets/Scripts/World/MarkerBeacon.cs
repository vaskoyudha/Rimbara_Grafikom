using System;
using Rimbara.Interaction;
using UnityEngine;

namespace Rimbara.World
{
    /// <summary>
    /// Animates a world-space pickup or task marker. The icon badge bobs and
    /// gently breathes, the ground rings pulse and the light beam hides when the
    /// player stands on the marker so it never blocks the prop. All motion is
    /// transform-only, so markers keep sharing their materials.
    /// </summary>
    [DefaultExecutionOrder(-100)]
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

        // Grounding dijalankan di Start supaya terrain sudah aktif dan tinggi
        // permukaannya bisa disampel dengan benar.
        private void Start()
        {
            GroundAnchor();
            AvoidObstructions();
        }

        // Marker dan prop interaksi bisa berada di bawah terrain kalau tinggi
        // terrain berubah setelah scene dibuat. Naikkan keduanya ke permukaan.
        private void GroundAnchor()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            InteractableBehaviour interactable = GetComponentInParent<InteractableBehaviour>();
            if (interactable != null) RaiseToGround(interactable.transform, terrain);
            RaiseToGround(transform, terrain);
        }

        private static void RaiseToGround(Transform target, Terrain terrain)
        {
            Vector3 position = target.position;
            float ground = terrain.SampleHeight(position) + terrain.transform.position.y + 0.02f;
            if (position.y < ground)
                target.position = new Vector3(position.x, ground, position.z);
        }

        // Jangan biarkan balok penanda menembus pohon atau bangunan dekorasi.
        // Cari titik kosong terdekat tanpa memindahkan objek interaksinya.
        private void AvoidObstructions()
        {
            if (!Blocked(transform.position)) return;

            Vector3 origin = transform.position;
            for (float radius = 0.6f; radius <= 4.2f; radius += 0.4f)
            {
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI * 2f / 16f;
                    Vector3 candidate = origin + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    candidate.y = GroundHeight(candidate);
                    if (Blocked(candidate)) continue;
                    transform.position = candidate;
                    return;
                }
            }
        }

        private static float GroundHeight(Vector3 point)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return point.y;
            return terrain.SampleHeight(point) + terrain.transform.position.y + 0.02f;
        }

        private bool Blocked(Vector3 point)
        {
            Vector3 bottom = point + Vector3.up * 0.05f;
            Vector3 top = point + Vector3.up * 2.35f;
            foreach (Collider collider in Physics.OverlapCapsule(bottom, top, 0.35f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (collider is TerrainCollider) continue;
                if (!IsVegetation(collider)) continue;
                if (collider.transform == transform || collider.transform.IsChildOf(transform)) continue;
                if (transform.parent != null &&
                    (collider.transform == transform.parent || collider.transform.IsChildOf(transform.parent))) continue;
                if (collider.GetComponentInParent<MarkerBeacon>() != null) continue;
                return true;
            }
            return false;
        }

        private static bool IsVegetation(Collider collider)
        {
            for (Transform current = collider.transform; current != null; current = current.parent)
            {
                string name = current.name;
                if (name.IndexOf("tree", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("fallen", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("scorched", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("burned", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("forest", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("branch", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("snag", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (name.IndexOf("log", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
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
