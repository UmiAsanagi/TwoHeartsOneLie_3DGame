using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Buku nota (Tab): pelan tempat ini, kedudukan pemain, sasaran seterusnya dan tempat terakhir setiap gadis dilihat.
    // Masa terus berjalan semasa buku dibuka.
    public class NotebookMap : MonoBehaviour
    {
        public GameManager gameManager;
        public DayCycleManager dayCycle;
        public PlayerInteraction interaction;
        public Camera mainCamera;

        public GameObject panel;
        public RectTransform card;
        public RawImage map;
        public RectTransform playerMark;
        public RectTransform targetMark;
        public RectTransform karukoMark;
        public RectTransform rukaMark;
        public Text steps;
        public Text karukoNote;
        public Text rukaNote;
        [Tooltip("Kawasan pada peta: x dan z minimum, lebar dan panjang (meter).")]
        public Rect area;
        public float cutHeight = 2.35f;

        public bool IsOpen { get { return panel.activeSelf; } }

        private RenderTexture _picture;
        private readonly float[] _seenAt = { -1f, -1f };
        private readonly Vector3[] _seenPlace = new Vector3[2];
        private readonly float[] _seenYaw = new float[2];
        private float _open;
        private Vector2 _home;

        private void Awake()
        {
            _home = card.anchoredPosition;
            panel.SetActive(false);
        }

        private void OnDestroy() { if (_picture != null) _picture.Release(); }

        private void Update()
        {
            bool playing = (gameManager.State == GameState.Playing || gameManager.State == GameState.Discovery) && !gameManager.Cinema;
            if (playing) RememberSightings();
            if (playing && Keys.Down(KeyCode.Tab)) Toggle();
            if (!playing && IsOpen) panel.SetActive(false);
            if (!IsOpen) return;

            _open = Mathf.MoveTowards(_open, 1f, Time.unscaledDeltaTime * 5f);
            float back = 1f - Mathf.Pow(1f - _open, 3f);
            card.anchoredPosition = _home + new Vector2(0f, -140f * (1f - back));
            card.localRotation = Quaternion.Euler(0f, 0f, 5f * (1f - back) - 1.2f);
            Place(playerMark, mainCamera.transform.position, mainCamera.transform.eulerAngles.y);
            playerMark.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 5f));
            PlaceTarget();
            Fill();
            Mark(CharacterId.Karuko, karukoMark, karukoNote);
            Mark(CharacterId.Ruka, rukaMark, rukaNote);
        }

        public void Toggle()
        {
            if (_picture == null) Draw();
            _open = 0f;
            panel.SetActive(!IsOpen);
            GameAudio.Sfx("rustle", 0.6f, 0.05f);
        }

        // Rakam pelan sekali sahaja dari atas, di bawah siling. Watak disembunyikan semasa merakam.
        private void Draw()
        {
            int width = 1024, height = Mathf.RoundToInt(1024f * area.height / area.width);
            _picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            Camera cam = new GameObject("MapCamera").AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = area.height * 0.5f;
            cam.aspect = area.width / area.height;
            cam.transform.position = new Vector3(area.center.x, cutHeight, area.center.y);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = cutHeight + 1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.98f, 0.94f, 0.90f, 1f);
            cam.targetTexture = _picture;
            // Sinar matahari dan habuk (lapisan TransparentFX) tidak dilukis pada pelan.
            cam.cullingMask &= ~(1 << 1);

            System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();
            foreach (PartnerStealthAI p in dayCycle.partners)
                foreach (Renderer r in p.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; hidden.Add(r); }
            cam.Render();
            foreach (Renderer r in hidden) r.enabled = true;
            cam.targetTexture = null;
            Destroy(cam.gameObject);
            map.texture = _picture;
        }

        // Hanya simpan kedudukan yang benar-benar boleh dilihat pemain.
        private void RememberSightings()
        {
            foreach (PartnerStealthAI p in dayCycle.partners)
            {
                if (!p.gameObject.activeSelf) continue;
                Vector3 head = p.headPivot.position, eye = mainCamera.transform.position;
                Vector3 v = mainCamera.WorldToViewportPoint(head);
                if (v.z < 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) continue;
                if (Physics.Linecast(eye, head, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                _seenAt[(int)p.Id] = Time.time;
                _seenPlace[(int)p.Id] = p.transform.position;
                _seenYaw[(int)p.Id] = p.headPivot.eulerAngles.y;
            }
        }

        private void Mark(CharacterId id, RectTransform mark, Text note)
        {
            bool present = dayCycle.IsPresent(id);
            float seen = _seenAt[(int)id];
            note.gameObject.SetActive(present);
            mark.gameObject.SetActive(present && seen >= 0f);
            if (!present) return;
            if (seen < 0f) { note.text = id + ": not seen yet"; return; }
            float ago = Time.time - seen;
            note.text = ago < 1.5f ? id + ": in sight" : id + ": seen " + Mathf.RoundToInt(ago) + " s ago";
            Place(mark, _seenPlace[(int)id], _seenYaw[(int)id]);
            // Tanda semakin pudar kerana dia mungkin sudah berpindah.
            mark.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(2f, 25f, ago));
        }

        private void PlaceTarget()
        {
            DayStep step = CafeDirector.Instance == null ? dayCycle.CurrentStep : null;
            bool show = step != null && gameManager.State == GameState.Playing;
            targetMark.gameObject.SetActive(show);
            if (!show) return;
            Vector3 p = interaction.HasItem ? step.task.transform.position : step.item.transform.position;
            Place(targetMark, p, 0f);
            targetMark.localScale = Vector3.one * (1f + 0.14f * Mathf.Abs(Mathf.Sin(Time.time * 3.5f)));
        }

        private void Fill()
        {
            if (CafeDirector.Instance != null) { steps.text = CafeDirector.Instance.Objective; return; }
            string text = "";
            for (int i = 0; i < dayCycle.Day.steps.Length; i++)
            {
                DayStep s = dayCycle.Day.steps[i];
                bool done = i < dayCycle.StepIndex, current = i == dayCycle.StepIndex, found = done || (current && interaction.HasItem);
                text += (i > 0 ? "\n\n" : "") + (found ? "Done: " : "Next: ") + s.findObjective;
                text += "\n\n" + (done ? "Done: " : found ? "Next: " : "Then: ") + s.placeObjective;
                if (current) break;
            }
            steps.text = text;
        }

        private void Place(RectTransform mark, Vector3 world, float yaw)
        {
            Vector2 p = new Vector2(Mathf.Clamp01((world.x - area.x) / area.width), Mathf.Clamp01((world.z - area.y) / area.height));
            mark.anchorMin = mark.anchorMax = p;
            mark.anchoredPosition = Vector2.zero;
            mark.localRotation = Quaternion.Euler(0f, 0f, -yaw);
        }
    }
}
