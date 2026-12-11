using UnityEngine;

namespace TurboCrash
{
    public enum PickupType { Coin, Star, ShieldPowerUp, RepairPowerUp, RapidFirePowerUp }

    /// <summary>
    /// Coleccionable (trigger). Gira, flota y es atraído por la nave cuando está cerca
    /// (imán: hace que recoger sea agradable a alta velocidad).
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        public PickupType type = PickupType.Coin;
        public int scoreValue = 100;
        public float spinSpeed = 120f;
        public float bobAmplitude = 0.35f;
        public float bobFrequency = 1.2f;
        [Tooltip("Radio del imán (m). 0 = sin imán.")] public float magnetRadius = 6f;
        public float magnetSpeed = 60f;
        public Transform visual;
        public GameObject collectFxPrefab;

        Vector3 _basePos;
        float _seed;
        bool _attracted;

        void Start()
        {
            if (visual == null) visual = transform;
            _basePos = visual.localPosition;
            _seed = Random.value * 10f;
        }

        void Update()
        {
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
            visual.localPosition = _basePos + Vector3.up * (Mathf.Sin((Time.time + _seed) * bobFrequency * Mathf.PI * 2f) * bobAmplitude);

            var player = EnemyUtil.PlayerTransform;
            if (player == null || magnetRadius <= 0f || !EnemyUtil.PlayerAlive) return;
            Vector3 to = player.position - transform.position;
            if (_attracted || to.sqrMagnitude < magnetRadius * magnetRadius)
            {
                _attracted = true;
                var gm = GameManager.Instance;
                float railSpeed = gm != null && gm.rail != null ? gm.rail.CurrentSpeed : 0f;
                transform.position += Vector3.forward * (railSpeed * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, player.position, magnetSpeed * Time.deltaTime);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var ship = other.GetComponentInParent<PlayerShipController>();
            if (ship == null || (ship.health != null && ship.health.IsDead)) return;
            Collect(ship);
        }

        void Collect(PlayerShipController ship)
        {
            var gm = GameManager.Instance;
            gm?.AddScore(scoreValue);
            switch (type)
            {
                case PickupType.Coin:
                    gm?.AddCoin();
                    Sfx.Play(SfxId.Pickup, 0.7f);
                    break;
                case PickupType.Star:
                    Sfx.Play(SfxId.Pickup, 0.4f, 1.3f);
                    break;
                case PickupType.ShieldPowerUp:
                    ship.health?.AddShield(1);
                    gm?.ShowMessage("ESCUDO ACTIVADO", 1.2f);
                    Sfx.Play(SfxId.PowerUp);
                    break;
                case PickupType.RepairPowerUp:
                    ship.health?.Heal(2);
                    ship.RefillBoost(100f);
                    gm?.ShowMessage("REPARACIÓN +2", 1.2f);
                    Sfx.Play(SfxId.PowerUp);
                    break;
                case PickupType.RapidFirePowerUp:
                    ship.weapon?.ActivateRapidFire();
                    gm?.ShowMessage("DISPARO RÁPIDO", 1.2f);
                    Sfx.Play(SfxId.PowerUp);
                    break;
            }
            if (collectFxPrefab != null) Instantiate(collectFxPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
