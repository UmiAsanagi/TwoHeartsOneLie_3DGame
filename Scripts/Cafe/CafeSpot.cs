using UnityEngine;

namespace TwoHearts
{
    // Kotak yang boleh disasarkan pemain di kafe: seorang gadis, atau meja kejutan.
    public class CafeSpot : MonoBehaviour
    {
        public CafeDirector director;
        [Tooltip("Kosongkan untuk meja kejutan.")]
        public CafeGuest guest;
    }
}
