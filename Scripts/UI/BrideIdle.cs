using UnityEngine;

namespace TwoHearts
{
    // Gerakan kecil untuk watak dalam scene pengakhiran: bernafas, bergoyang dan berkelip.
    public class BrideIdle : MonoBehaviour
    {
        public Renderer face;
        public Texture2D happy;
        public Texture2D blink;
        public float phase;

        private Quaternion _rest;
        private Vector3 _scale;
        private float _nextBlink;
        private MaterialPropertyBlock _block;

        private void Start()
        {
            _rest = transform.localRotation;
            _scale = transform.localScale;
            _block = new MaterialPropertyBlock();
            _nextBlink = Time.time + 1.5f + phase;
        }

        private void Update()
        {
            float t = Time.time + phase;
            transform.localRotation = _rest * Quaternion.Euler(0f, Mathf.Sin(t * 0.6f) * 1.6f, Mathf.Sin(t * 0.9f) * 0.5f);
            transform.localScale = new Vector3(_scale.x, _scale.y * (1f + Mathf.Sin(t * 1.7f) * 0.0025f), _scale.z);

            if (Time.time > _nextBlink + 0.12f) _nextBlink = Time.time + Random.Range(2f, 5f);
            _block.SetTexture("_MainTex", Time.time > _nextBlink ? blink : happy);
            face.SetPropertyBlock(_block);
        }
    }
}
