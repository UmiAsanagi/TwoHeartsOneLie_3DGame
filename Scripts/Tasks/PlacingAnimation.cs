using UnityEngine;

namespace TwoHearts
{
    // Cara satu barang diletakkan: pintu radio atau penutup beg dibuka, barang masuk, kemudian ditutup semula.
    // Semuanya mengikut kemajuan tugasan (0 hingga 1), jadi gerakan berpatah balik jika E dilepaskan.
    public class PlacingAnimation : MonoBehaviour
    {
        [Tooltip("Kedudukan barang di atas tempatnya, kemudian di dalamnya.")]
        public Transform above;
        public Transform inside;
        [Tooltip("Barang di atas meja diletakkan menghadap pemain.")]
        public bool facePlayer;
        [Tooltip("Barang dimasukkan dari atas, jadi tangan dicondongkan supaya lengannya datang dari bahu pemain.")]
        public bool dropIn;
        [Tooltip("Beg di atas meja boleh didekati dari mana-mana arah, jadi ia dipusingkan menghadap pemain dahulu. Kosong jika tidak perlu.")]
        public Transform swivel;

        [Header("Bahagian yang dibuka")]
        public Transform opener;
        public Vector3 openEuler;
        [Tooltip("Tempat jari menolak pintu supaya tertutup.")]
        public Transform push;

        [Header("Butang yang ditekan pada akhirnya")]
        public Transform key;
        public Vector3 keyTravel;

        [Header("Bunyi")]
        public string openSound = "";
        public string slideSound = "";
        public string closeSound = "";
        public string keySound = "";

        // Saat setiap bahagian bermula dan tamat.
        public const float OpenFrom = 0.08f, OpenTo = 0.36f, ReachTo = 0.38f, SlideFrom = 0.46f, SlideTo = 0.78f, LeaveTo = 0.84f, CloseTo = 0.92f, KeyFrom = 0.95f;

        private Quaternion _closed;
        private Vector3 _keyHome;
        private float _last;
        private bool _ready;

        private void Awake() { Prepare(); }

        private void Prepare()
        {
            if (_ready) return;
            _ready = true;
            if (opener != null) _closed = opener.localRotation;
            if (key != null) _keyHome = key.localPosition;
        }

        public static float Ease(float from, float to, float t)
        {
            t = Mathf.Clamp01((t - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        // Dipanggil setiap frame selagi kemajuan melebihi sifar.
        public void Show(float t)
        {
            Prepare();
            if (opener != null)
            {
                float open = Ease(OpenFrom, OpenTo, t) * (1f - Ease(LeaveTo, CloseTo, t));
                opener.localRotation = _closed * Quaternion.Euler(openEuler * open);
            }
            if (key != null) key.localPosition = _keyHome + keyTravel * Ease(KeyFrom, 1f, t);

            if (t > _last)
            {
                Cross(OpenFrom, t, openSound, 0.8f);
                Cross(SlideFrom + 0.05f, t, slideSound, 0.9f);
                Cross(CloseTo - 0.02f, t, closeSound, 0.9f);
                Cross(0.985f, t, keySound, 0.9f);
            }
            else if (_last > OpenFrom && t <= OpenFrom) Play(closeSound, 0.6f);
            _last = t;
        }

        private void Cross(float at, float now, string sound, float volume) { if (_last < at && now >= at) Play(sound, volume); }
        private static void Play(string sound, float volume) { if (sound != "") GameAudio.Sfx(sound, volume, 0.04f); }

        // Hadapan beg (paksi -z) dipusingkan ke arah pemain.
        public void Swivel(Vector3 viewer, float dt)
        {
            if (swivel == null) return;
            Vector3 d = swivel.position - viewer;
            swivel.rotation = Quaternion.RotateTowards(swivel.rotation, Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f), 430f * dt);
        }

        // Pusingkan tempat letak supaya barang di atas meja sentiasa dibaca dari arah pemain.
        public void Face(Vector3 viewer, Transform placed)
        {
            if (!facePlayer) return;
            Vector3 d = inside.position - viewer;
            Quaternion turn = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 8f, 0f);
            above.rotation = turn * Quaternion.Euler(-14f, 0f, 0f);
            inside.rotation = turn;
            placed.rotation = turn;
        }
    }
}
