using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Nave de la Mafia: al acercarse el jugador se coloca delante de él (relativa al raíl),
    /// se mueve en un patrón sinusoidal y dispara misiles teledirigidos y ráfagas de láser.
    /// Tras un tiempo escapa hacia delante.
    /// </summary>
    [RequireComponent(typeof(Destructible))]
    public class MafiaShip : MonoBehaviour
    {
        enum State { Waiting, Engaging, Escaping }

        public float activationDistance = 140f;
        [Tooltip("Distancia que mantiene delante del jugador.")] public float holdDistance = 38f;
        public float engageDuration = 14f;
        public Vector2 swayAmplitude = new Vector2(7f, 3f);
        public Vector2 swayFrequency = new Vector2(0.35f, 0.6f);
        public float followSmoothTime = 0.6f;

        [Header("Ataque")]
        public HomingMissile missilePrefab;
        public Projectile laserPrefab;
        public Transform[] muzzles;
        public float missileInterval = 2.6f;
        public float laserBurstInterval = 1.7f;
        public int laserBurstCount = 3;
        public float laserSpeed = 45f;

        State _state = State.Waiting;
        float _engageTime, _missileTimer, _laserTimer;
        Vector3 _vel;
        Vector3 _localOffset;   // posición relativa al raíl (se suaviza en espacio del raíl, sin retraso por la velocidad de avance)
        float _phase;

        void Start()
        {
            _phase = Random.value * 6f;
            _missileTimer = missileInterval * 0.6f;
            _laserTimer = laserBurstInterval;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            var player = EnemyUtil.PlayerTransform;
            if (player == null || gm == null || gm.rail == null) return;
            float dt = Time.deltaTime;
            Transform rail = gm.rail.transform;

            switch (_state)
            {
                case State.Waiting:
                    if (EnemyUtil.DistanceAhead(transform.position) < activationDistance && EnemyUtil.PlayerAlive)
                    {
                        _state = State.Engaging;
                        _localOffset = transform.position - rail.position;
                        gm.ShowMessage("¡LA MAFIA TE PERSIGUE!", 1.6f);
                    }
                    break;

                case State.Engaging:
                    _engageTime += dt;
                    float t = _engageTime + _phase;
                    Vector3 goalLocal = new Vector3(
                        Mathf.Sin(t * swayFrequency.x * Mathf.PI * 2f) * swayAmplitude.x,
                        2f + Mathf.Sin(t * swayFrequency.y * Mathf.PI * 2f) * swayAmplitude.y,
                        holdDistance);
                    _localOffset = Vector3.SmoothDamp(_localOffset, goalLocal, ref _vel, followSmoothTime);
                    transform.position = rail.position + _localOffset;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(player.position - transform.position), dt * 4f);

                    if (EnemyUtil.PlayerAlive) Attack(player, dt);
                    if (_engageTime > engageDuration) { _state = State.Escaping; gm.ShowMessage("La Mafia huye...", 1.2f); }
                    break;

                case State.Escaping:
                    transform.position += new Vector3(0f, 12f, gm.rail.CurrentSpeed + 35f) * dt;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.forward + Vector3.up * 0.3f), dt * 2f);
                    if (EnemyUtil.DistanceAhead(transform.position) > 400f) Destroy(gameObject);
                    break;
            }
        }

        void Attack(Transform player, float dt)
        {
            _missileTimer -= dt;
            _laserTimer -= dt;
            if (_missileTimer <= 0f && missilePrefab != null)
            {
                _missileTimer = missileInterval;
                Vector3 p = MuzzlePos(0);
                var m = Instantiate(missilePrefab, p, Quaternion.LookRotation(player.position - p));
                m.Init(player);
            }
            if (_laserTimer <= 0f && laserPrefab != null)
            {
                _laserTimer = laserBurstInterval;
                StartCoroutine(Burst(player));
            }
        }

        System.Collections.IEnumerator Burst(Transform player)
        {
            for (int i = 0; i < laserBurstCount; i++)
            {
                if (player == null || !EnemyUtil.PlayerAlive) yield break;
                Vector3 p = MuzzlePos(i + 1);
                // Apunta a donde estará el jugador (predicción simple).
                var gm = GameManager.Instance;
                Vector3 target = player.position + Vector3.forward * (gm != null && gm.rail != null ? gm.rail.CurrentSpeed * 0.4f : 0f);
                Vector3 dir = (target - p).normalized;
                var proj = Instantiate(laserPrefab, p, Quaternion.LookRotation(dir));
                proj.Launch(dir * laserSpeed, 4f, false);
                Sfx.Play(SfxId.EnemyLaser, 0.35f);
                yield return new WaitForSeconds(0.12f);
            }
        }

        Vector3 MuzzlePos(int i)
        {
            if (muzzles == null || muzzles.Length == 0) return transform.position + transform.forward * 2f;
            return muzzles[i % muzzles.Length].position;
        }
    }
}
