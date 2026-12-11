using System;
using System.Collections;
using UnityEngine;

namespace TurboCrash
{
    /// <summary>Vida genérica para enemigos, meteoritos y misiles. Sólo recibe daño del jugador.</summary>
    public class Destructible : MonoBehaviour, IDamageable
    {
        public int maxHealth = 3;
        public int scoreValue = 100;
        public GameObject explosionPrefab;
        public float explosionScale = 1f;
        [Tooltip("Objeto que suelta al ser destruido (p. ej. moneda).")]
        public GameObject dropPrefab;
        [Range(0f, 1f)] public float dropChance = 0f;
        [Tooltip("Transform que da un 'punch' de escala al recibir impacto.")]
        public Transform punchTarget;

        public int Health { get; private set; }
        public bool IsDead { get; private set; }
        public event Action OnDeath;

        Vector3 _baseScale;
        Coroutine _punch;

        void Awake()
        {
            Health = maxHealth;
            if (punchTarget == null) punchTarget = transform;
            _baseScale = punchTarget.localScale;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || !info.FromPlayer) return false;
            Health -= info.Amount;
            if (_punch != null) StopCoroutine(_punch);
            _punch = StartCoroutine(Punch());
            Sfx.Play(SfxId.Hit, 0.25f, 1.6f);
            if (Health <= 0) Kill(true);
            return true;
        }

        public void Kill(bool byPlayer)
        {
            if (IsDead) return;
            IsDead = true;
            if (explosionPrefab != null)
            {
                var fx = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                fx.transform.localScale *= explosionScale;
            }
            Sfx.Play(SfxId.Explosion, 0.7f, UnityEngine.Random.Range(0.9f, 1.2f));
            var gm = GameManager.Instance;
            if (byPlayer && gm != null)
            {
                gm.RegisterKill(scoreValue);
                var player = gm.player;
                if (player != null && player.tuning != null) gm.HitStop(player.tuning.hitStopOnKill);
                CameraFeedback.Shake(player != null ? player.tuning.shakeOnKill : 0.25f);
            }
            if (byPlayer && dropPrefab != null && UnityEngine.Random.value <= dropChance)
                Instantiate(dropPrefab, transform.position, Quaternion.identity);
            OnDeath?.Invoke();
            Destroy(gameObject);
        }

        IEnumerator Punch()
        {
            float t = 0f;
            while (t < 0.12f)
            {
                t += Time.deltaTime;
                float k = 1f + Mathf.Sin(t / 0.12f * Mathf.PI) * 0.18f;
                punchTarget.localScale = _baseScale * k;
                yield return null;
            }
            punchTarget.localScale = _baseScale;
            _punch = null;
        }
    }
}
