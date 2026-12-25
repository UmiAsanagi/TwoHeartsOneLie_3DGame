using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Kelopak bunga gugur pada skrin tajuk. Kursor meniupnya ke tepi.
    public class UiPetals : MonoBehaviour
    {
        public Sprite sprite;
        public Color[] colors;
        public int count = 34;
        [Tooltip("Di kiri garis ini kelopak menjadi samar supaya tulisan mudah dibaca.")]
        public float quietLeft = -9999f;

        private struct Petal { public RectTransform rect; public Image image; public Vector2 velocity; public float phase, fall, size; }
        private Petal[] _petals;
        private RectTransform _area;
        private Vector2 _lastMouse;

        private void Awake()
        {
            _area = (RectTransform)transform;
            _petals = new Petal[count];
            for (int i = 0; i < count; i++)
            {
                Image img = new GameObject("Petal", typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(transform, false);
                img.sprite = sprite;
                img.raycastTarget = false;
                Color c = colors[i % colors.Length];
                c.a = Random.Range(0.45f, 0.95f);
                img.color = c;
                _petals[i].rect = img.rectTransform;
                _petals[i].image = img;
                _petals[i].size = Random.Range(16f, 38f);
                img.rectTransform.sizeDelta = Vector2.one * _petals[i].size;
                _petals[i].phase = Random.Range(0f, 10f);
                _petals[i].fall = Random.Range(38f, 95f);
                img.rectTransform.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 560f));
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime;
            Vector2 mouse;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, Input.mousePosition, null, out mouse);
            Vector2 sweep = Vector2.ClampMagnitude((mouse - _lastMouse) / Mathf.Max(dt, 0.001f), 2600f);
            _lastMouse = mouse;
            for (int i = 0; i < _petals.Length; i++)
            {
                Vector2 p = _petals[i].rect.anchoredPosition;
                Vector2 away = p - mouse;
                float near = Mathf.Clamp01(1f - away.magnitude / 190f);
                _petals[i].velocity += (away.normalized * 900f + sweep * 1.1f) * (near * dt);
                _petals[i].velocity *= Mathf.Exp(-2.2f * dt);
                p += (new Vector2(Mathf.Sin(t * 0.9f + _petals[i].phase) * 34f - 26f, -_petals[i].fall) + _petals[i].velocity) * dt;
                if (p.y < -580f) { p.y = 580f; p.x = Random.Range(-900f, 1100f); _petals[i].velocity = Vector2.zero; }
                if (p.x < -1010f) p.x = 1010f;
                else if (p.x > 1010f) p.x = -1010f;
                _petals[i].rect.anchoredPosition = p;
                if (quietLeft > -9000f) _petals[i].image.canvasRenderer.SetAlpha(Mathf.Lerp(0.16f, 1f, (p.x - quietLeft) / 160f));
                float flip = Mathf.Sin(t * 1.6f + _petals[i].phase * 3f);
                _petals[i].rect.localRotation = Quaternion.Euler(0f, 0f, _petals[i].phase * 90f + t * 28f);
                _petals[i].rect.localScale = new Vector3(1f, 0.35f + 0.65f * Mathf.Abs(flip), 1f);
            }
        }
    }
}
