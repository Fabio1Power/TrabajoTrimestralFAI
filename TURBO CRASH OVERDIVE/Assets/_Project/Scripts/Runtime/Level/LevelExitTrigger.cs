using UnityEngine;

namespace TurboCrash
{
    /// <summary>Aro de Meta: trigger de cambio de nivel.</summary>
    public class LevelExitTrigger : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerShipController>() == null) return;
            Sfx.Play(SfxId.Victory);
            GameManager.Instance?.CompleteLevel();
        }
    }
}
