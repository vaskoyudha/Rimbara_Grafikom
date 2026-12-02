using Rimbara.Mission;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

namespace Rimbara.UI
{
    /// <summary>
    /// Memutar Timeline latar menu (loop) selama layar depan aktif, lalu
    /// mengembalikan kendali kamera ke Cinemachine saat masuk gameplay.
    /// </summary>
    /// <remarks>
    /// Gerakan kamera di-authoring di Assets/Timelines/MenuBackdrop.playable
    /// (Animation track). Track terikat ke Animator pada objek ini dan
    /// menganimasikan transform lokal anak "Main Camera" (bukan root), supaya
    /// Timeline tidak menerapkan konversi root motion yang menggeser pose.
    /// Komponen ini mengatur kapan Timeline diputar, kepemilikan CinemachineBrain,
    /// dan menyediakan timing untuk MenuPhaseMorph. Helper statis di bawah
    /// dipertahankan untuk test dan validasi editor.
    /// </remarks>
    [DefaultExecutionOrder(150)]
    public sealed class MenuBackdropDirector : MonoBehaviour
    {
        // Mode layar depan yang memakai latar kamera sinematik ini.
        private static readonly ScreenMode[] BackdropModes =
        {
            ScreenMode.Menu, ScreenMode.NameEntry, ScreenMode.ZoneSelect, ScreenMode.Settings,
            ScreenMode.Achievements, ScreenMode.Briefing, ScreenMode.Controls
        };

        // Referensi dan pengaturan tur kamera. zonePoses tetap dipakai untuk
        // menghitung jumlah fase MenuPhaseMorph; posisi kamera ada di Timeline.
        [SerializeField] private GameFlow flow;
        [SerializeField] private Camera cameraView;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineCamera overviewCamera;
        [SerializeField] private Transform[] zonePoses;
        [SerializeField] private float holdSeconds = 0f;
        [SerializeField] private float travelSeconds = 12f;
        [SerializeField] private PlayableDirector director;

        private bool active;
        private bool brainWasEnabled;

        public bool IsActive => active;
        public float Clock => director != null ? (float)director.time : 0f;
        public int PoseCount => zonePoses == null ? 0 : zonePoses.Length;
        public float HoldSeconds => holdSeconds;
        public float TravelSeconds => travelSeconds;
        public float SegmentSeconds => Mathf.Max(0f, holdSeconds) + Mathf.Max(0.0001f, travelSeconds);
        public float LoopSeconds => SegmentSeconds * Mathf.Max(1, PoseCount);

        /// <summary>Total durasi satu putaran tur (jumlah pose x (diam + berpindah)).</summary>
        public static float CycleSeconds(int poseCount, float hold, float travel)
        {
            return Mathf.Max(1, poseCount) * (Mathf.Max(0f, hold) + Mathf.Max(0f, travel));
        }

        /// <summary>True kalau mode layar termasuk yang memakai latar sinematik.</summary>
        public static bool IsBackdropMode(ScreenMode mode)
        {
            for (int i = 0; i < BackdropModes.Length; i++)
                if (BackdropModes[i] == mode) return true;
            return false;
        }

        /// <summary>
        /// Sampling pose lama; dipertahankan untuk test dan preview editor.
        /// Runtime tidak lagi memakainya karena kamera digerakkan Timeline.
        /// </summary>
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

        /// <summary>Menyimpan referensi scene yang sudah di-authoring (dipanggil builder/Editor).</summary>
        public void Configure(GameFlow gameFlow, Camera view, CinemachineBrain cameraBrain,
            CinemachineCamera overview, Transform[] poses)
        {
            flow = gameFlow;
            cameraView = view;
            brain = cameraBrain;
            overviewCamera = overview;
            zonePoses = poses;
        }

        /// <summary>Menempatkan Timeline pada detik tertentu; dipakai preview Editor dan test.</summary>
        public void Preview(float seconds)
        {
            if (director == null) return;
            director.time = Mathf.Clamp(seconds, 0f, LoopSeconds);
            director.Evaluate();
        }

        private bool CanRun => flow != null && cameraView != null && director != null;

        private void Awake()
        {
            if (director == null) director = GetComponent<PlayableDirector>();
            if (director == null) director = GetComponentInChildren<PlayableDirector>(true);
            if (director != null) director.extrapolationMode = DirectorWrapMode.Loop;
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
            // Aktif di layar menu; matikan lagi begitu masuk gameplay/pause.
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
            // Simpan status brain dulu agar bisa dikembalikan persis seperti semula.
            active = true;
            brainWasEnabled = brain != null && brain.enabled;
            EnforceControl();
            if (cameraView != null) cameraView.enabled = true;
            if (director != null)
            {
                director.time = 0;
                director.Play();
            }
        }

        // Pastikan hanya kamera tur ini yang mengendalikan view selama menu.
        private void EnforceControl()
        {
            if (brain != null) brain.enabled = false;
            if (overviewCamera != null) overviewCamera.enabled = false;
        }

        // Kembalikan kendali kamera ke Cinemachine saat keluar dari layar menu.
        private void Deactivate()
        {
            if (!active) return;
            active = false;
            if (director != null) director.Stop();
            if (brain != null) brain.enabled = brainWasEnabled;
        }

        /// <summary>Interpolasi Catmull-Rom untuk preview pose (dipakai test).</summary>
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
