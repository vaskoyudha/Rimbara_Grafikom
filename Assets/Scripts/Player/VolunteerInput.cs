using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimbara.Player
{
    // Separate RIMBARA action map for interaction, water, pause and the test
    // driver. VolunteerRig feeds movement into the unmodified official motor;
    // the Starter Assets PlayerInput map is deactivated to avoid double input.
    [DefaultExecutionOrder(-100)]
    public sealed class VolunteerInput : MonoBehaviour
    {
        private InputActionMap actions;
        private InputAction move;
        private InputAction look;
        private InputAction sprint;
        private InputAction jump;
        private InputAction interact;
        private InputAction spray;
        private InputAction aim;
        private InputAction pause;
        private InputAction inventory;
        private InputAction slot1;
        private InputAction slot2;
        private InputAction slot3;
        private InputAction cycle;
        private bool testMode;
        private Vector2 testMove;
        private Vector2 testLook;
        private bool testSprint;
        private bool testJump;
        private bool testInteract;
        private bool testSpray;
        private bool testAim;
        private bool testSlot1;
        private bool testSlot2;
        private bool testSlot3;
        private float testCycle;
        public bool GameplayEnabled { get; private set; }
        public Vector2 Move => GameplayEnabled ? testMode ? testMove : move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => GameplayEnabled ? testMode ? testLook : look.ReadValue<Vector2>() : Vector2.zero;
        public bool SprintHeld => GameplayEnabled && (testMode ? testSprint : sprint.IsPressed());
        public bool JumpPressed => GameplayEnabled && (testMode ? testJump : jump.WasPressedThisFrame());
        public bool InteractPressed => GameplayEnabled && (testMode ? testInteract : interact.WasPressedThisFrame());
        public bool SprayHeld => GameplayEnabled && (testMode ? testSpray : spray.IsPressed());
        public bool AimHeld => GameplayEnabled && (testMode ? testAim : aim.IsPressed());
        public bool LookIsGamepad => !testMode && look.activeControl != null && look.activeControl.device is Gamepad;
        public bool PausePressed => !testMode && pause.WasPressedThisFrame();
        public bool InventoryPressed => !testMode && inventory.WasPressedThisFrame();
        public bool Slot1Pressed => GameplayEnabled && (testMode ? testSlot1 : slot1.WasPressedThisFrame());
        public bool Slot2Pressed => GameplayEnabled && (testMode ? testSlot2 : slot2.WasPressedThisFrame());
        public bool Slot3Pressed => GameplayEnabled && (testMode ? testSlot3 : slot3.WasPressedThisFrame());
        public float CycleDelta => GameplayEnabled ? (testMode ? testCycle : cycle.ReadValue<float>()) : 0f;

        private void Awake()
        {
            actions = new InputActionMap("Rimbara");
            move = actions.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            look = actions.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            look.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone(min=0.15,max=0.95)");
            sprint = actions.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            sprint.AddBinding("<Keyboard>/rightShift");
            jump = actions.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");
            interact = actions.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonWest");
            spray = actions.AddAction("Spray", InputActionType.Button, "<Mouse>/leftButton");
            spray.AddBinding("<Gamepad>/rightTrigger");
            aim = actions.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            aim.AddBinding("<Gamepad>/leftTrigger");
            pause = actions.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");
            inventory = actions.AddAction("Inventory", InputActionType.Button, "<Keyboard>/i");
            slot1 = actions.AddAction("Slot 1", InputActionType.Button, "<Keyboard>/1");
            slot1.AddBinding("<Gamepad>/dpad/up");
            slot2 = actions.AddAction("Slot 2", InputActionType.Button, "<Keyboard>/2");
            slot2.AddBinding("<Gamepad>/dpad/right");
            slot3 = actions.AddAction("Slot 3", InputActionType.Button, "<Keyboard>/3");
            slot3.AddBinding("<Gamepad>/dpad/down");
            cycle = actions.AddAction("Cycle slot", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");
            cycle.AddBinding("<Gamepad>/dpad/left").WithProcessor("scale(factor=-1)");
        }

        private void OnEnable() { actions?.Enable(); }
        private void OnDisable() { actions?.Disable(); }

        public void SetGameplayEnabled(bool enabled)
        {
            GameplayEnabled = enabled;
            if (!enabled) SetTestInput(Vector2.zero, Vector2.zero, false, false, false);
        }

        public void EnableTestDriver(bool enabled) { testMode = enabled; }

        public void SetTestJump(bool pressed) { testJump = pressed; }

        public void SetTestAim(bool pressed) { testAim = pressed; }

        public void SetTestSlot(int index)
        {
            if (index == 0) testSlot1 = true;
            else if (index == 1) testSlot2 = true;
            else if (index == 2) testSlot3 = true;
        }

        public void SetTestCycle(float delta) { testCycle = delta; }

        public void SetTestInput(Vector2 movement, Vector2 cameraLook, bool running, bool interacting, bool spraying,
            bool aiming = false)
        {
            testMove = Vector2.ClampMagnitude(movement, 1f);
            testLook = cameraLook;
            testSprint = running;
            testInteract = interacting;
            testSpray = spraying;
            testAim = aiming;
        }

        private void OnDestroy() { actions?.Dispose(); }
    }
}
