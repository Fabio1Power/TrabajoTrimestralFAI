using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Capas físicas del proyecto y matriz de colisiones.
    /// La misma tabla la usa el editor (Turbo Crash > Configurar capas) para escribir
    /// ProjectSettings/DynamicsManager.asset y el GameManager la vuelve a aplicar al arrancar.
    /// </summary>
    public static class GameLayers
    {
        public const int Default = 0;
        public const int Player = 8;
        public const int PlayerProjectile = 9;
        public const int Enemy = 10;
        public const int EnemyProjectile = 11;
        public const int Hazard = 12;
        public const int Pickup = 13;
        public const int Trigger = 14;
        public const int Environment = 15;
        public const int Background = 16;

        public static readonly (int index, string name)[] Definitions =
        {
            (Player, "Player"),
            (PlayerProjectile, "PlayerProjectile"),
            (Enemy, "Enemy"),
            (EnemyProjectile, "EnemyProjectile"),
            (Hazard, "Hazard"),
            (Pickup, "Pickup"),
            (Trigger, "Trigger"),
            (Environment, "Environment"),
            (Background, "Background"),
        };

        /// <summary>Pares de capas que SÍ colisionan. Todo lo demás (entre capas del juego) se ignora.</summary>
        static readonly (int a, int b)[] CollidingPairs =
        {
            (Default, Default),
            (Player, Enemy),
            (Player, EnemyProjectile),
            (Player, Hazard),
            (Player, Pickup),
            (Player, Trigger),
            (Player, Environment),
            (PlayerProjectile, Enemy),
            (PlayerProjectile, EnemyProjectile),
            (PlayerProjectile, Hazard),
            (PlayerProjectile, Environment),
            (EnemyProjectile, Environment),
        };

        public static bool ShouldCollide(int a, int b)
        {
            foreach (var p in CollidingPairs)
                if ((p.a == a && p.b == b) || (p.a == b && p.b == a)) return true;
            return false;
        }

        static bool IsGameLayer(int layer)
        {
            if (layer == Default) return true;
            foreach (var d in Definitions) if (d.index == layer) return true;
            return false;
        }

        /// <summary>Aplica la matriz en tiempo de ejecución (Physics.IgnoreLayerCollision).</summary>
        public static void ApplyCollisionMatrix()
        {
            for (int a = 0; a < 32; a++)
            for (int b = a; b < 32; b++)
            {
                if (!IsGameLayer(a) || !IsGameLayer(b)) continue;
                Physics.IgnoreLayerCollision(a, b, !ShouldCollide(a, b));
            }
        }

        /// <summary>Máscara de capas con las que colisiona "layer" según la matriz.</summary>
        public static int CollisionMaskFor(int layer)
        {
            int mask = 0;
            for (int i = 0; i < 32; i++)
                if (IsGameLayer(i) && ShouldCollide(layer, i)) mask |= 1 << i;
            return mask;
        }

        public static int Mask(params int[] layers)
        {
            int m = 0;
            foreach (var l in layers) m |= 1 << l;
            return m;
        }
    }

    public static class GameTags
    {
        public const string Player = "Player";
    }
}
