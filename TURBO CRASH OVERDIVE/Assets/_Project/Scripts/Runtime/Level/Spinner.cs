using UnityEngine;

namespace TurboCrash
{
    /// <summary>Rotación constante (planetas, meteoritos, satélites, monedas...).</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 20f, 0f);
        public Space space = Space.Self;
        void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, space);
    }
}
