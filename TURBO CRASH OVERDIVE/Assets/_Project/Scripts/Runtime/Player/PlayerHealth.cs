using System;
using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Vida, escudo e invulnerabilidad de la nave.
    /// GRACIA DE ESQUIVA ("coyote dodge"): el daño no se aplica en el mismo frame, sino tras
    /// tuning.dodgeGraceWindow segundos. Si en ese intervalo el jugador inicia un tonel,
    /// el golpe se anula y cuenta como "esquiva perfecta". Es el equivalente al Coyote Time
    /// de un plataformas: perdona las reacciones que llegan unos milisegundos tarde.
    /// </summary>
    [RequireComponent(typeof(PlayerShipController))]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public PlayerTuning tuning;
        [Tooltip("Renderers que parpadean durante la invulnerabilidad.")]
        public Renderer[] blinkRenderers;
        [Tooltip("Burbuja visual del escudo (se activa con el power-up).")]
        public GameObject shieldVisual;
        public GameObject explosionPrefab;

        public int Health { get; private set; }
        public int Shield { get; private set; }
        public bool IsDead { get; private set; }
        public float InvulnerableRemaining { get; private set; }
        public bool HasPendingHit => _pendingTimer > 0f;

        public event Action<DamageInfo> OnDamaged;
        public event Action OnShieldHit;
        public event Action OnDied;
        public event Action OnHealthChanged;

        static readonly int HashHit = Animator.StringToHash("Hit");
        static readonly int HashDead = Animator.StringToHash("Dead");

        PlayerShipController _ship;
        DamageInfo _pending;
        float _pendingTimer;
        float _blinkClock;

        void Awake()
        {
            _ship = GetComponent<PlayerShipController>();
            Health = tuning.maxHealth;
            if (shieldVisual != null) shieldVisual.SetActive(false);
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead) return false;
            var gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Playing) return false;
            if (_ship.IsDashing || InvulnerableRemaining > 0f || _pendingTimer > 0f) return false;

            if (tuning.dodgeGraceWindow <= 0f) { Apply(info); return true; }
            _pending = info;
            _pendingTimer = tuning.dodgeGraceWindow;
            return true;
        }

        /// <summary>Llamado al iniciar un tonel: si hay un impacto pendiente, se anula.</summary>
        public void NotifyDodge()
        {
            if (_pendingTimer > 0f)
            {
                _pendingTimer = 0f;
                GameManager.Instance?.RegisterPerfectDodge();
                Sfx.Play(SfxId.Shield, 0.6f, 1.4f);
            }
        }

        void Update()
        {
            if (_pendingTimer > 0f)
            {
                _pendingTimer -= Time.unscaledDeltaTime;
                if (_pendingTimer <= 0f && !_ship.IsDashing) Apply(_pending);
            }

            if (InvulnerableRemaining > 0f)
            {
                InvulnerableRemaining -= Time.deltaTime;
                _blinkClock += Time.deltaTime * tuning.blinkFrequency;
                bool visible = InvulnerableRemaining <= 0f || Mathf.Repeat(_blinkClock, 1f) > 0.35f;
                SetRenderersVisible(visible);
            }
        }

        void Apply(DamageInfo info)
        {
            if (IsDead) return;
            var gm = GameManager.Instance;

            if (Shield > 0)
            {
                Shield--;
                if (shieldVisual != null && Shield == 0) shieldVisual.SetActive(false);
                InvulnerableRemaining = tuning.postHitInvulnerability * 0.5f;
                Sfx.Play(SfxId.Shield);
                OnShieldHit?.Invoke();
                OnHealthChanged?.Invoke();
                gm?.HitStop(tuning.hitStopOnDamage * 0.5f);
                return;
            }

            Health = Mathf.Max(0, Health - info.Amount);
            if (gm != null) gm.DamageTaken += info.Amount;
            InvulnerableRemaining = tuning.postHitInvulnerability;
            _blinkClock = 0f;
            _ship.Knockback(info.Point);
            if (_ship.animator != null) _ship.animator.SetTrigger(HashHit);
            Sfx.Play(SfxId.Hit);
            OnDamaged?.Invoke(info);
            OnHealthChanged?.Invoke();

            if (Health <= 0) Die();
            else gm?.HitStop(tuning.hitStopOnDamage);
        }

        void Die()
        {
            IsDead = true;
            InvulnerableRemaining = 0f;
            SetRenderersVisible(true);
            if (_ship.animator != null) _ship.animator.SetBool(HashDead, true);
            if (explosionPrefab != null) Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Sfx.Play(SfxId.Explosion, 1f, 0.8f);
            OnDied?.Invoke();
            GameManager.Instance?.OnPlayerDied();
        }

        public void Heal(int amount)
        {
            if (IsDead) return;
            Health = Mathf.Min(tuning.maxHealth, Health + amount);
            OnHealthChanged?.Invoke();
        }

        public void AddShield(int charges)
        {
            if (IsDead) return;
            Shield = Mathf.Min(3, Shield + charges);
            if (shieldVisual != null) shieldVisual.SetActive(true);
            OnHealthChanged?.Invoke();
        }

        void SetRenderersVisible(bool v)
        {
            if (blinkRenderers == null) return;
            foreach (var r in blinkRenderers) if (r != null) r.enabled = v;
        }
    }
}
