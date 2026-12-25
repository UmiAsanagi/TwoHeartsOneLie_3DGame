using UnityEngine;

namespace TwoHearts
{
    // Bahagian panel masuk satu demi satu apabila panel dibuka.
    public class PanelIntro : MonoBehaviour
    {
        public RectTransform[] items;
        public Vector2 offset = new Vector2(-60f, 0f);
        public float step = 0.055f;
        public float duration = 0.38f;

        private Vector2[] _home;
        private CanvasGroup[] _groups;
        private float _time;
        private bool _done;

        private void Prepare()
        {
            _home = new Vector2[items.Length];
            _groups = new CanvasGroup[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                _home[i] = items[i].anchoredPosition;
                _groups[i] = items[i].GetComponent<CanvasGroup>();
                if (_groups[i] == null) _groups[i] = items[i].gameObject.AddComponent<CanvasGroup>();
            }
        }

        // Pindahkan satu bahagian ke tempat baharu tanpa mengganggu animasi masuk.
        public void Rehome(RectTransform item, float y)
        {
            if (_home == null) Prepare();
            for (int i = 0; i < items.Length; i++) if (items[i] == item) _home[i].y = y;
            _done = false;
        }

        private void OnEnable()
        {
            if (_home == null) Prepare();
            _time = 0f;
            _done = false;
            Apply();
        }

        private void OnDisable()
        {
            _time = 99f;
            Apply();
        }

        private void Update()
        {
            if (_done) return;
            // Frame pertama selepas memuat scene boleh menjadi panjang; jangan biar animasi terlangkau.
            _time += Mathf.Min(Time.unscaledDeltaTime, 0.04f);
            Apply();
        }

        private void Apply()
        {
            _done = true;
            for (int i = 0; i < items.Length; i++)
            {
                float t = Mathf.Clamp01((_time - i * step) / duration);
                float back = 1f + 1.3f * Mathf.Pow(t - 1f, 3f) + 0.3f * Mathf.Pow(t - 1f, 2f);
                items[i].anchoredPosition = _home[i] + offset * (1f - (t >= 1f ? 1f : back));
                _groups[i].alpha = Mathf.Clamp01(t * 1.6f);
                if (t < 1f) _done = false;
            }
        }
    }
}
