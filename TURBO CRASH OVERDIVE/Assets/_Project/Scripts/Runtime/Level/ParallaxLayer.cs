using UnityEngine;

namespace TurboCrash
{
    /// <summary>
    /// Capa de parallax: el objeto acompaña al raíl con un factor (1 = pegado a la cámara,
    /// 0 = estático en el mundo). Capa 0 ≈ 0.98 (planetas), Capa 1 ≈ 0.8, Capa 2 ≈ 0.45.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [Range(0f, 1f)] public float followFactor = 0.9f;
        Vector3 _start;
        float _railStartZ;
        Transform _rail;

        void Start()
        {
            _start = transform.position;
            var gm = GameManager.Instance;
            if (gm != null && gm.rail != null) { _rail = gm.rail.transform; _railStartZ = _rail.position.z; }
        }

        void LateUpdate()
        {
            if (_rail == null) return;
            float dz = _rail.position.z - _railStartZ;
            transform.position = _start + Vector3.forward * (dz * followFactor);
        }
    }
}
