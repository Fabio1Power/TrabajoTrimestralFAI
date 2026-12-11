using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Zona de daño (Hazard): al entrar el jugador en contacto (OnTriggerEnter, el collider de la
    /// nave es un trigger cinemático) le aplica daño. Opcionalmente se autodestruye (kamikaze, misil).
    /// </summary>
    public class ContactDamage : MonoBehaviour
    {
        public int damage = 1;
        public bool destroySelfOnContact = false;
        [Tooltip("Repetir daño mientras el jugador siga dentro (p. ej. barrera láser).")]
        public bool continuous = false;
        public float continuousInterval = 0.5f;

        float _nextTick;

        void OnTriggerEnter(Collider other) => TryHit(other);

        void OnTriggerStay(Collider other)
        {
            if (continuous && Time.time >= _nextTick) TryHit(other);
        }

        void TryHit(Collider other)
        {
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;
            _nextTick = Time.time + continuousInterval;
            Vector3 point = other.ClosestPoint(transform.position);
            bool applied = health.TakeDamage(new DamageInfo(damage, point, gameObject, false));
            if (destroySelfOnContact && (applied || !continuous))
            {
                var d = GetComponentInParent<Destructible>();
                if (d != null) d.Kill(false);
                else Destroy(gameObject);
            }
        }
    }
}
