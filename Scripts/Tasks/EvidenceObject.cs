using UnityEngine;

namespace TwoHearts
{
    // Barang yang boleh diambil pemain.
    public class EvidenceObject : MonoBehaviour
    {
        public string prompt = "[E] Take";
        public GameObject visual;
        [Tooltip("Untuk siapa barang ini (Hari 6). Pemiliknya tidak curiga melihatnya.")]
        public bool hasOwner;
        public CharacterId owner;

        [Header("Di tangan pemain")]
        [Tooltip("Kedudukan dan putaran barang, diukur dari hujung jari.")]
        public Vector3 gripPosition;
        public Vector3 gripRotation;
        [Tooltip("Kedudukan dan putaran hujung jari di hadapan kamera.")]
        public Vector3 carryPosition = new Vector3(0.17f, -0.155f, 0.42f);
        public Vector3 carryRotation = new Vector3(-54f, -14f, 0f);

        // Serahkan model barang kepada tangan pemain. PlayerHand yang menggerakkannya.
        public GameObject Take(Transform holdPoint)
        {
            GetComponent<Collider>().enabled = false;
            visual.transform.SetParent(holdPoint, true);
            // Barang di tangan tidak perlu bayang, kalau tidak bayangnya kelihatan terapung.
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return visual;
        }
    }
}
