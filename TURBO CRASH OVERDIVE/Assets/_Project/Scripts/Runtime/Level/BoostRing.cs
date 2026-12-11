using UnityEngine;

namespace TurboCrash
{
    /// <summary>Anillo Estelar: trigger que da un impulso de velocidad y recarga turbo.</summary>
    public class BoostRing : MonoBehaviour
    {
        public float speedBurst = 25f;
        public float boostRefill = 35f;
        public int scoreValue = 50;
        public Transform visual;
        public float spinSpeed = 45f;

        bool _used;
        float _flash;
        Vector3 _baseScale;

        void Start()
        {
            if (visual == null) visual = transform;
            _baseScale = visual.localScale;
        }

        void Update()
        {
            visual.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
            if (_flash > 0f)
            {
                _flash -= Time.deltaTime;
                visual.localScale = _baseScale * (1f + (1f - Mathf.Clamp01(_flash / 0.3f)) * 0.35f);
                if (_flash <= 0f) visual.gameObject.SetActive(false);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (_used) return;
            var ship = other.GetComponentInParent<PlayerShipController>();
            if (ship == null) return;
            _used = true;
            _flash = 0.3f;
            if (ship.rail != null) ship.rail.AddSpeedBurst(speedBurst);
            ship.RefillBoost(boostRefill);
            var gm = GameManager.Instance;
            gm?.AddScore(scoreValue);
            gm?.ShowMessage("¡IMPULSO ESTELAR!", 0.8f);
            CameraFeedback.Kick(0.6f);
            Sfx.Play(SfxId.Boost, 0.9f, 1.3f);
        }
    }
}
