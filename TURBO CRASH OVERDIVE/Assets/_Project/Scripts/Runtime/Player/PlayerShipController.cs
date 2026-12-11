using System;
using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Controlador principal de la nave Valkyria (Rail Shooter 3D).
    ///  - Movimiento omnidireccional en el plano XY del raíl con inercia (aceleración,
    ///    desaceleración y bonus de giro brusco por eje) y curva de sensibilidad.
    ///  - Control alternativo con ratón (la nave persigue el punto del puntero).
    ///  - Suavizado de giros: alabeo/cabeceo/guiñada procedurales con SmoothDampAngle.
    ///  - Tonel/esquiva con Input Buffer, cooldown, i-frames y "coyote dodge".
    ///  - Turbo/Freno con energía.
    ///  - Envía parámetros al Animator (FSM: Idle, Move, Boost, Brake, BarrelRoll, Hit, Dead).
    /// </summary>
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerShipController : MonoBehaviour
    {
        [Header("Referencias")]
        public PlayerTuning tuning;
        public RailMover rail;
        [Tooltip("Pivote al que se aplica el alabeo/cabeceo procedural.")]
        public Transform bankingPivot;
        [Tooltip("Animator de la nave (Player.controller).")]
        public Animator animator;
        public PlayerWeapon weapon;
        public PlayerHealth health;
        public Camera viewCamera;

        public PlayerInputReader Input { get; private set; }
        public Vector2 Velocity => _velocity;
        public Vector2 LocalPosition => _pos;
        public float BoostEnergy { get; private set; }
        public float BoostEnergy01 => tuning ? BoostEnergy / tuning.boostEnergyMax : 0f;
        public bool IsDashing => _dashTimer > 0f;
        public float DashCooldown01 => tuning ? Mathf.Clamp01(_dashCooldownTimer / (tuning.dashCooldown + tuning.dashDuration)) : 0f;
        public float DashBufferRemaining => _dashBufferTimer;
        public bool IsBoosting { get; private set; }
        public bool IsBraking { get; private set; }
        public bool ControlEnabled { get; set; } = true;
        public Vector2 ShapedInput { get; private set; }

        public event Action<int> OnDash;           // dirección -1 / +1
        public event Action<bool> OnBoostChanged;

        // Hashes del Animator
        static readonly int HashMoveX = Animator.StringToHash("MoveX");
        static readonly int HashMoveY = Animator.StringToHash("MoveY");
        static readonly int HashInputMag = Animator.StringToHash("InputMagnitude");
        static readonly int HashBoost = Animator.StringToHash("Boosting");
        static readonly int HashBrake = Animator.StringToHash("Braking");
        static readonly int HashRoll = Animator.StringToHash("BarrelRoll");
        static readonly int HashRollDir = Animator.StringToHash("RollDirection");
        static readonly int HashSpeed = Animator.StringToHash("Speed01");

        Vector2 _pos, _velocity;
        float _roll, _pitch, _yaw, _rollVel, _pitchVel, _yawVel;
        float _dashTimer, _dashCooldownTimer, _dashBufferTimer;
        int _dashDir = 1, _lastMoveDir = 1;
        float _boostRegenTimer;
        bool _boostLocked;

        void Awake()
        {
            Input = GetComponent<PlayerInputReader>();
            if (health == null) health = GetComponent<PlayerHealth>();
            if (weapon == null) weapon = GetComponent<PlayerWeapon>();
            _pos = transform.localPosition;
            BoostEnergy = tuning.boostEnergyMax;
        }

        void Start()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var gm = GameManager.Instance;
            bool canControl = ControlEnabled && (gm == null || gm.IsPlaying) && (health == null || !health.IsDead);

            Vector2 desiredVelocity = Vector2.zero;
            Vector2 animInput = Vector2.zero;

            if (canControl)
            {
                if (Input.MouseSteering && viewCamera != null)
                {
                    // Control con ratón: el punto bajo el puntero (en el plano de la nave) es el objetivo.
                    Vector2 target = PointerToRailLocal(Input.PointerScreen);
                    Vector2 delta = target - _pos;
                    if (delta.magnitude > tuning.mouseDeadZone)
                        desiredVelocity = delta * tuning.mouseFollowGain;
                    desiredVelocity.x = Mathf.Clamp(desiredVelocity.x, -tuning.maxStrafeSpeed, tuning.maxStrafeSpeed);
                    desiredVelocity.y = Mathf.Clamp(desiredVelocity.y, -tuning.maxVerticalSpeed, tuning.maxVerticalSpeed);
                    animInput = new Vector2(desiredVelocity.x / tuning.maxStrafeSpeed, desiredVelocity.y / tuning.maxVerticalSpeed);
                }
                else
                {
                    Vector2 shaped = ShapeInput(Input.Move);
                    desiredVelocity = new Vector2(shaped.x * tuning.maxStrafeSpeed, shaped.y * tuning.maxVerticalSpeed);
                    animInput = shaped;
                }
                ShapedInput = animInput;
                if (Mathf.Abs(animInput.x) > 0.2f) _lastMoveDir = animInput.x > 0 ? 1 : -1;

                HandleDash(dt);
                HandleThrottle(dt);
                if (weapon != null) weapon.SetFiring(Input.FireHeld);
            }
            else
            {
                ShapedInput = Vector2.zero;
                if (weapon != null) weapon.SetFiring(false);
                if (IsBoosting || IsBraking) SetThrottle(false, false);
                _dashTimer = 0f;
            }

            // --- Inercia por eje: acelera rápido, frena suave y da un extra al invertir el sentido ---
            if (_dashTimer > 0f)
            {
                float t01 = 1f - _dashTimer / tuning.dashDuration;
                _velocity.x = _dashDir * tuning.dashSpeed * tuning.dashSpeedCurve.Evaluate(t01);
                _velocity.y = Mathf.MoveTowards(_velocity.y, desiredVelocity.y, tuning.acceleration * dt);
                _dashTimer -= dt;
                if (_dashTimer <= 0f) _velocity.x = _dashDir * Mathf.Min(tuning.maxStrafeSpeed, Mathf.Abs(_velocity.x));
            }
            else
            {
                _velocity.x = Approach(_velocity.x, desiredVelocity.x, dt);
                _velocity.y = Approach(_velocity.y, desiredVelocity.y, dt);
            }

            // --- Bordes suaves: la velocidad hacia el borde se reduce dentro de la zona blanda ---
            _velocity.x = SoftEdge(_pos.x, _velocity.x, tuning.boundsHalfWidth);
            _velocity.y = SoftEdge(_pos.y, _velocity.y, tuning.boundsHalfHeight);

            _pos += _velocity * dt;
            if (Mathf.Abs(_pos.x) > tuning.boundsHalfWidth) { _pos.x = Mathf.Sign(_pos.x) * tuning.boundsHalfWidth; _velocity.x = 0f; }
            if (Mathf.Abs(_pos.y) > tuning.boundsHalfHeight) { _pos.y = Mathf.Sign(_pos.y) * tuning.boundsHalfHeight; _velocity.y = 0f; }
            transform.localPosition = new Vector3(_pos.x, _pos.y, 0f);

            UpdateBanking(dt);
            UpdateAnimator(animInput, dt);
        }

        float Approach(float current, float target, float dt)
        {
            bool releasing = Mathf.Abs(target) < 0.01f;
            bool reversing = !releasing && Mathf.Abs(current) > 0.01f && Mathf.Sign(target) != Mathf.Sign(current);
            float rate = releasing ? tuning.deceleration
                       : reversing ? tuning.acceleration * tuning.turnaroundMultiplier
                       : (Mathf.Abs(target) >= Mathf.Abs(current) ? tuning.acceleration : tuning.deceleration);
            return Mathf.MoveTowards(current, target, rate * dt);
        }

        float SoftEdge(float pos, float vel, float half)
        {
            if (tuning.edgeSoftZone <= 0f) return vel;
            float distToEdge = half - Mathf.Abs(pos);
            bool towardsEdge = Mathf.Sign(vel) == Mathf.Sign(pos);
            if (towardsEdge && distToEdge < tuning.edgeSoftZone)
                vel *= Mathf.Clamp01(distToEdge / tuning.edgeSoftZone + 0.15f);
            return vel;
        }

        /// <summary>Zona muerta radial + curva de respuesta sobre la magnitud.</summary>
        Vector2 ShapeInput(Vector2 raw)
        {
            float mag = raw.magnitude;
            if (mag < tuning.stickDeadZone) return Vector2.zero;
            float norm = Mathf.InverseLerp(tuning.stickDeadZone, 1f, Mathf.Min(1f, mag));
            float shaped = tuning.inputResponse.Evaluate(norm);
            return raw / mag * shaped;
        }

        void HandleDash(float dt)
        {
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_dashBufferTimer > 0f) _dashBufferTimer -= dt;

            // INPUT BUFFER: la pulsación se guarda unos ms y se ejecuta en cuanto el dash está disponible.
            if (Input.DashPressed) _dashBufferTimer = tuning.dashInputBuffer;

            if (_dashBufferTimer > 0f && _dashCooldownTimer <= 0f && _dashTimer <= 0f)
            {
                _dashBufferTimer = 0f;
                float x = Input.MouseSteering ? _velocity.x : Input.Move.x;
                _dashDir = Mathf.Abs(x) > 0.15f ? (x > 0 ? 1 : -1) : _lastMoveDir;
                _dashTimer = tuning.dashDuration;
                _dashCooldownTimer = tuning.dashDuration + tuning.dashCooldown;
                if (animator != null)
                {
                    animator.SetFloat(HashRollDir, _dashDir);
                    animator.SetTrigger(HashRoll);
                }
                if (health != null) health.NotifyDodge();
                Sfx.Play(SfxId.Dash, 0.8f);
                OnDash?.Invoke(_dashDir);
            }
        }

        void HandleThrottle(float dt)
        {
            bool wantBoost = Input.BoostHeld && !_boostLocked && BoostEnergy > 0f;
            bool wantBrake = Input.BrakeHeld && !wantBoost;

            if (wantBoost)
            {
                BoostEnergy -= tuning.boostDrainPerSecond * dt;
                _boostRegenTimer = tuning.boostRegenDelay;
                if (BoostEnergy <= 0f) { BoostEnergy = 0f; _boostLocked = true; wantBoost = false; }
            }
            else
            {
                if (_boostRegenTimer > 0f) _boostRegenTimer -= dt;
                else BoostEnergy = Mathf.Min(tuning.boostEnergyMax, BoostEnergy + tuning.boostRegenPerSecond * dt);
                if (_boostLocked && BoostEnergy >= tuning.boostReactivateThreshold && !Input.BoostHeld) _boostLocked = false;
            }
            SetThrottle(wantBoost, wantBrake);
        }

        void SetThrottle(bool boost, bool brake)
        {
            if (boost && !IsBoosting) Sfx.Play(SfxId.Boost, 0.6f);
            bool changed = boost != IsBoosting;
            IsBoosting = boost;
            IsBraking = brake;
            if (rail != null) rail.throttle = boost ? Throttle.Boost : brake ? Throttle.Brake : Throttle.Cruise;
            if (changed) OnBoostChanged?.Invoke(boost);
        }

        public void RefillBoost(float amount)
        {
            BoostEnergy = Mathf.Min(tuning.boostEnergyMax, BoostEnergy + amount);
            if (BoostEnergy >= tuning.boostReactivateThreshold) _boostLocked = false;
        }

        /// <summary>Empuje al recibir daño, alejándose del punto de impacto.</summary>
        public void Knockback(Vector3 worldHitPoint)
        {
            Vector3 local = rail != null ? rail.transform.InverseTransformPoint(worldHitPoint) : worldHitPoint;
            Vector2 dir = _pos - new Vector2(local.x, local.y);
            if (dir.sqrMagnitude < 0.01f) dir = new Vector2(-_lastMoveDir, 0.3f);
            _velocity += dir.normalized * tuning.knockbackSpeed;
        }

        void UpdateBanking(float dt)
        {
            if (bankingPivot == null) return;
            float vx = _velocity.x / tuning.maxStrafeSpeed;
            float vy = _velocity.y / tuning.maxVerticalSpeed;
            if (_dashTimer > 0f) vx = Mathf.Clamp(vx, -1f, 1f);
            float targetRoll = -vx * tuning.maxBankAngle;
            float targetPitch = -vy * tuning.maxPitchAngle;
            float targetYaw = vx * tuning.maxYawAngle;
            _roll = Mathf.SmoothDampAngle(_roll, targetRoll, ref _rollVel, tuning.rotationSmoothTime, Mathf.Infinity, dt);
            _pitch = Mathf.SmoothDampAngle(_pitch, targetPitch, ref _pitchVel, tuning.rotationSmoothTime, Mathf.Infinity, dt);
            _yaw = Mathf.SmoothDampAngle(_yaw, targetYaw, ref _yawVel, tuning.rotationSmoothTime * 1.5f, Mathf.Infinity, dt);
            bankingPivot.localRotation = Quaternion.Euler(_pitch, _yaw, _roll);
        }

        void UpdateAnimator(Vector2 animInput, float dt)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetFloat(HashMoveX, animInput.x, 0.08f, dt);
            animator.SetFloat(HashMoveY, animInput.y, 0.08f, dt);
            animator.SetFloat(HashInputMag, animInput.magnitude);
            animator.SetBool(HashBoost, IsBoosting);
            animator.SetBool(HashBrake, IsBraking);
            animator.SetFloat(HashSpeed, rail != null ? rail.Speed01 : 0.5f);
        }

        /// <summary>Proyecta el puntero sobre el plano del raíl (z de la nave) y lo pasa a coordenadas locales.</summary>
        Vector2 PointerToRailLocal(Vector2 screen)
        {
            Ray ray = viewCamera.ScreenPointToRay(screen);
            Transform railT = rail != null ? rail.transform : transform.parent;
            var plane = new Plane(Vector3.back, railT != null ? railT.position : transform.position);
            if (!plane.Raycast(ray, out float enter)) return _pos;
            Vector3 world = ray.GetPoint(enter);
            Vector3 local = railT != null ? railT.InverseTransformPoint(world) : world;
            return new Vector2(
                Mathf.Clamp(local.x, -tuning.boundsHalfWidth, tuning.boundsHalfWidth),
                Mathf.Clamp(local.y, -tuning.boundsHalfHeight, tuning.boundsHalfHeight));
        }

        void OnDrawGizmosSelected()
        {
            if (tuning == null) return;
            Transform railT = rail != null ? rail.transform : transform.parent;
            if (railT == null) return;
            Gizmos.color = new Color(0f, 0.94f, 1f, 0.8f);
            Gizmos.matrix = railT.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(tuning.boundsHalfWidth * 2f, tuning.boundsHalfHeight * 2f, 0.1f));
            Gizmos.color = new Color(1f, 0.48f, 0f, 0.5f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3((tuning.boundsHalfWidth - tuning.edgeSoftZone) * 2f, (tuning.boundsHalfHeight - tuning.edgeSoftZone) * 2f, 0.1f));
        }
    }
}
