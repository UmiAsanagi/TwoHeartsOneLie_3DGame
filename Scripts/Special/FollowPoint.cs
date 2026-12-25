using UnityEngine;

namespace TwoHearts
{
    // Salji sentiasa turun di sekeliling pemain.
    public class FollowPoint : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset;

        private void LateUpdate() { if (target != null) transform.position = target.position + offset; }
    }
}
