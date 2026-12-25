using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Baris menu tanpa kotak: reben terbuka dari kiri dan teks bergerak sedikit apabila disentuh kursor.
    [RequireComponent(typeof(UiButton))]
    public class UiRibbonRow : MonoBehaviour
    {
        public RectTransform ribbon;
        public Text label;
        public Color rest = Color.white;
        public Color hot = Color.white;
        public float slide = 12f;

        private UiButton _button;
        private Vector2 _home;
        private float _open;

        private void Awake()
        {
            _button = GetComponent<UiButton>();
            _home = label.rectTransform.anchoredPosition;
        }

        private void OnEnable() { _open = 0f; Apply(); }

        private void Update()
        {
            float target = _button.Hovered ? 1f : 0f;
            if (Mathf.Approximately(_open, target)) return;
            _open = Mathf.MoveTowards(_open, target, Time.unscaledDeltaTime * (target > 0f ? 6f : 8f));
            Apply();
        }

        private void Apply()
        {
            float e = 1f - Mathf.Pow(1f - _open, 3f);
            ribbon.gameObject.SetActive(_open > 0f);
            ribbon.localScale = new Vector3(e, 1f, 1f);
            label.color = Color.Lerp(rest, hot, e);
            label.rectTransform.anchoredPosition = _home + new Vector2(slide * e, 0f);
        }
    }
}
