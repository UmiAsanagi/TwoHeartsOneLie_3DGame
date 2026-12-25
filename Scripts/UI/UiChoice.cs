using System;
using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Beberapa pilihan sebaris (contohnya Low, Medium, High). Yang dipilih ditanda dengan warna.
    public class UiChoice : MonoBehaviour
    {
        public Button[] buttons;
        public Image[] backs;
        public Text[] labels;
        public RectTransform marker;
        public Color chosenText = new Color(1f, 0.97f, 0.94f), restText = new Color(0.38f, 0.28f, 0.33f);

        public event Action<int> OnPick;
        private int _index = -1;

        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(delegate { Set(index); if (OnPick != null) OnPick(index); });
            }
        }

        private void OnEnable() { if (_index >= 0) marker.anchoredPosition = Target(); }

        public void Set(int index)
        {
            bool first = _index < 0;
            _index = index;
            for (int i = 0; i < labels.Length; i++) labels[i].color = i == index ? chosenText : restText;
            if (first) marker.anchoredPosition = Target();
        }

        private Vector2 Target() { return ((RectTransform)buttons[_index].transform).anchoredPosition; }

        // Penanda menggelongsor ke pilihan baharu.
        private void Update()
        {
            if (_index >= 0) marker.anchoredPosition = Vector2.Lerp(marker.anchoredPosition, Target(), 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
        }
    }
}
