using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Hati kecil pada benang merah: meluncur ke baris yang disentuh kursor, dan berayun semasa bergerak.
    public class UiCharm : MonoBehaviour
    {
        public UiButton[] stops;
        [Tooltip("Benang yang terbentang apabila menu dibuka. Boleh dibiarkan kosong.")]
        public Image thread;
        public float drawTime = 0.7f;

        private RectTransform _rect, _parent;
        private UiButton _current;
        private float _y, _speed, _drawn;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _parent = (RectTransform)_rect.parent;
        }

        private void OnEnable()
        {
            _current = null;
            _drawn = 0f;
            _speed = 0f;
            _y = float.NaN;
            Refresh(0f);
        }

        private void LateUpdate() { Refresh(Mathf.Min(Time.unscaledDeltaTime, 0.04f)); }

        private void Refresh(float dt)
        {
            _drawn = Mathf.MoveTowards(_drawn, 1f, dt / drawTime);
            if (thread != null) thread.fillAmount = Mathf.SmoothStep(0f, 1f, _drawn);

            foreach (UiButton b in stops) if (b.Hovered) _current = b;
            if (_current == null || !_current.gameObject.activeInHierarchy)
            {
                _current = null;
                foreach (UiButton b in stops) if (_current == null && b.gameObject.activeSelf) _current = b;
            }
            if (_current == null) return;

            RectTransform r = (RectTransform)_current.transform;
            float want = _parent.InverseTransformPoint(r.TransformPoint(r.rect.center)).y;
            if (float.IsNaN(_y)) _y = want;
            // Spring: laju, dengan sedikit lantunan di hujung.
            _speed += (want - _y) * 260f * dt;
            _speed *= Mathf.Exp(-20f * dt);
            _y += _speed * dt;

            Vector3 p = _rect.localPosition;
            _rect.localPosition = new Vector3(p.x, _y, p.z);
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(_speed * 0.03f, -28f, 28f) + Mathf.Sin(Time.unscaledTime * 1.7f) * 4f);
        }
    }
}
