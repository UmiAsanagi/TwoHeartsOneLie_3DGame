using UnityEngine;

namespace TwoHearts
{
    // Ikan berenang mengelilingi mangkuknya, naik turun sedikit dan mengibas ekor.
    public class FishSwim : MonoBehaviour
    {
        public float radius = 0.055f;
        public float turnSeconds = 7f;

        private Vector3 _home;
        private float _angle;

        private void Awake() { _home = transform.localPosition; }

        private void Update()
        {
            float t = Time.time;
            float speed = 0.55f + 0.75f * Mathf.PerlinNoise(t * 0.35f, 2f);
            _angle += Time.deltaTime * speed * 360f / turnSeconds;
            Quaternion turn = Quaternion.Euler(0f, _angle, 0f);
            transform.localPosition = _home + turn * new Vector3(radius, Mathf.Sin(t * 0.8f) * 0.012f, 0f);
            transform.localRotation = turn * Quaternion.Euler(Mathf.Cos(t * 0.8f) * -6f, 180f + Mathf.Sin(t * 13f * speed) * 14f, 0f);
        }
    }
}
