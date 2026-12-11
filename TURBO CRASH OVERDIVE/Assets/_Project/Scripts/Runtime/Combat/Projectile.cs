using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Proyectil rápido con detección por SphereCast entre la posición anterior y la actual
    /// (evita el "tunneling" a alta velocidad). Qué puede golpear lo decide la matriz de
    /// colisiones de su capa (GameLayers.CollisionMaskFor).
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public int damage = 1;
        public float radius = 0.3f;
        public GameObject impactPrefab;

        Vector3 _velocity;
        float _life;
        bool _fromPlayer;
        int _mask;

        public void Launch(Vector3 velocity, float lifetime, bool fromPlayer)
        {
            _velocity = velocity;
            _life = lifetime;
            _fromPlayer = fromPlayer;
            _mask = GameLayers.CollisionMaskFor(gameObject.layer);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 step = _velocity * dt;
            float dist = step.magnitude;
            if (dist > 0f && Physics.SphereCast(transform.position, radius, step / dist, out RaycastHit hit, dist, _mask, QueryTriggerInteraction.Collide))
            {
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    // Los proyectiles del jugador no dañan al jugador y viceversa (matriz de capas).
                    target.TakeDamage(new DamageInfo(damage, hit.point, gameObject, _fromPlayer));
                }
                if (target != null || !hit.collider.isTrigger)
                {
                    if (impactPrefab != null) Instantiate(impactPrefab, hit.point, Quaternion.LookRotation(-step));
                    Destroy(gameObject);
                    return;
                }
            }
            transform.position += step;
            _life -= dt;
            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
