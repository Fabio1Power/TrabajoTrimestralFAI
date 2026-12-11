using UnityEngine;

namespace TurboCrash
{
    public struct DamageInfo
    {
        public int Amount;
        public Vector3 Point;
        public GameObject Source;
        public bool FromPlayer;

        public DamageInfo(int amount, Vector3 point, GameObject source, bool fromPlayer)
        {
            Amount = amount; Point = point; Source = source; FromPlayer = fromPlayer;
        }
    }

    public interface IDamageable
    {
        /// <summary>Devuelve true si el impacto se ha aplicado (no era invulnerable).</summary>
        bool TakeDamage(DamageInfo info);
    }
}
