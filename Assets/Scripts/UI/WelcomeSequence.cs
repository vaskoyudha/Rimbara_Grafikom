using Rimbara.Mission;
using Rimbara.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rimbara.UI
{
    /// <summary>
    /// Plays the short post-cinematic welcome: scrim, greeting card, RIMBARA
    /// logo, then a mission card that flies into the top-right corner. The
    /// sequence is unscaled, skippable and a no-op when the HUD or the
    /// storyline chapter is missing.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class WelcomeSequence : MonoBehaviour
    {
        public enum Phase { Scrim, Greeting, Logo, Mission, Flight, Done }

        public const float ScrimSeconds = 0.45f;
        public const float GreetingSeconds = 2.8f;
        public const float LogoSeconds = 2.2f;
        public const float MissionSeconds = 2.0f;
        public const float FlightSeconds = 0.9f;
        private const float InputGraceSeconds = 0.35f;

        [SerializeField] private HudReferences view;

        private GameFlow flow;
        private DisasterChapter chapter;
        private CanvasGroup layerGroup;
        private CanvasGroup cardGroup;
        private CanvasGroup greetingGroup;
        private CanvasGroup logoGroup;
        private CanvasGroup missionGroup;
        private RectTransform missionCard;
        private RectTransform welcomeCard;
        private Button skipButton;
        private Button scrimButton;
        private Vector2 missionHome;
        private Vector3 missionHomeScale;
        private Vector2 missionSize;
        private Vector2 descriptionHome;
        private GameObject missionTitle;
        private Vector2 welcomeHome;
        private bool playing;
        private float elapsed;
        private float inputGrace;

        public static float TotalSeconds =>
            ScrimSeconds + GreetingSeconds + LogoSeconds + MissionSeconds + FlightSeconds;

        public bool HasAuthoredView =>
            view != null && view.WelcomeLayer != null && view.WelcomeCard != null
            && view.MissionCard != null;

        public bool IsPlaying => playing;

        public static Phase PhaseForTime(float seconds, out float progress)
        {
            const float Epsilon = 0.0001f;
            float time = Mathf.Max(0f, seconds);
            if (time < ScrimSeconds - Epsilon)
            {
                progress = time / ScrimSeconds;
                return Phase.Scrim;
            }
            time -= ScrimSeconds;
            if (time < GreetingSeconds - Epsilon)
            {
                progress = time / GreetingSeconds;
                return Phase.Greeting;
            }
            time -= GreetingSeconds;
            if (time < LogoSeconds - Epsilon)
            {
                progress = time / LogoSeconds;
                return Phase.Logo;
            }
            time -= LogoSeconds;
            if (time < MissionSeconds - Epsilon)
            {
                progress = time / MissionSeconds;
                return Phase.Mission;
            }
            time -= MissionSeconds;
            if (time < FlightSeconds - Epsilon)
            {
                progress = time / FlightSeconds;
                return Phase.Flight;
            }
            progress = 1f;
            return Phase.Done;
        }

        private void Awake()
        {
            flow = FindFirstObjectByType<GameFlow>();
            chapter = FindFirstObjectByType<DisasterChapter>();
            if (flow != null) flow.ModeChanged += OnModeChanged;
            ResolveView();
            if (view != null && view.WelcomeLayer != null) view.WelcomeLayer.SetActive(false);
            if (missionCard != null)
            {
                missionHome = missionCard.anchoredPosition;
                missionHomeScale = missionCard.localScale;
                missionSize = missionCard.sizeDelta;
                if (view != null && view.MissionCardDescription != null)
                    descriptionHome = view.MissionCardDescription.rectTransform.anchoredPosition;
                if (view != null && view.MissionCardTitle != null)
                    missionTitle = view.MissionCardTitle.gameObject;
                missionCard.gameObject.SetActive(false);
            }
            if (welcomeCard != null) welcomeHome = welcomeCard.anchoredPosition;
            if (skipButton != null) skipButton.onClick.AddListener(Skip);
            if (scrimButton != null) scrimButton.onClick.AddListener(Skip);
        }

        private void ResolveView()
        {
            if (view == null)
            {
                RimbaraHud hud = FindFirstObjectByType<RimbaraHud>(FindObjectsInactive.Include);
                if (hud != null) view = hud.View;
            }
            if (view == null) return;

            if (view.WelcomeLayer != null) layerGroup = EnsureGroup(view.WelcomeLayer);
            if (view.WelcomeCard != null) cardGroup = EnsureGroup(view.WelcomeCard.gameObject);
            if (view.WelcomeGreetingGroup != null) greetingGroup = EnsureGroup(view.WelcomeGreetingGroup);
            if (view.WelcomeLogoGroup != null) logoGroup = EnsureGroup(view.WelcomeLogoGroup);
            if (view.MissionCard != null)
            {
                missionCard = view.MissionCard.GetComponent<RectTransform>();
                missionGroup = EnsureGroup(view.MissionCard);
            }
            welcomeCard = view.WelcomeCard;
            skipButton = view.WelcomeSkip;
            if (view.WelcomeScrim != null)
            {
                scrimButton = view.WelcomeScrim.GetComponent<Button>();
                if (scrimButton == null) scrimButton = view.WelcomeScrim.AddComponent<Button>();
                scrimButton.transition = Selectable.Transition.None;
                scrimButton.targetGraphic = view.WelcomeScrim.GetComponent<Image>();
            }
        }

        private static CanvasGroup EnsureGroup(GameObject target)
        {
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.AddComponent<CanvasGroup>();
            return group;
        }

        private void OnModeChanged(ScreenMode mode)
        {
            if (mode == ScreenMode.Welcome) Play();
            else if (playing) Stop();
        }

        public void Play()
        {
            if (flow == null) return;
            if (chapter == null || !HasAuthoredView)
            {
                flow.EndWelcome();
                return;
            }

            playing = true;
            elapsed = 0f;
            inputGrace = 0f;
            if (view.WelcomeTitle != null)
                view.WelcomeTitle.text = "SELAMAT DATANG,\n" + PlayerProfile.Name.ToUpperInvariant();
            if (layerGroup != null) layerGroup.alpha = 0f;
            if (cardGroup != null) cardGroup.alpha = 0f;
            if (greetingGroup != null) greetingGroup.alpha = 0f;
            if (logoGroup != null) logoGroup.alpha = 0f;
            if (missionGroup != null) missionGroup.alpha = 0f;
            if (welcomeCard != null) welcomeCard.anchoredPosition = welcomeHome + new Vector2(0f, -16f);
            if (missionTitle != null) missionTitle.SetActive(true);
            if (missionCard != null)
            {
                missionCard.sizeDelta = missionSize;
                if (view != null && view.MissionCardDescription != null)
                    view.MissionCardDescription.rectTransform.anchoredPosition = descriptionHome;
                missionCard.anchoredPosition = missionHome;
                missionCard.localScale = missionHomeScale;
                missionCard.gameObject.SetActive(false);
            }
            view.WelcomeLayer.SetActive(true);
        }

        private void Update()
        {
            if (!playing) return;
            elapsed += Time.unscaledDeltaTime;
            inputGrace += Time.unscaledDeltaTime;
            if (inputGrace >= InputGraceSeconds && SkipPressed())
            {
                Finish();
                return;
            }

            Phase phase = PhaseForTime(elapsed, out float progress);
            Apply(phase, progress);
            if (phase == Phase.Done) Finish();
        }

        private static bool SkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                return true;
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        private void Apply(Phase phase, float progress)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
            if (layerGroup != null)
                layerGroup.alpha = phase == Phase.Scrim ? Mathf.Clamp01(progress)
                    : phase == Phase.Flight
                        ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, progress))
                        : 1f;
            if (cardGroup != null)
                cardGroup.alpha = phase == Phase.Greeting ? Mathf.Clamp01(progress * 3f)
                    : phase == Phase.Logo ? 1f
                    : phase == Phase.Mission ? 1f - Mathf.Clamp01(progress * 3f) : 0f;
            if (greetingGroup != null)
                greetingGroup.alpha = phase == Phase.Greeting ? Mathf.Clamp01(progress * 3f)
                    : phase == Phase.Logo ? 1f - Mathf.Clamp01(progress * 5f) : 0f;
            if (logoGroup != null)
                logoGroup.alpha = phase == Phase.Logo ? Mathf.Clamp01((progress - 0.1f) * 2.2f)
                    : phase == Phase.Mission ? 1f - Mathf.Clamp01(progress * 5f) : 0f;
            if (welcomeCard != null)
                welcomeCard.anchoredPosition = welcomeHome + new Vector2(0f,
                    phase == Phase.Greeting ? Mathf.Lerp(-16f, 0f, smooth) : 0f);

            if (missionCard == null) return;
            switch (phase)
            {
                case Phase.Mission:
                    missionCard.gameObject.SetActive(true);
                    missionCard.anchoredPosition = MissionCenterPosition();
                    missionCard.localScale = missionHomeScale * 1.7f;
                    if (missionGroup != null) missionGroup.alpha = Mathf.Clamp01(progress * 3f);
                    break;
                case Phase.Flight:
                    missionCard.gameObject.SetActive(true);
                    missionCard.anchoredPosition = Vector2.Lerp(MissionCenterPosition(), missionHome, smooth);
                    missionCard.localScale = Vector3.Lerp(missionHomeScale * 1.7f, missionHomeScale, smooth);
                    if (missionGroup != null) missionGroup.alpha = 1f;
                    break;
                case Phase.Done:
                    missionCard.gameObject.SetActive(true);
                    missionCard.anchoredPosition = missionHome;
                    missionCard.localScale = missionHomeScale;
                    if (missionGroup != null) missionGroup.alpha = 1f;
                    break;
            }
        }

        private Vector2 MissionCenterPosition()
        {
            RectTransform parent = missionCard.parent as RectTransform;
            float width = parent != null ? parent.rect.width : HudLayout.ReferenceWidth;
            float height = parent != null ? parent.rect.height : HudLayout.ReferenceHeight;
            float scale = missionHomeScale.x * 1.7f;
            return new Vector2(-(width - missionCard.rect.width * scale) * 0.5f,
                -(height - missionCard.rect.height * scale) * 0.5f);
        }

        public void Skip() { if (playing) Finish(); }

        private void Finish()
        {
            if (!playing) return;
            playing = false;
            if (layerGroup != null) layerGroup.alpha = 0f;
            if (view.WelcomeLayer != null) view.WelcomeLayer.SetActive(false);
            if (missionCard != null)
            {
                missionCard.gameObject.SetActive(true);
                missionCard.anchoredPosition = missionHome;
                missionCard.localScale = missionHomeScale;
                if (missionGroup != null) missionGroup.alpha = 1f;
            }
            ApplyCompactCard();
            if (flow != null) flow.EndWelcome();
        }

        private void ApplyCompactCard()
        {
            if (missionTitle != null) missionTitle.SetActive(false);
            if (missionCard != null) missionCard.sizeDelta = new Vector2(428f, 76f);
            if (view != null && view.MissionCardDescription != null)
                view.MissionCardDescription.rectTransform.anchoredPosition = new Vector2(18f, -14f);
        }

        private void Stop()
        {
            playing = false;
            if (layerGroup != null) layerGroup.alpha = 0f;
            if (view != null && view.WelcomeLayer != null) view.WelcomeLayer.SetActive(false);
            if (missionCard != null)
            {
                missionCard.gameObject.SetActive(true);
                missionCard.anchoredPosition = missionHome;
                missionCard.localScale = missionHomeScale;
                if (missionGroup != null) missionGroup.alpha = 1f;
            }
            ApplyCompactCard();
        }

        private void OnDestroy()
        {
            if (flow != null) flow.ModeChanged -= OnModeChanged;
            if (skipButton != null) skipButton.onClick.RemoveListener(Skip);
            if (scrimButton != null) scrimButton.onClick.RemoveListener(Skip);
        }
    }
}
