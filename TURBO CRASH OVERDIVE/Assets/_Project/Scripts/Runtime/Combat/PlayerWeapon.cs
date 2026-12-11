using UnityEngine;

namespace TurboCrash
{
    /// <summary>Láseres dobles alternos. La velocidad del raíl se suma al proyectil.</summary>
    public class PlayerWeapon : MonoBehaviour
    {
        public PlayerTuning tuning;
        public Projectile projectilePrefab;
        public Transform[] muzzles;
        public RailMover rail;

        public float RapidFireRemaining { get; private set; }
        bool _firing;
        float _cooldown;
        int _muzzleIndex;

        public void SetFiring(bool firing) => _firing = firing;

        public void ActivateRapidFire() => RapidFireRemaining = tuning.rapidFireDuration;

        void Update()
        {
            if (RapidFireRemaining > 0f) RapidFireRemaining -= Time.deltaTime;
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (!_firing || _cooldown > 0f || projectilePrefab == null || muzzles == null || muzzles.Length == 0) return;

            float rate = tuning.fireRate * (RapidFireRemaining > 0f ? tuning.rapidFireMultiplier : 1f);
            _cooldown += 1f / rate;
            if (_cooldown < 0f) _cooldown = 0f;

            Transform m = muzzles[_muzzleIndex % muzzles.Length];
            _muzzleIndex++;
            // Siempre recto hacia delante (convención Rail Shooter); el alabeo no desvía el disparo.
            Vector3 dir = Vector3.forward;
            var p = Instantiate(projectilePrefab, m.position, Quaternion.LookRotation(dir));
            float inherit = rail != null ? rail.CurrentSpeed : 0f;
            p.Launch(dir * (tuning.projectileSpeed + inherit), tuning.projectileLifetime, true);
            Sfx.Play(SfxId.Laser, 0.35f);
        }
    }
}
