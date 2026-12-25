using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Percikan hati kecil di tempat kursor menekan. Satu objek per canvas, guna semula imej yang sama.
    public class UiBurst : MonoBehaviour
    {
        public static UiBurst Instance { get; private set; }
        public Sprite sprite;

        private struct Bit { public Image image; public Vector2 velocity; public float age, life, spin; }
        private Bit[] _bits;
        private int _next;

        private void Awake()
        {
            Instance = this;
            _bits = new Bit[36];
            for (int i = 0; i < _bits.Length; i++)
            {
                Image img = new GameObject("Bit", typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(transform, false);
                img.sprite = sprite;
                img.raycastTarget = false;
                img.gameObject.SetActive(false);
                _bits[i].image = img;
            }
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Play(RectTransform from, Vector2 screen, Color color, int count = 9)
        {
            if (Instance == null) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)Instance.transform, screen, null, out local);
            for (int i = 0; i < count; i++) Instance.Spawn(local, color);
        }

        private void Spawn(Vector2 at, Color color)
        {
            int i = _next;
            _next = (_next + 1) % _bits.Length;
            float a = Random.Range(0.15f, 0.85f) * Mathf.PI;
            _bits[i].velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(220f, 520f);
            _bits[i].age = 0f;
            _bits[i].life = Random.Range(0.55f, 0.95f);
            _bits[i].spin = Random.Range(-160f, 160f);
            Image img = _bits[i].image;
            img.gameObject.SetActive(true);
            img.color = Color.Lerp(color, Color.white, Random.Range(0f, 0.45f));
            img.rectTransform.anchoredPosition = at;
            img.rectTransform.sizeDelta = Vector2.one * Random.Range(18f, 38f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _bits.Length; i++)
            {
                Image img = _bits[i].image;
                if (!img.gameObject.activeSelf) continue;
                _bits[i].age += dt;
                float t = _bits[i].age / _bits[i].life;
                if (t >= 1f) { img.gameObject.SetActive(false); continue; }
                _bits[i].velocity += Vector2.down * 900f * dt;
                img.rectTransform.anchoredPosition += _bits[i].velocity * dt;
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _bits[i].spin * _bits[i].age);
                img.rectTransform.localScale = Vector3.one * (t < 0.2f ? t * 5f : 1f - (t - 0.2f) * 0.6f);
                Color c = img.color;
                c.a = 1f - t * t;
                img.color = c;
            }
        }
    }
}
