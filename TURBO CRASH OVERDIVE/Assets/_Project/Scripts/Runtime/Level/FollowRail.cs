using UnityEngine;

namespace TurboCrash
{
    /// <summary>Mantiene un objeto (campo de estrellas) delante del raíl.</summary>
    public class FollowRail : MonoBehaviour
    {
        public Vector3 offset = new Vector3(0f, 0f, 60f);
        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.rail != null) transform.position = gm.rail.transform.position + offset;
        }
    }
}
