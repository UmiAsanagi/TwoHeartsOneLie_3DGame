using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TwoHearts
{
    // Butang: membesar, condong ke arah kursor, mengecil apabila ditekan, dan memercikkan hati.
    public class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        public string clickSound = "ui_click";
        public float hoverScale = 1.04f;
        public bool burst = true;

        public bool Hovered { get; private set; }

        private Button _button;
        private RectTransform _rect;
        private bool _pressed;
        private float _scale = 1f, _speed;
        private Vector2 _tilt;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _rect = (RectTransform)transform;
        }

        private void OnEnable()
        {
            Hovered = _pressed = false;
            _scale = 1f;
            _speed = 0f;
            _tilt = Vector2.zero;
            _rect.localScale = Vector3.one;
            _rect.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.04f);
            float target = _pressed ? 0.95f : Hovered ? hoverScale : 1f;
            // Spring supaya ada sedikit lantunan.
            _speed += (target - _scale) * 420f * dt;
            _speed *= Mathf.Exp(-22f * dt);
            _scale += _speed * dt;

            Vector2 want = Vector2.zero;
            if (Hovered)
            {
                Vector2 p;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, Input.mousePosition, null, out p);
                Rect r = _rect.rect;
                want = new Vector2(Mathf.Clamp((p.x - r.center.x) / r.width * 2f, -1f, 1f), Mathf.Clamp((p.y - r.center.y) / r.height * 2f, -1f, 1f));
            }
            _tilt = Vector2.Lerp(_tilt, want, 1f - Mathf.Exp(-14f * dt));
            _rect.localScale = new Vector3(_scale, _scale, 1f);
            _rect.localRotation = Quaternion.Euler(_tilt.y * 7f, -_tilt.x * 7f, -_tilt.x * 0.7f);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!_button.interactable) return;
            Hovered = true;
            GameAudio.Sfx("ui_hover", 0.6f);
        }

        public void OnPointerExit(PointerEventData e) { Hovered = _pressed = false; }
        public void OnPointerDown(PointerEventData e) { _pressed = _button.interactable; }
        public void OnPointerUp(PointerEventData e) { _pressed = false; }

        public void OnPointerClick(PointerEventData e)
        {
            if (!_button.interactable) return;
            if (clickSound != "") GameAudio.Sfx(clickSound);
            if (burst) UiBurst.Play(_rect, e.position, new Color(1f, 0.55f, 0.63f), 6);
        }
    }
}
