using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TwoHearts
{
    // Memaparkan PortraitStage dalam UI. Mata mengikut kursor, dan kepala boleh disentuh.
    [RequireComponent(typeof(RawImage))]
    public class LivePortrait : MonoBehaviour, IPointerClickHandler, ICanvasRaycastFilter
    {
        public CharacterId id;
        public PortraitFrame frame = PortraitFrame.Bust;
        public bool followCursor = true;
        public bool pokeable = true;
        [Tooltip("Kedudukan muka dalam gambar, 0 hingga 1 dari kiri bawah.")]
        public Vector2 faceAt = new Vector2(0.5f, 0.66f);

        private RawImage _image;
        private Vector2 _lastMouse;

        public PortraitStage Stage { get { return PortraitStage.Get(id); } }

        private void Awake() { _image = GetComponent<RawImage>(); }

        private void OnEnable() { Refresh(); }

        private void Refresh()
        {
            // Tanpa gambar, RawImage kelihatan sebagai kotak putih.
            _image.texture = Stage != null ? Stage.Show(frame) : null;
            _image.enabled = _image.texture != null;
        }

        private void Update()
        {
            Refresh();
            PortraitStage stage = Stage;
            if (stage == null) return;
            if (!followCursor || Cursor.lockState == CursorLockMode.Locked) return;

            Vector2 mouse = Input.mousePosition;
            if ((mouse - _lastMouse).sqrMagnitude < 1f) return;
            _lastMouse = mouse;
            stage.LookAt((mouse - FaceOnScreen()) / (Screen.height * 0.6f));
        }

        private Vector2 FaceOnScreen()
        {
            Rect r = _image.rectTransform.rect;
            return RectTransformUtility.WorldToScreenPoint(null, _image.rectTransform.TransformPoint(new Vector3(r.x + r.width * faceAt.x, r.y + r.height * faceAt.y, 0f)));
        }

        // Hanya kawasan kepala yang boleh disentuh.
        public bool IsRaycastLocationValid(Vector2 screen, Camera cam)
        {
            Vector2 p;
            if (!pokeable || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_image.rectTransform, screen, cam, out p)) return false;
            Rect r = _image.rectTransform.rect;
            Vector2 d = new Vector2((p.x - r.x) / r.width - faceAt.x, (p.y - r.y) / r.height - faceAt.y - 0.04f);
            return Mathf.Abs(d.x) < 0.24f && Mathf.Abs(d.y) < (frame == PortraitFrame.Full ? 0.14f : 0.26f);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (Stage == null) return;
            Stage.Poke();
            UiBurst.Play(_image.rectTransform, e.position, id == CharacterId.Karuko ? new Color(1f, 0.55f, 0.63f) : new Color(0.62f, 0.80f, 1f));
        }
    }
}
