using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Mini Alien Kamikaze: flota en reposo, al detectar al jugador parpadea en rojo
    /// (aviso, según la guía de color del GDD) y se lanza contra él con giro limitado.
    /// </summary>
    [RequireComponent(typeof(Destructible))]
    public class KamikazeAlien : MonoBehaviour
    {
        enum State { Dormant, Warning, Charging }

        public float activationDistance = 85f;
        public float warningTime = 0.7f;
        public float chargeSpeed = 26f;
        [Tooltip("Grados/segundo de giro mientras persigue.")] public float turnRate = 95f;
        public Renderer warningLight;
        public Light warningPointLight;
        public Transform model;

        State _state = State.Dormant;
        float _timer;
        Vector3 _origin;
        float _seed;

        void Start()
        {
            _origin = transform.position;
            _seed = Random.value * 10f;
            SetWarning(false);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var player = EnemyUtil.PlayerTransform;
            float ahead = EnemyUtil.DistanceAhead(transform.position);

            switch (_state)
            {
                case State.Dormant:
                    transform.position = _origin + new Vector3(Mathf.Sin(Time.time * 1.3f + _seed) * 0.6f, Mathf.Sin(Time.time * 2.1f + _seed) * 0.5f, 0f);
                    if (player != null) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(player.position - transform.position), dt * 3f);
                    if (ahead < activationDistance && ahead > 0f && EnemyUtil.PlayerAlive)
                    {
                        _state = State.Warning;
                        _timer = warningTime;
                    }
                    break;

                case State.Warning:
                    _timer -= dt;
                    SetWarning(Mathf.Repeat(Time.time * 10f, 1f) > 0.5f);
                    if (model != null) model.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 40f) * 0.05f);
                    if (player != null) transform.rotation = Quaternion.LookRotation(player.position - transform.position);
                    if (_timer <= 0f) { _state = State.Charging; SetWarning(true); }
                    break;

                case State.Charging:
                    if (player != null && ahead > 1f)
                    {
                        Quaternion want = Quaternion.LookRotation(player.position - transform.position);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnRate * dt);
                    }
                    transform.position += transform.forward * (chargeSpeed * dt);
                    if (model != null) model.Rotate(0f, 0f, 540f * dt, Space.Self);
                    if (ahead < -15f) GetComponent<Destructible>().Kill(false);
                    break;
            }
        }

        void SetWarning(bool on)
        {
            if (warningLight != null) warningLight.enabled = on;
            if (warningPointLight != null) warningPointLight.enabled = on;
        }
    }
}
