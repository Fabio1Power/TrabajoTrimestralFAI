using UnityEngine;

namespace TurboCrash
{
    /// <summary>Utilidades para que los enemigos se "despierten" al acercarse el jugador.</summary>
    public static class EnemyUtil
    {
        public static Transform PlayerTransform
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.player != null ? gm.player.transform : null;
            }
        }

        public static bool PlayerAlive
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.IsPlaying && gm.player != null && (gm.player.health == null || !gm.player.health.IsDead);
            }
        }

        /// <summary>Distancia en Z desde el jugador (positiva = el objeto está delante).</summary>
        public static float DistanceAhead(Vector3 pos)
        {
            var p = PlayerTransform;
            return p == null ? float.MaxValue : pos.z - p.position.z;
        }
    }
}
