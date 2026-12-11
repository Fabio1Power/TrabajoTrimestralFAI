using UnityEngine;

namespace TurboCrash
{
    /// <summary>Autodestrucción temporizada (FX).</summary>
    public class AutoDestroy : MonoBehaviour
    {
        public float lifetime = 2f;
        void Start() => Destroy(gameObject, lifetime);
    }
}
