using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Petunjuk ringkas untuk pemain baharu. Setiap satu keluar sekali sahaja, tepat pada saat ia berguna.
    public class TipCard : MonoBehaviour
    {
        public GameManager gameManager;
        public DayCycleManager dayCycle;
        public PlayerInteraction interaction;
        public FirstPersonController controller;
        public NotebookMap notebook;

        public RectTransform card;
        public CanvasGroup group;
        public GameObject key;
        public Text keyText;
        public Text text;

        // Susunan di bawah ialah susunan kepentingan: yang teratas boleh menggantikan yang lain.
        private enum Tip { Alarm, Follow, Carry, Seen, Move, Sneak, Notebook, None }

        private static readonly string[] KeysShown = { "", "", "", "", "W A S D", "Ctrl", "Tab" };
        private static readonly string[] Lines =
        {
            "She sees it! Get behind a wall or hide, and she will calm down.",
            "She is following you. Get out of her sight, or hide, until she calms down.",
            "She must not see this. Check where she is looking, then go.",
            "She can see you. That is fine while your hands are empty.",
            "Walk around. Move the mouse to look.",
            "Hold to sneak. She can hear normal steps nearby.",
            "Open your notebook. The star shows where to go."
        };
        private static readonly float[] Longest = { 7f, 8f, 7f, 6f, 12f, 10f, 10f };

        private Tip _now = Tip.None;
        private float _shown, _gap = 1.2f, _pop, _walked, _turned, _sneaked;
        private Vector3 _lastPlace;
        private float _lastYaw;
        private Vector2 _home;

        private static int Seen { get { return PlayerPrefs.GetInt("THOL_Tips", 0); } set { PlayerPrefs.SetInt("THOL_Tips", value); } }
        private static bool Known(Tip t) { return (Seen & (1 << (int)t)) != 0; }

        private void Awake()
        {
            _home = card.anchoredPosition;
            group.alpha = 0f;
            card.gameObject.SetActive(false);
        }

        private void Start()
        {
            _lastPlace = controller.transform.position;
            _lastYaw = controller.transform.eulerAngles.y;
        }

        private void Update()
        {
            // Kafe mempunyai arahannya sendiri.
            if (CafeDirector.Instance != null) return;
            float dt = Time.deltaTime;
            bool playing = gameManager.State == GameState.Playing;
            if (playing) Learn(dt);

            if (_now != Tip.None)
            {
                _shown += dt;
                Tip urgent = playing ? Next() : Tip.None;
                bool replaced = urgent < _now && urgent <= Tip.Seen && _shown > 0.6f;
                bool finished = _shown > Longest[(int)_now] || (_shown > 2.4f && Learned(_now)) || gameManager.State == GameState.Discovery;
                if (finished) Seen |= 1 << (int)_now;
                if (finished || replaced || gameManager.State == GameState.Ended) { _now = Tip.None; _gap = replaced ? 0f : 0.9f; }
            }
            else if (playing)
            {
                _gap -= dt;
                Tip next = _gap <= 0f || Next() <= Tip.Carry ? Next() : Tip.None;
                if (next != Tip.None && _pop <= 0f) Show(next);
            }

            _pop = Mathf.MoveTowards(_pop, _now != Tip.None && gameManager.State != GameState.Paused ? 1f : 0f, Time.unscaledDeltaTime * 3.6f);
            card.gameObject.SetActive(_pop > 0f);
            float back = 1f - Mathf.Pow(1f - _pop, 3f);
            group.alpha = back;
            card.anchoredPosition = _home + new Vector2(-70f * (1f - back), 0f);
        }

        private void Learn(float dt)
        {
            Vector3 p = controller.transform.position;
            _walked += Vector3.Distance(p, _lastPlace);
            _turned += Mathf.Abs(Mathf.DeltaAngle(_lastYaw, controller.transform.eulerAngles.y));
            _lastPlace = p;
            _lastYaw = controller.transform.eulerAngles.y;
            if (controller.IsCrouching) _sneaked += dt;
            if (notebook.IsOpen) Seen |= 1 << (int)Tip.Notebook;
        }

        private bool Learned(Tip t)
        {
            switch (t)
            {
                case Tip.Move: return _walked > 1.5f && _turned > 25f;
                case Tip.Sneak: return _sneaked > 0.6f;
                case Tip.Notebook: return notebook.IsOpen;
                case Tip.Alarm: return !Any(p => p.detector.CanSeePlayer);
                case Tip.Follow: return !Any(p => p.IsFollowing);
                default: return false;
            }
        }

        // Petunjuk paling penting yang belum pernah dilihat.
        private Tip Next()
        {
            for (Tip t = Tip.Alarm; t < Tip.None; t++) if (!Known(t) && Useful(t)) return t;
            return Tip.None;
        }

        private bool Useful(Tip t)
        {
            switch (t)
            {
                case Tip.Alarm: return Any(p => p.detector.IsAlarmed);
                case Tip.Follow: return Any(p => p.IsFollowing);
                case Tip.Carry: return interaction.HasItem;
                case Tip.Seen: return !interaction.HasItem && Any(p => p.detector.CanSeePlayer);
                case Tip.Sneak: return Known(Tip.Move);
                case Tip.Notebook: return Known(Tip.Sneak);
                default: return true;
            }
        }

        private bool Any(System.Predicate<PartnerStealthAI> test)
        {
            foreach (PartnerStealthAI p in dayCycle.partners) if (p.gameObject.activeSelf && test(p)) return true;
            return false;
        }

        private void Show(Tip t)
        {
            _now = t;
            _shown = 0f;
            string k = KeysShown[(int)t];
            key.SetActive(k != "");
            keyText.text = k;
            text.text = Lines[(int)t];
            GameAudio.Sfx("page", 0.4f, 0.05f);
        }

        // Dipanggil dari tetapan jika pemain mahu melihat semua petunjuk semula.
        public static void Forget() { Seen = 0; }
    }
}
