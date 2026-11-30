using Rimbara.Player;
using UnityEngine;

namespace Rimbara.Interaction
{
    [RequireComponent(typeof(VolunteerActor))]
    public sealed class InteractionDetector : MonoBehaviour
    {
        [SerializeField] private VolunteerInput input;
        [SerializeField] private LayerMask interactionLayers;
        [SerializeField] private LayerMask obstructionLayers;
        [SerializeField] private Camera viewCamera;
        [SerializeField, Range(-1f, 1f)] private float facingThreshold = 0.35f;

        private readonly Collider[] hits = new Collider[40];
        private VolunteerActor actor;

        public InteractableBehaviour Focused { get; private set; }

        public string Prompt
        {
            get
            {
                if (Focused == null) return string.Empty;
                string prompt = Focused.GetPrompt(actor);
                return string.IsNullOrWhiteSpace(prompt) ? "[E]  Berinteraksi" : prompt;
            }
        }

        public void Configure(VolunteerInput controls, LayerMask interactions, LayerMask obstructions)
        {
            input = controls;
            interactionLayers = interactions;
            obstructionLayers = obstructions;
        }

        public void ConfigureViewCamera(Camera camera)
        {
            viewCamera = camera;
        }

        private void Awake()
        {
            actor = GetComponent<VolunteerActor>();
            if (viewCamera != null) return;

            VolunteerRig rig = GetComponent<VolunteerRig>();
            if (rig != null) viewCamera = rig.ViewCamera;
        }

        private void Update()
        {
            if (!actor.State.SessionRunning)
            {
                SetFocus(null);
                return;
            }

            Scan();

            if (Focused != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                Focused.SetFocusHighlight(pulse);
            }

            if (input.InteractPressed) InteractFocused();
        }

        public void Scan()
        {
            float range = actor.State.Profile.InteractionRange;
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            Vector3 forward = GetForwardDirection();
            Vector3 bodyForward = GetBodyForward(forward);

            int count = Physics.OverlapSphereNonAlloc(origin, range, hits, interactionLayers, QueryTriggerInteraction.Collide);
            float bestDistance = float.MaxValue;
            InteractableBehaviour best = null;

            for (int i = 0; i < count; i++)
            {
                InteractableBehaviour candidate = hits[i].GetComponentInParent<InteractableBehaviour>();
                if (candidate == null || !candidate.Available) continue;

                Vector3 difference = candidate.transform.position - transform.position;
                difference.y = 0f;
                float distance = difference.sqrMagnitude;
                if (distance > range * range || distance >= bestDistance) continue;

                Vector3 toCandidate = candidate.FocusPosition - origin;
                if (!IsFacingCandidate(toCandidate, forward, bodyForward)) continue;
                if (!HasClearPath(origin, candidate.FocusPosition)) continue;

                best = candidate;
                bestDistance = distance;
            }

            SetFocus(best);
        }

        public InteractionResult InteractFocused()
        {
            InteractionResult result = Focused == null
                ? new InteractionResult(false, "Dekati dan hadapi objek bertanda untuk berinteraksi.")
                : Focused.Interact(actor);

            actor.Report(result);
            if (Focused != null && !Focused.Available) SetFocus(null);
            return result;
        }

        private Vector3 GetForwardDirection()
        {
            Vector3 forward = Flatten(viewCamera != null ? viewCamera.transform.forward : transform.forward);
            if (forward == Vector3.zero) forward = Flatten(transform.forward);
            if (forward == Vector3.zero) forward = Vector3.forward;
            return forward;
        }

        private Vector3 GetBodyForward(Vector3 forward)
        {
            Vector3 bodyForward = Flatten(transform.forward);
            return bodyForward == Vector3.zero ? forward : bodyForward;
        }

        private static Vector3 Flatten(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude < 0.0001f ? Vector3.zero : direction.normalized;
        }

        private bool IsFacingCandidate(Vector3 toCandidate, Vector3 forward, Vector3 bodyForward)
        {
            toCandidate.y = 0f;
            if (toCandidate.sqrMagnitude <= 0.0001f) return true;

            Vector3 direction = toCandidate.normalized;
            return Vector3.Dot(forward, direction) >= facingThreshold
                || Vector3.Dot(bodyForward, direction) >= facingThreshold;
        }

        private bool HasClearPath(Vector3 origin, Vector3 target)
        {
            return !Physics.Linecast(origin, target, obstructionLayers, QueryTriggerInteraction.Ignore);
        }

        private void SetFocus(InteractableBehaviour value)
        {
            if (Focused == value) return;

            if (Focused != null) Focused.SetFocused(false);
            Focused = value;
            if (Focused != null) Focused.SetFocused(true);
        }

        private void OnDisable()
        {
            SetFocus(null);
        }
    }
}
