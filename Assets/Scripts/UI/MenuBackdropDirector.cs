using Rimbara.Mission;
using Unity.Cinemachine;
using UnityEngine;

namespace Rimbara.UI
{
    /// <summary>
    /// Tours the camera through the three authored restoration zones behind the front-end
    /// screens, so the first HUD opens on a living cinematic instead of a still view.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class MenuBackdropDirector : MonoBehaviour
    {
        private static readonly ScreenMode[] BackdropModes =
        {
            ScreenMode.Menu, ScreenMode.NameEntry, ScreenMode.ZoneSelect, ScreenMode.Settings,
            ScreenMode.Achievements, ScreenMode.Briefing, ScreenMode.Controls
        };

        [SerializeField] private GameFlow flow;
        [SerializeField] private Camera cameraView;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineCamera overviewCamera;
        [SerializeField] private Transform[] zonePoses;
        [SerializeField] private float holdSeconds = 0f;
        [SerializeField] private float travelSeconds = 12f;
        [SerializeField] private float driftAmplitude = 0.28f;
        [SerializeField] private float driftSpeed = 0.32f;
        [SerializeField] private float framingYaw = 0f;

        private bool active;
        private bool brainWasEnabled;
        private float clock;
        private Vector3[] cachedPositions;
        private Quaternion[] cachedRotations;

        public bool IsActive => active;
        public float Clock => clock;
        public int PoseCount => zonePoses == null ? 0 : zonePoses.Length;
        public float HoldSeconds => holdSeconds;
        public float TravelSeconds => travelSeconds;
        public float SegmentSeconds => Mathf.Max(0f, holdSeconds) + Mathf.Max(0.0001f, travelSeconds);
        public float LoopSeconds => SegmentSeconds * Mathf.Max(1, PoseCount);

        public static float CycleSeconds(int poseCount, float hold, float travel)
        {
            return Mathf.Max(1, poseCount) * (Mathf.Max(0f, hold) + Mathf.Max(0f, travel));
        }

        public static bool IsBackdropMode(ScreenMode mode)
        {
            for (int i = 0; i < BackdropModes.Length; i++)
                if (BackdropModes[i] == mode) return true;
            return false;
        }

        public static void SamplePose(Vector3[] positions, Quaternion[] rotations, float seconds,
            float hold, float travel, out Vector3 position, out Quaternion rotation)
        {
            int count = positions == null ? 0 : positions.Length;
            if (count == 0 || rotations == null || rotations.Length == 0)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                return;
            }
            if (count == 1)
            {
                position = positions[0];
                rotation = rotations[0];
                return;
            }

            hold = Mathf.Max(0f, hold);
            travel = Mathf.Max(0.0001f, travel);
            float segment = hold + travel;
            float cycle = count * segment;
            float local = Mathf.Repeat(Mathf.Max(0f, seconds), cycle);
            int index = Mathf.Clamp(Mathf.FloorToInt(local / segment), 0, count - 1);
            float within = local - index * segment;

            if (within <= hold)
            {
                position = positions[index];
                rotation = rotations[index];
                return;
            }

            float raw = Mathf.Clamp01((within - hold) / travel);
            float t = hold > 0f ? raw * raw * (3f - 2f * raw) : raw;
            int next = (index + 1) % count;
            Vector3 p0 = positions[(index - 1 + count) % count];
            Vector3 p1 = positions[index];
            Vector3 p2 = positions[next];
            Vector3 p3 = positions[(index + 2) % count];
            position = CatmullRom(p0, p1, p2, p3, t);
            rotation = Quaternion.Slerp(rotations[index], rotations[next], t);
        }

        public void Configure(GameFlow gameFlow, Camera view, CinemachineBrain cameraBrain,
            CinemachineCamera overview, Transform[] poses)
        {
            flow = gameFlow;
            cameraView = view;
            brain = cameraBrain;
            overviewCamera = overview;
            zonePoses = poses;
        }

        /// <summary>Positions the camera at a point in the tour. Used by editor preview and tests.</summary>
        public void Preview(float seconds)
        {
            clock = Mathf.Max(0f, seconds);
            if (active) Sample(clock);
        }

        private bool CanRun => flow != null && cameraView != null && zonePoses != null && zonePoses.Length >= 2;

        private void Awake()
        {
            if (flow != null) flow.ModeChanged += Apply;
        }

        private void Start()
        {
            if (flow != null) Apply(flow.Mode);
        }

        private void OnDestroy()
        {
            if (flow != null) flow.ModeChanged -= Apply;
            Deactivate();
        }

        private void Apply(ScreenMode mode)
        {
            if (!CanRun) return;
            if (IsBackdropMode(mode))
            {
                if (!active) Activate();
                else EnforceControl();
            }
            else if (active)
            {
                Deactivate();
            }
        }

        private void Activate()
        {
            active = true;
            clock = 0f;
            brainWasEnabled = brain != null && brain.enabled;
            EnforceControl();
            if (cameraView != null) cameraView.enabled = true;
            CachePoses();
            Sample(clock);
        }

        private void EnforceControl()
        {
            if (brain != null) brain.enabled = false;
            if (overviewCamera != null) overviewCamera.enabled = false;
        }

        private void Deactivate()
        {
            if (!active) return;
            active = false;
            if (brain != null) brain.enabled = brainWasEnabled;
        }

        private void CachePoses()
        {
            int count = zonePoses.Length;
            cachedPositions = new Vector3[count];
            cachedRotations = new Quaternion[count];
            for (int i = 0; i < count; i++)
            {
                cachedPositions[i] = zonePoses[i].position;
                cachedRotations[i] = zonePoses[i].rotation * Quaternion.Euler(0f, framingYaw, 0f);
            }
        }

        private void Update()
        {
            if (!active) return;
            clock += Time.unscaledDeltaTime;
            Sample(clock);
        }

        private void Sample(float seconds)
        {
            if (cachedPositions == null || cachedPositions.Length == 0 || cameraView == null) return;
            SamplePose(cachedPositions, cachedRotations, seconds, holdSeconds, travelSeconds,
                out Vector3 position, out Quaternion rotation);

            float hold = Mathf.Max(0f, holdSeconds);
            float travel = Mathf.Max(0.0001f, travelSeconds);
            int count = cachedPositions.Length;
            if (hold > 0f && count > 0)
            {
                float segment = hold + travel;
                float local = Mathf.Repeat(Mathf.Max(0f, seconds), count * segment);
                int index = Mathf.Clamp(Mathf.FloorToInt(local / segment), 0, count - 1);
                float within = local - index * segment;
                if (within <= hold)
                {
                    float window = Mathf.Sin(Mathf.PI * Mathf.Clamp01(within / hold));
                    float phase = seconds * driftSpeed * Mathf.PI * 2f;
                    Vector3 right = rotation * Vector3.right;
                    Vector3 up = rotation * Vector3.up;
                    position += right * (Mathf.Sin(phase) * driftAmplitude * window)
                              + up * (Mathf.Cos(phase * 0.7f) * driftAmplitude * 0.5f * window);
                }
            }

            cameraView.transform.SetPositionAndRotation(position, rotation);
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
