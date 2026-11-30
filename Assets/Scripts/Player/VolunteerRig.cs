using System;
using StarterAssets;
using Rimbara.Mission;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimbara.Player
{
    // Adapts RIMBARA's action map to the real Unity Starter Assets motor.
    // No replacement movement implementation is hidden in this component.
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(CharacterController))]
    public sealed class VolunteerRig : MonoBehaviour
    {
        public const string SensitivityPrefKey = "Rimbara_LookSensitivity";
        private const float MouseLookScale = 0.12f;

        [SerializeField] private VolunteerInput controls;
        [SerializeField] private ThirdPersonController starterController;
        [SerializeField] private StarterAssetsInputs starterInputs;
        [SerializeField] private PlayerInput starterPlayerInput;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private CinemachineCamera overviewCamera;
        [SerializeField] private Vector3 spawnPosition = new Vector3(0f, 0.1f, -21f);
        [SerializeField] private float recoveryRadius = 130f;
        [SerializeField] private float recoveryFloor = -8f;
        [SerializeField, Range(0.25f, 2f)] private float lookSensitivity = 1f;
        [SerializeField, Min(1f)] private float gamepadLookDegreesPerSecond = 180f;
        [SerializeField] private bool invertLookY;
        [SerializeField, Min(0.5f)] private float aimCameraDistance = 2.4f;
        [SerializeField, Range(-1f, 1f)] private float aimShoulderX = 0.62f;
        [SerializeField, Range(20f, 80f)] private float aimFieldOfView = 48f;
        [SerializeField, Min(0.5f)] private float aimBlendSpeed = 6f;
        [SerializeField] private LayerMask aimCollisionLayers = (1 << 8) | (1 << 11);
        private CinemachineThirdPersonFollow gameplayFollow;
        private CinemachineThirdPersonAim aimExtension;
        private bool hasBasePose;
        private float baseCameraDistance;
        private Vector3 baseShoulderOffset;
        private float baseFieldOfView;
        private float aimBlend;
        private CharacterController capsule;
        public bool ControlsEnabled { get; private set; }
        public float LookSensitivity => lookSensitivity;
        public bool AimHeld => ControlsEnabled && controls != null && controls.AimHeld;
        public CinemachineThirdPersonAim AimExtension => aimExtension;
        public Camera ViewCamera => viewCamera;
        public Transform CameraTarget => cameraTarget;
        public Animator Animator => animator;
        public ThirdPersonController OfficialController => starterController;
        public CharacterController Capsule => capsule;

        public void Configure(VolunteerInput input, ThirdPersonController motor, StarterAssetsInputs motorInput, PlayerInput playerInput,
            Animator characterAnimator, Transform target)
        {
            controls = input;
            starterController = motor;
            starterInputs = motorInput;
            starterPlayerInput = playerInput;
            animator = characterAnimator;
            cameraTarget = target;
        }

        public void ConfigureScene(Camera camera, CinemachineCamera gameplay, CinemachineCamera overview, Vector3 spawn)
        {
            viewCamera = camera;
            gameplayCamera = gameplay;
            overviewCamera = overview;
            spawnPosition = spawn;
            ResolveCameraRig();
        }

        private void Awake()
        {
            capsule = GetComponent<CharacterController>();
            if (starterController == null || starterInputs == null)
                throw new InvalidOperationException("The official Unity Starter Assets controller is required on the volunteer prefab.");
            // PlayerInput retains its KeyboardMouse control scheme, which the
            // official camera uses, but our action map owns the actual input.
            if (starterPlayerInput != null) starterPlayerInput.DeactivateInput();
            starterInputs.cursorInputForLook = false;
            starterInputs.lookFromTouch = false;
            lookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityPrefKey, 1f), 0.25f, 2f);
            ResolveCameraRig();
            SetControlsEnabled(false);
        }

        private void Update()
        {
            if (!ControlsEnabled) return;
            starterInputs.MoveInput(controls.Move);
            Vector2 look = controls.Look;
            // Mouse delta is a displacement: apply it directly. A stick is a
            // rate: multiply by deltaTime. Never mix the two.
            float lookScale = controls.LookIsGamepad
                ? gamepadLookDegreesPerSecond * Time.deltaTime * lookSensitivity
                : MouseLookScale * lookSensitivity;
            float pitchSign = invertLookY ? 1f : -1f;
            starterInputs.LookInput(new Vector2(look.x, look.y * pitchSign) * lookScale);
            starterInputs.SprintInput(controls.SprintHeld);
            starterInputs.JumpInput(controls.JumpPressed);
            UpdateAimPose();
        }

        private void Start()
        {
            // PlayerInput activates its map in OnEnable, potentially after this
            // adapter's early Awake. All OnEnable calls precede Start, so disable
            // the vendor map again here while retaining its control scheme.
            if (starterPlayerInput != null) starterPlayerInput.DeactivateInput();
        }

        private void LateUpdate()
        {
            if (!ControlsEnabled) return;
            if ((controls.SprayHeld || controls.AimHeld) && viewCamera != null)
                transform.rotation = Quaternion.Euler(0f, viewCamera.transform.eulerAngles.y, 0f);
            // Recovery, not a fail condition. Counters and mission state are untouched.
            // Bound the play space around the spawn so moved restoration grounds stay valid.
            if (transform.position.y < recoveryFloor || (transform.position - spawnPosition).sqrMagnitude > recoveryRadius * recoveryRadius)
                Teleport(spawnPosition);
        }

        public void SetControlsEnabled(bool enabled, bool freezeAnimation = false)
        {
            ControlsEnabled = enabled;
            if (!enabled)
            {
                aimBlend = 0f;
                ApplyAimPose(0f);
            }
            if (starterInputs != null)
            {
                starterInputs.MoveInput(Vector2.zero);
                starterInputs.LookInput(Vector2.zero);
                starterInputs.SprintInput(false);
                starterInputs.JumpInput(false);
                starterInputs.cursorLocked = enabled && CommandLine.Value("--rimbara-smoke") == null;
            }
            if (starterController != null) starterController.enabled = enabled;
            if (controls != null) controls.SetGameplayEnabled(enabled);
            if (animator != null)
            {
                animator.speed = freezeAnimation ? 0f : 1f;
                if (!enabled) animator.SetFloat("Speed", 0f);
            }
        }

        public void SetGameplayView(bool gameplay)
        {
            if (gameplayCamera != null) gameplayCamera.enabled = gameplay;
            if (overviewCamera != null) overviewCamera.enabled = !gameplay;
            if (!gameplay)
            {
                aimBlend = 0f;
                ApplyAimPose(0f);
            }
        }

        public void SetLookSensitivity(float value)
        {
            lookSensitivity = Mathf.Clamp(value, 0.25f, 2f);
            PlayerPrefs.SetFloat(SensitivityPrefKey, lookSensitivity);
            PlayerPrefs.Save();
        }

        private void ResolveCameraRig()
        {
            if (gameplayCamera == null) return;
            if (gameplayFollow == null) gameplayFollow = gameplayCamera.GetComponent<CinemachineThirdPersonFollow>();
            if (gameplayFollow != null && !hasBasePose)
            {
                baseCameraDistance = gameplayFollow.CameraDistance;
                baseShoulderOffset = gameplayFollow.ShoulderOffset;
                baseFieldOfView = gameplayCamera.Lens.FieldOfView;
                hasBasePose = true;
            }
            aimExtension = gameplayCamera.GetComponent<CinemachineThirdPersonAim>();
            if (aimExtension == null) aimExtension = gameplayCamera.gameObject.AddComponent<CinemachineThirdPersonAim>();
            aimExtension.AimCollisionFilter = aimCollisionLayers;
            aimExtension.IgnoreTag = "Player";
            aimExtension.AimDistance = 100f;
            aimExtension.NoiseCancellation = false;
        }

        private void UpdateAimPose()
        {
            if (gameplayFollow == null || !hasBasePose) return;
            bool wantAim = controls != null && controls.AimHeld && gameplayCamera != null && gameplayCamera.enabled;
            aimBlend = Mathf.MoveTowards(aimBlend, wantAim ? 1f : 0f, Time.deltaTime * aimBlendSpeed);
            ApplyAimPose(aimBlend);
        }

        private void ApplyAimPose(float blend)
        {
            if (gameplayFollow == null || !hasBasePose) return;
            gameplayFollow.CameraDistance = Mathf.Lerp(baseCameraDistance, aimCameraDistance, blend);
            gameplayFollow.ShoulderOffset = new Vector3(
                Mathf.Lerp(baseShoulderOffset.x, aimShoulderX, blend), baseShoulderOffset.y, baseShoulderOffset.z);
            if (gameplayCamera == null) return;
            LensSettings lens = gameplayCamera.Lens;
            lens.FieldOfView = Mathf.Lerp(baseFieldOfView, aimFieldOfView, blend);
            gameplayCamera.Lens = lens;
        }

        public void Teleport(Vector3 position)
        {
            bool wasEnabled = capsule.enabled;
            Vector3 delta = position - transform.position;
            capsule.enabled = false;
            transform.position = position;
            capsule.enabled = wasEnabled;
            if (gameplayCamera != null) gameplayCamera.OnTargetObjectWarped(cameraTarget, delta);
        }

        // Useful when placing a scene camera and for opt-in runtime verification.
        public void SetCameraOrbit(float yaw, float pitch)
        {
            StarterCameraOrbit.Set(starterController, cameraTarget, yaw, pitch);
        }
    }
}
