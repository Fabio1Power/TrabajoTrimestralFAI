using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Punto de mira de la cámara: va por delante de la nave y se desplaza ligeramente hacia
    /// donde se mueve (look-ahead), para que el jugador vea lo que viene.
    /// </summary>
    public class CameraLookTarget : MonoBehaviour
    {
        public PlayerShipController player;
        [Tooltip("Distancia por delante de la nave (m).")] public float aheadDistance = 14f;
        [Tooltip("Cuánto sigue la cámara la posición lateral de la nave (0-1).")] [Range(0f, 1f)] public float followLateral = 0.55f;
        [Tooltip("Desplazamiento extra según la velocidad lateral (s).")] public float velocityLead = 0.12f;
        public float smoothTime = 0.15f;

        Vector3 _vel;

        void LateUpdate()
        {
            if (player == null || player.rail == null) return;
            Vector2 p = player.LocalPosition * followLateral + player.Velocity * velocityLead;
            Vector3 local = new Vector3(p.x, p.y, aheadDistance);
            Vector3 goal = player.rail.transform.TransformPoint(local);
            // Z se fija sin suavizado (el raíl avanza muy rápido), X/Y con SmoothDamp.
            Vector3 cur = transform.position;
            cur.z = goal.z;
            transform.position = Vector3.SmoothDamp(cur, goal, ref _vel, smoothTime);
        }
    }
}
