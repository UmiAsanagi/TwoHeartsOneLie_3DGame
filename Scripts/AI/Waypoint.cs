using UnityEngine;

namespace TwoHearts
{
    // Titik laluan. Karuko hanya berjalan antara titik yang bersambung.
    public class Waypoint : MonoBehaviour
    {
        public Waypoint[] neighbours = new Waypoint[0];
        [Tooltip("Arah badan semasa berhenti di sini (darjah).")]
        public float faceYaw;
        public float pauseSeconds = 4f;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.85f, 0.2f, 0.3f);
            Gizmos.DrawSphere(transform.position + Vector3.up * 0.1f, 0.12f);
            foreach (Waypoint n in neighbours)
                if (n != null) Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, n.transform.position + Vector3.up * 0.1f);
        }
    }
}
