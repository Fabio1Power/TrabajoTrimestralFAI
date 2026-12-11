using UnityEngine;

namespace TurboCrash
{
    /// <summary>Deriva lenta en una dirección (meteoritos, chatarra).</summary>
    public class Drifter : MonoBehaviour
    {
        public Vector3 velocity;
        void Update() => transform.position += velocity * Time.deltaTime;
    }
}
