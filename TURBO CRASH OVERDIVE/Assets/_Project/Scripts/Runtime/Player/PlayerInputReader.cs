using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TurboCrash
{
    /// <summary>
    /// Lee el Input (Input System, con mapa "Gameplay" del asset TurboCrashControls.inputactions)
    /// y expone el estado ya interpretado al resto de sistemas. Si el proyecto no tuviera activo
    /// el nuevo Input System, usa el Input Manager clásico como respaldo.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class PlayerInputReader : MonoBehaviour
    {
#if ENABLE_INPUT_SYSTEM
        [Tooltip("Assets/_Project/Input/TurboCrashControls.inputactions")]
        public InputActionAsset actions;
        InputAction _move, _fire, _boost, _brake, _dash, _pause, _restart, _confirm, _debug, _point, _pointDelta;
#endif
        [Tooltip("Segundos sin mover el ratón tras los que se vuelve al control por teclado/mando.")]
        public float mouseIdleTimeout = 1.5f;

        public Vector2 Move { get; private set; }
        public bool FireHeld { get; private set; }
        public bool BoostHeld { get; private set; }
        public bool BrakeHeld { get; private set; }
        public bool DashPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool RestartPressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public bool DebugTogglePressed { get; private set; }
        public bool MouseSteering { get; private set; }
        public Vector2 PointerScreen { get; private set; }
        public string ActiveDevice { get; private set; } = "Teclado";

        float _lastMouseMove = -100f;

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (actions == null) actions = BuildDefaultActions();
            var map = actions.FindActionMap("Gameplay", true);
            _move = map.FindAction("Move", true);
            _fire = map.FindAction("Fire", true);
            _boost = map.FindAction("Boost", true);
            _brake = map.FindAction("Brake", true);
            _dash = map.FindAction("BarrelRoll", true);
            _pause = map.FindAction("Pause", true);
            _restart = map.FindAction("Restart", true);
            _confirm = map.FindAction("Confirm", true);
            _debug = map.FindAction("DebugPanel", true);
            _point = map.FindAction("Point", true);
            _pointDelta = map.FindAction("PointDelta", true);
            map.Enable();
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (actions != null) actions.FindActionMap("Gameplay", true).Disable();
#endif
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            FireHeld = _fire.IsPressed();
            BoostHeld = _boost.IsPressed();
            BrakeHeld = _brake.IsPressed();
            DashPressed = _dash.WasPressedThisFrame();
            PausePressed = _pause.WasPressedThisFrame();
            RestartPressed = _restart.WasPressedThisFrame();
            ConfirmPressed = _confirm.WasPressedThisFrame();
            DebugTogglePressed = _debug.WasPressedThisFrame();
            PointerScreen = _point.ReadValue<Vector2>();
            Vector2 delta = _pointDelta.ReadValue<Vector2>();
            if (_move.activeControl != null) ActiveDevice = _move.activeControl.device is Gamepad ? "Mando" : "Teclado";
            if (delta.sqrMagnitude > 4f) { _lastMouseMove = Time.unscaledTime; ActiveDevice = "Ratón"; }
#else
            Move = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
            FireHeld = Input.GetButton("Fire1") || Input.GetKey(KeyCode.J);
            BoostHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.K);
            BrakeHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.L);
            DashPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(1);
            PausePressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            RestartPressed = Input.GetKeyDown(KeyCode.R);
            ConfirmPressed = Input.GetKeyDown(KeyCode.Return);
            DebugTogglePressed = Input.GetKeyDown(KeyCode.F1);
            Vector2 mp = Input.mousePosition;
            if ((mp - PointerScreen).sqrMagnitude > 4f) { _lastMouseMove = Time.unscaledTime; ActiveDevice = "Ratón"; }
            PointerScreen = mp;
#endif
            bool usingStick = Move.sqrMagnitude > 0.01f;
            if (usingStick) _lastMouseMove = -100f;
            MouseSteering = !usingStick && Time.unscaledTime - _lastMouseMove < mouseIdleTimeout;
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>Respaldo por código si no se asignó el .inputactions (mismos bindings).</summary>
        public static InputActionAsset BuildDefaultActions()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("Gameplay");
            var move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.AddBinding("<Gamepad>/dpad");
            var fire = map.AddAction("Fire", InputActionType.Button);
            fire.AddBinding("<Mouse>/leftButton"); fire.AddBinding("<Keyboard>/j"); fire.AddBinding("<Gamepad>/rightTrigger"); fire.AddBinding("<Gamepad>/buttonWest");
            var boost = map.AddAction("Boost", InputActionType.Button);
            boost.AddBinding("<Keyboard>/leftShift"); boost.AddBinding("<Keyboard>/k"); boost.AddBinding("<Gamepad>/rightShoulder"); boost.AddBinding("<Gamepad>/buttonNorth");
            var brake = map.AddAction("Brake", InputActionType.Button);
            brake.AddBinding("<Keyboard>/leftCtrl"); brake.AddBinding("<Keyboard>/l"); brake.AddBinding("<Gamepad>/leftShoulder"); brake.AddBinding("<Gamepad>/leftTrigger");
            var dash = map.AddAction("BarrelRoll", InputActionType.Button);
            dash.AddBinding("<Keyboard>/space"); dash.AddBinding("<Mouse>/rightButton"); dash.AddBinding("<Gamepad>/buttonSouth"); dash.AddBinding("<Gamepad>/buttonEast");
            var pause = map.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape"); pause.AddBinding("<Keyboard>/p"); pause.AddBinding("<Gamepad>/start");
            var restart = map.AddAction("Restart", InputActionType.Button);
            restart.AddBinding("<Keyboard>/r"); restart.AddBinding("<Gamepad>/select");
            var confirm = map.AddAction("Confirm", InputActionType.Button);
            confirm.AddBinding("<Keyboard>/enter"); confirm.AddBinding("<Keyboard>/numpadEnter"); confirm.AddBinding("<Gamepad>/buttonSouth");
            var dbg = map.AddAction("DebugPanel", InputActionType.Button);
            dbg.AddBinding("<Keyboard>/f1");
            var point = map.AddAction("Point", InputActionType.PassThrough);
            point.AddBinding("<Mouse>/position");
            var pdelta = map.AddAction("PointDelta", InputActionType.PassThrough);
            pdelta.AddBinding("<Mouse>/delta");
            return asset;
        }
#endif
    }
}
