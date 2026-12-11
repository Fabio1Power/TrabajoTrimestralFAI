using UnityEngine;

namespace TurboCrash
{
    /// <summary>Trigger que muestra un mensaje en el HUD (tutorial / avisos de sección).</summary>
    public class HudMessageTrigger : MonoBehaviour
    {
        [TextArea] public string message = "Mensaje";
        public float duration = 2.5f;
        public bool oneShot = true;
        bool _done;

        void OnTriggerEnter(Collider other)
        {
            if (_done && oneShot) return;
            if (other.GetComponentInParent<PlayerShipController>() == null) return;
            _done = true;
            GameManager.Instance?.ShowMessage(message, duration);
        }
    }
}
