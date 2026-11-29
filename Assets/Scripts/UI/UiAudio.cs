using Rimbara.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    /// <summary>
    /// Plays the small interface sounds used across the HUD and binds every
    /// authored button, toggle, and slider once the canvas is alive.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class UiAudio : MonoBehaviour
    {
        public static UiAudio Instance { get; private set; }

        [SerializeField] private float clickVolume = 0.45f;
        [SerializeField] private float hoverVolume = 0.16f;
        [SerializeField] private float toggleVolume = 0.35f;
        [SerializeField] private float tickVolume = 0.10f;
        [SerializeField] private float openVolume = 0.32f;

        private AudioSource source;
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip hover;
        [SerializeField] private AudioClip toggle;
        [SerializeField] private AudioClip open;
        [SerializeField] private AudioClip close;
        [SerializeField] private AudioClip tick;
        private GameFlow flow;
        private ScreenMode lastMode;
        private float lastHoverTime;
        private float lastTickTime;

        private void Awake()
        {
            Instance = this;
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.volume = 1f;
        }

        private void Start()
        {
            Bind();
            flow = FindFirstObjectByType<GameFlow>();
            if (flow != null)
            {
                lastMode = flow.Mode;
                flow.ModeChanged += OnModeChanged;
            }
        }

        public void Bind()
        {
            foreach (Button button in GetComponentsInChildren<Button>(true))
                if (button.GetComponent<UiButtonSfx>() == null)
                    button.gameObject.AddComponent<UiButtonSfx>();
            foreach (Toggle control in GetComponentsInChildren<Toggle>(true))
                if (control.GetComponent<UiControlSfx>() == null)
                    control.gameObject.AddComponent<UiControlSfx>();
            foreach (Slider control in GetComponentsInChildren<Slider>(true))
                if (control.GetComponent<UiControlSfx>() == null)
                    control.gameObject.AddComponent<UiControlSfx>();
        }

        public void PlayClick() { Play(click, clickVolume); }

        public void PlayHover()
        {
            if (Time.unscaledTime - lastHoverTime < 0.04f) return;
            lastHoverTime = Time.unscaledTime;
            Play(hover, hoverVolume);
        }

        public void PlayToggle() { Play(toggle, toggleVolume); }

        public void PlayTick()
        {
            if (Time.unscaledTime - lastTickTime < 0.06f) return;
            lastTickTime = Time.unscaledTime;
            Play(tick, tickVolume);
        }

        private void OnModeChanged(ScreenMode mode)
        {
            bool wasMenu = MenuBackdropDirector.IsBackdropMode(lastMode);
            bool isMenu = MenuBackdropDirector.IsBackdropMode(mode);
            if (!wasMenu && isMenu) Play(open, openVolume);
            else if (wasMenu && !isMenu) Play(close, openVolume);
            lastMode = mode;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (source != null && clip != null) source.PlayOneShot(clip, volume);
        }

        private void OnDestroy()
        {
            if (flow != null) flow.ModeChanged -= OnModeChanged;
            if (Instance == this) Instance = null;
        }
    }
}
