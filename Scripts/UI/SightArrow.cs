using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Lengkung di sekeliling titik tengah yang menunjuk ke arah gadis yang sedang melihat pemain.
    // Lengkung terisi apabila dia semakin perasan.
    public class SightArrow : MonoBehaviour
    {
        public Image arc;
        public Image filled;
        public Image eye;
        public Color color;
        [System.NonSerialized] public PartnerStealthAI partner;

        private CanvasGroup _group;
        private float _alpha, _kick;
        private bool _wasAlarmed;

        private void Awake() { _group = GetComponent<CanvasGroup>(); }

        public void Refresh(Transform view)
        {
            bool sees = partner != null && partner.gameObject.activeSelf && partner.detector.CanSeePlayer;
            _alpha = Mathf.MoveTowards(_alpha, sees ? 1f : 0f, Time.deltaTime * (sees ? 7f : 2.5f));
            _group.alpha = _alpha;
            if (_alpha <= 0f) return;

            Vector3 to = partner.headPivot.position - view.position;
            float angle = Vector3.SignedAngle(new Vector3(view.forward.x, 0f, view.forward.z), new Vector3(to.x, 0f, to.z), Vector3.up);
            transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            // Ikon mata kekal tegak.
            eye.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

            // Jika dia sudah berada di tengah pandangan, lengkung tidak perlu menutup mukanya.
            bool alarmed = partner.detector.IsAlarmed;
            if (!alarmed) _group.alpha = _alpha * Mathf.InverseLerp(10f, 32f, Mathf.Abs(angle));
            if (alarmed && !_wasAlarmed) _kick = 1f;
            _wasAlarmed = alarmed;
            _kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime * 2.5f);
            float seen = partner.detector.Awareness;
            filled.fillAmount = seen;
            filled.color = alarmed ? Color.Lerp(color, Color.white, Mathf.PingPong(Time.time * 6f, 0.6f)) : color;
            transform.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(_kick * Mathf.PI) + (alarmed ? 0.03f * Mathf.Sin(Time.time * 22f) : 0f));
        }
    }
}
