using UnityEngine;

namespace TurboCrash
{
    public enum Throttle { Cruise, Boost, Brake, Stop }

    /// <summary>
    /// Raíl del Rail Shooter: avanza en +Z de forma automática. La nave del jugador es hija
    /// de este objeto y sólo se mueve en el plano XY local (ver PlayerShipController).
    /// La velocidad cambia con aceleración/deceleración limitadas para que el turbo y el
    /// freno se sientan progresivos, nunca instantáneos.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class RailMover : MonoBehaviour
    {
        public PlayerTuning tuning;
        public Throttle throttle = Throttle.Cruise;

        public float CurrentSpeed { get; private set; }
        public float Distance { get; private set; }
        public float TargetSpeed { get; private set; }
        /// <summary>0 = freno, 0.5 = crucero, 1 = turbo (para FOV, HUD y animación).</summary>
        public float Speed01 => tuning == null ? 0.5f :
            CurrentSpeed <= tuning.cruiseSpeed
                ? Mathf.InverseLerp(tuning.brakeSpeed, tuning.cruiseSpeed, CurrentSpeed) * 0.5f
                : 0.5f + Mathf.InverseLerp(tuning.cruiseSpeed, tuning.boostSpeed, CurrentSpeed) * 0.5f;

        Vector3 _start;
        float _burst;

        void Awake()
        {
            _start = transform.position;
        }

        /// <summary>Impulso extra temporal (anillos estelares). Decae con forwardDeceleration.</summary>
        public void AddSpeedBurst(float extra)
        {
            _burst = Mathf.Max(_burst, extra);
            CurrentSpeed += extra * 0.6f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.IsPlaying;
            bool victory = gm != null && gm.State == GameState.Victory;
            bool dead = gm != null && gm.State == GameState.GameOver;
            bool intro = gm != null && gm.State == GameState.Intro;

            if (intro) { TargetSpeed = 0f; return; }

            Throttle t = dead ? Throttle.Stop : victory ? Throttle.Boost : (playing ? throttle : Throttle.Cruise);
            switch (t)
            {
                case Throttle.Boost: TargetSpeed = tuning.boostSpeed; break;
                case Throttle.Brake: TargetSpeed = tuning.brakeSpeed; break;
                case Throttle.Stop: TargetSpeed = 0f; break;
                default: TargetSpeed = tuning.cruiseSpeed; break;
            }

            _burst = Mathf.MoveTowards(_burst, 0f, tuning.forwardDeceleration * 0.5f * Time.deltaTime);
            float target = TargetSpeed + _burst;
            float rate = target > CurrentSpeed ? tuning.forwardAcceleration : tuning.forwardDeceleration;
            if (dead) rate *= 1.5f;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, target, rate * Time.deltaTime);

            transform.position += Vector3.forward * (CurrentSpeed * Time.deltaTime);
            Distance = transform.position.z - _start.z;
        }
    }
}
