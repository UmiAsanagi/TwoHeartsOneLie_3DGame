using UnityEngine;

namespace TwoHearts
{
    // Tempat bersembunyi seperti almari.
    public class HidingSpot : MonoBehaviour
    {
        public string prompt = "[E] Hide";
        [Tooltip("0 = pintu almari, 1 = langsir, 2 = semak")]
        public int overlay;
        public Transform hideAnchor;
        public Transform exitAnchor;
    }
}
