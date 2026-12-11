using UnityEngine;

namespace TurboCrash
{
    /// <summary>Misil teledirigido de la Mafia: giro limitado, se puede derribar.</summary>
    [RequireComponent(typeof(Destructible))]
    public class HomingMissile : MonoBehaviour
    {
        public float speed = 32f;
        [Tooltip("Grados por segundo.")] public float turnRate = 70f;
        public float lifetime = 6f;
        [Tooltip("Deja de perseguir si el jugador lo ha sobrepasado.")] public float giveUpBehind = 2f;

        Transform _target;
        float _life;

        void Awake() => _life = lifetime;

        public void Init(Transform target)
        {
            _target = target;
            _life = lifetime;
            Sfx.Play(SfxId.Missile, 0.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_target != null && _target.position.z < transform.position.z - giveUpBehind)
            {
                Vector3 desired = (_target.position - transform.position).normalized;
                Quaternion want = Quaternion.LookRotation(desired);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnRate * dt);
            }
            transform.position += transform.forward * (speed * dt);
            _life -= dt;
            if (_life <= 0f) GetComponent<Destructible>().Kill(false);
        }
    }
}
