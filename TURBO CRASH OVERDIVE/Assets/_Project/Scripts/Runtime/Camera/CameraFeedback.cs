using Unity.Cinemachine;
using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Feedback de cámara sobre la CinemachineCamera del nivel:
    ///  - FOV dinámico: se abre con el turbo y se cierra al frenar (sensación de velocidad).
    ///  - Temblor (Impulse) al recibir daño, destruir enemigos o esquivar.
    /// La configuración de seguimiento (Follow + damping), Dead Zone (Rotation Composer) y
    /// anti-oclusión (Deoccluder) está en los componentes de Cinemachine del mismo objeto.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class CameraFeedback : MonoBehaviour
    {
        static CameraFeedback _instance;

        public PlayerShipController player;
        public CinemachineImpulseSource impulseSource;

        CinemachineCamera _cam;
        float _fovKick;

        void Awake()
        {
            _instance = this;
            _cam = GetComponent<CinemachineCamera>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        void Start()
        {
            if (player == null) return;
            if (player.health != null)
            {
                player.health.OnDamaged += _ => Shake(player.tuning.shakeOnHit);
                player.health.OnShieldHit += () => Shake(player.tuning.shakeOnHit * 0.5f);
                player.health.OnDied += () => Shake(player.tuning.shakeOnHit * 1.6f);
            }
            player.OnDash += _ => Shake(player.tuning.shakeOnDash);
            player.OnBoostChanged += on => { if (on) _fovKick += 4f; };
        }

        void LateUpdate()
        {
            if (player == null || player.tuning == null) return;
            var t = player.tuning;
            float target = player.IsBoosting ? t.boostFov : player.IsBraking ? t.brakeFov : t.baseFov;
            _fovKick = Mathf.MoveTowards(_fovKick, 0f, 12f * Time.unscaledDeltaTime);
            var lens = _cam.Lens;
            lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, target + _fovKick, 1f - Mathf.Exp(-t.fovLerpSpeed * Time.unscaledDeltaTime));
            _cam.Lens = lens;
        }

        /// <summary>Temblor de cámara (CinemachineImpulseSource → CinemachineImpulseListener).</summary>
        public static void Shake(float force)
        {
            if (_instance == null || _instance.impulseSource == null || force <= 0f) return;
            Vector3 v = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f).normalized * force;
            _instance.impulseSource.GenerateImpulseWithVelocity(v);
        }

        /// <summary>Golpe de FOV (anillos de impulso).</summary>
        public static void Kick(float amount)
        {
            if (_instance != null) _instance._fovKick += amount * 10f;
        }
    }
}
