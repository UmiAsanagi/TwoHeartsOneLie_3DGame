using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Hasil rancangan pemain: apabila gadis hampir menjumpai kejutan, kamera beralih ke hadapannya dan menunjukkan reaksinya.
    // Tempat kamera dicari sendiri di sekeliling titik itu, jadi ia tidak terlindung oleh dinding atau perabot.
    [DefaultExecutionOrder(90)]
    public class ReactionShot : MonoBehaviour
    {
        public GameManager gameManager;
        public DayCycleManager dayCycle;
        public Camera cam;

        [Header("Kamera")]
        public float distance = 1.6f;
        public float fieldOfView = 41f;
        [Tooltip("Ketinggian titik yang dipandang, dari lantai.")]
        public float lookHeight = 1.25f;
        [Tooltip("Kamera beralih apabila dia tinggal sejauh ini dari kejutan.")]
        public float startWithin = 1.5f;

        private const float FadeOut = 0.17f, FadeIn = 0.35f, BarHeight = 0.085f;

        private PartnerStealthAI _star;
        private float _since, _clock, _spoke = -1f;
        private Vector3 _eye, _look;
        private float _showYaw;
        private bool _chimed;
        private RectTransform _top, _bottom;
        private Image _shade;

        private void OnEnable() { foreach (PartnerStealthAI p in dayCycle.partners) p.OnSpeak += HandleSpeak; }
        private void OnDisable() { foreach (PartnerStealthAI p in dayCycle.partners) p.OnSpeak -= HandleSpeak; }

        private void HandleSpeak(CharacterId id, string line) { if (_star != null && _star.Id == id && _spoke < 0f) _spoke = _clock; }

        private void Update()
        {
            if (_star == null)
            {
                if (gameManager.State != GameState.Discovery) { _since = 0f; return; }
                _since += Time.deltaTime;
                if (_since < 0.9f) return;
                foreach (PartnerStealthAI p in dayCycle.partners)
                    if (p.gameObject.activeSelf && p.IsFinding && p.FindDistance < startWithin) { Begin(p); break; }
                return;
            }

            _clock += Time.deltaTime;
            float bars = Mathf.SmoothStep(0f, 1f, _clock / 0.45f) * BarHeight;
            _top.anchorMin = new Vector2(0f, 1f - bars);
            _bottom.anchorMax = new Vector2(1f, bars);
            _shade.color = new Color(0.115f, 0.055f, 0.105f, _clock < FadeOut ? _clock / FadeOut : 1f - Mathf.Clamp01((_clock - FadeOut) / FadeIn));

            if (_spoke < 0f || gameManager.State != GameState.Discovery) return;
            float t = _clock - _spoke;
            if (t > 0.9f) _star.showYaw = _showYaw;
            // Bunyi lembut tepat semasa dia mendakap atau melambai barang itu.
            if (!_chimed && t > 3.35f) { _chimed = true; GameAudio.Sfx("heart_up", 0.7f); }
            _star.findPitch = t < 0.8f ? 23f : t < 3.2f ? 4f : 0f;
            if (t > 1f && (Keys.Down(KeyCode.E) || Keys.Down(KeyCode.Space) || Keys.Click)) _star.HurryFind();
        }

        private void LateUpdate()
        {
            if (_star == null || _clock < FadeOut) return;
            // Kamera mendekat perlahan-lahan dengan gerakan tangan yang sangat kecil.
            float t = Mathf.Clamp01((_clock - FadeOut) / 8f), s = Time.time;
            Vector3 eye = Vector3.Lerp(_eye, _look, 0.11f * Mathf.SmoothStep(0f, 1f, t));
            eye += new Vector3(Mathf.Sin(s * 0.9f), Mathf.Sin(s * 1.3f + 1f), Mathf.Sin(s * 0.7f + 2f)) * 0.004f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(_look - eye));
            cam.fieldOfView = fieldOfView;
        }

        private void Begin(PartnerStealthAI star)
        {
            _star = star;
            _clock = 0f;
            _spoke = -1f;
            gameManager.Cinema = true;
            FindSpot();
            BuildBars();
            GameAudio.Sfx("page", 0.5f);
        }

        // Cuba beberapa sudut di hadapannya. Yang paling hampir dengan arah mukanya dan tidak terlindung dipilih.
        private void FindSpot()
        {
            Waypoint w = _star.FindPoint;
            Vector3 at = w.transform.position, from = _star.transform.position;
            at.y = from.y;
            _look = at + Vector3.up * lookHeight;
            float best = float.MaxValue;
            _eye = at + Quaternion.Euler(0f, w.faceYaw + 40f, 0f) * Vector3.forward * 0.9f + Vector3.up * 1.5f;
            for (int d = 0; d < 4; d++)
                for (int a = -130; a <= 130; a += 10)
                    for (int h = 0; h < 2; h++)
                    {
                        float reach = distance * (1f - 0.13f * d);
                        Vector3 dir = Quaternion.Euler(0f, w.faceYaw + a, 0f) * Vector3.forward;
                        Vector3 eye = at + dir * reach + Vector3.up * (h == 0 ? 1.40f : 1.60f);
                        // Sudut tiga suku lebih cantik daripada tepat dari hadapan atau dari sisi, dan latar yang jauh lebih cantik daripada dinding rapat.
                        float score = Mathf.Abs(Mathf.Abs(a) - 32f) + d * 9f + h * 5f + (a < 0 ? 0f : 1f);
                        if (score >= best || !Clear(eye, at, dir) || NearPath(eye, from, at)) continue;
                        score += (7f - Depth(_look, -dir)) * 6f;
                        if (score >= best) continue;
                        best = score;
                        _eye = eye;
                    }
            Vector3 to = _eye - at;
            float turn = Mathf.DeltaAngle(w.faceYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            _showYaw = w.faceYaw + Mathf.Clamp(turn, -130f, 130f) * 0.72f;
            if (best == float.MaxValue) Debug.LogWarning("[Reaksi] Tiada sudut yang jelas untuk " + w.name + ".");
        }

        private static bool Clear(Vector3 eye, Vector3 at, Vector3 dir)
        {
            if (Physics.CheckSphere(eye, 0.18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * 0.26f;
            return !Blocked(eye, at + Vector3.up * 1.50f) && !Blocked(eye, at + Vector3.up * 1.02f) && !Blocked(eye, at + side + Vector3.up * 1.25f) && !Blocked(eye, at - side + Vector3.up * 1.25f);
        }

        private static float Depth(Vector3 from, Vector3 dir)
        {
            RaycastHit hit;
            return Physics.Raycast(from, dir, out hit, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 7f;
        }

        private static bool Blocked(Vector3 a, Vector3 b) { return Physics.Linecast(a, b, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); }

        // Jangan letak kamera di laluannya, kerana dia masih berjalan masuk.
        private static bool NearPath(Vector3 eye, Vector3 from, Vector3 to)
        {
            Vector3 p = eye, line = to - from;
            p.y = from.y;
            float t = line.sqrMagnitude < 0.01f ? 1f : Mathf.Clamp01(Vector3.Dot(p - from, line) / line.sqrMagnitude);
            return Vector3.Distance(p, from + line * t) < 0.55f;
        }

        // Jalur gelap di atas dan bawah, di belakang kad dialog.
        private void BuildBars()
        {
            GameObject go = new GameObject("ReactionBars");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5;
            _shade = Panel(go.transform, "Shade");
            _shade.color = Color.clear;
            _top = Panel(go.transform, "Top").rectTransform;
            _top.anchorMin = new Vector2(0f, 1f);
            _bottom = Panel(go.transform, "Bottom").rectTransform;
            _bottom.anchorMax = new Vector2(1f, 0f);
        }

        private static Image Panel(Transform parent, string panelName)
        {
            GameObject go = new GameObject(panelName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image i = go.AddComponent<Image>();
            i.color = new Color(0.09f, 0.045f, 0.085f);
            i.raycastTarget = false;
            RectTransform r = i.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return i;
        }
    }
}
