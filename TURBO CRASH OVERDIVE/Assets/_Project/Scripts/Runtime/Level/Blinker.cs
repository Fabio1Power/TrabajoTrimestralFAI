using UnityEngine;

namespace TurboCrash
{
    /// <summary>Parpadeo de balizas / carteles holográficos "rotos".</summary>
    public class Blinker : MonoBehaviour
    {
        public Renderer target;
        public float frequency = 2f;
        [Range(0f, 1f)] public float duty = 0.5f;
        public float phase;
        [Tooltip("Si es > 0, parpadeo irregular (cartel averiado).")] public float glitchiness;

        void Awake() { if (target == null) target = GetComponent<Renderer>(); }

        void Update()
        {
            if (target == null) return;
            float t = Time.time * frequency + phase;
            bool on = Mathf.Repeat(t, 1f) < duty;
            if (glitchiness > 0f && Mathf.PerlinNoise(t * 3f, phase) < glitchiness) on = !on;
            target.enabled = on;
        }
    }
}
