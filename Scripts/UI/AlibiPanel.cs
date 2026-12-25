using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Skrin soal jawab: potret besar di satu sisi, soalan dan pilihan di sisi lain.
    public class AlibiPanel : MonoBehaviour
    {
        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public AlibiSystem alibiSystem;

        public GameObject root;
        public CanvasGroup group;
        public Image dim;
        public RectTransform portraitRect;
        public LivePortrait portrait;
        public RectTransform card;
        public Image nameTag;
        public Text nameText;
        public Text counter;
        public Text question;
        public RectTransform timeFill;
        public Image timeFillImage;
        public Button[] buttons;
        public Text[] buttonTexts;
        public Image[] buttonBacks;
        [Tooltip("Tanda betul atau salah di hujung setiap jawapan.")]
        public Image[] buttonMarks;
        public Sprite rightMark;
        public Sprite wrongMark;
        public Color answerColor = new Color(0.97f, 0.89f, 0.86f);
        public Color rightColor = new Color(0.70f, 0.90f, 0.74f);
        public Color wrongColor = new Color(0.96f, 0.62f, 0.62f);

        public Color karukoColor = new Color(0.78f, 0.20f, 0.29f);
        public Color rukaColor = new Color(0.24f, 0.47f, 0.79f);

        private float _slide;
        private float _side;
        private float _leave = -1f;
        private Vector2[] _buttonHome;
        private bool _karuko, _furious;
        private float _tremble;
        private string _fullQuestion = "";
        private float _letters;

        private void Awake()
        {
            root.SetActive(false);
            _buttonHome = new Vector2[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                _buttonHome[i] = ((RectTransform)buttons[i].transform).anchoredPosition;
                buttons[i].onClick.AddListener(delegate { alibiSystem.Choose(index); });
            }
        }

        private void OnEnable() { gameManager.OnStateChanged += HandleState; alibiSystem.OnReaction += HandleReaction; }
        private void OnDisable() { gameManager.OnStateChanged -= HandleState; alibiSystem.OnReaction -= HandleReaction; }

        // Tunjuk jawapan betul atau salah dan reaksinya, kemudian panel keluar.
        private void HandleReaction(CharacterId id, string line)
        {
            bool good = alibiSystem.LastChange < 0f;
            _leave = 0f;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool chosen = i == alibiSystem.LastChoice;
                buttonMarks[i].gameObject.SetActive(chosen);
                if (!chosen) continue;
                buttonBacks[i].color = good ? rightColor : wrongColor;
                buttonMarks[i].sprite = good ? rightMark : wrongMark;
                buttonMarks[i].color = good ? new Color(0.13f, 0.52f, 0.28f) : new Color(0.72f, 0.10f, 0.16f);
                if (good) UiBurst.Play(card, RectTransformUtility.WorldToScreenPoint(null, buttonMarks[i].transform.position), new Color(1f, 0.55f, 0.63f), 14);
            }
            GameAudio.Sfx(good ? "ui_start" : "ui_back", 0.8f);
            PortraitStage stage = portrait.Stage;
            if (stage == null) return;
            if (good) stage.Act(_karuko ? BodyPose.Cheek : BodyPose.Fidget, Expression.Blush, 2.5f, Emote.Heart);
            else stage.Act(_karuko ? BodyPose.None : BodyPose.Fists, _karuko ? Expression.Hollow : Expression.Angry, 2.5f, _karuko ? Emote.Gloom : Emote.Vein);
            stage.face.Talk(line, 24f);
        }

        private void HandleState(GameState state)
        {
            // Selepas menjawab, panel kekal sekejap (lihat HandleReaction).
            if (state == GameState.Ended) { root.SetActive(false); return; }
            if (state != GameState.Alibi) { if (root.activeSelf && _leave < 0f) _leave = 0f; return; }
            root.SetActive(true);
            _leave = -1f;
            group.interactable = group.blocksRaycasts = true;

            AlibiQuestion q = alibiSystem.Current;
            bool karuko = q.speaker == CharacterId.Karuko;
            bool finale = alibiSystem.FinaleTotal > 0;
            _karuko = karuko;
            _furious = !finale || suspicionSystem.Get(q.speaker) >= 60f;
            portrait.id = q.speaker;
            GameAudio.StopSpeech();
            GameAudio.Speak(q.speaker, q.line);
            if (portrait.Stage != null)
            {
                portrait.Stage.ClearAct();
                portrait.Stage.face.Talk(q.line, 24f);
            }
            nameTag.color = timeFillImage.color = karuko ? karukoColor : rukaColor;
            nameText.text = q.speaker.ToString();
            counter.text = finale ? "Final check " + alibiSystem.FinaleNumber + " of " + alibiSystem.FinaleTotal : "She wants an answer";
            _fullQuestion = q.line;
            _letters = 0f;
            question.text = "";
            for (int i = 0; i < buttons.Length; i++)
            {
                bool used = i < alibiSystem.ShuffledChoices.Length;
                buttons[i].gameObject.SetActive(used);
                buttonBacks[i].color = answerColor;
                buttonMarks[i].gameObject.SetActive(false);
                if (used) buttonTexts[i].text = alibiSystem.ShuffledChoices[i].text;
            }

            // Karuko muncul dari kiri, Ruka dari kanan.
            _side = karuko ? -1f : 1f;
            Anchor(portraitRect, new Vector2(karuko ? 0f : 1f, 0f));
            Anchor(card, new Vector2(karuko ? 1f : 0f, 0.5f));
            _slide = 0f;
            Layout();
        }

        private static void Anchor(RectTransform r, Vector2 a) { r.anchorMin = r.anchorMax = r.pivot = a; }

        private void Update()
        {
            if (!root.activeSelf) return;
            _slide = Mathf.MoveTowards(_slide, 1f, Time.deltaTime * 4f);
            if (_leave >= 0f)
            {
                _leave += Time.deltaTime;
                group.interactable = group.blocksRaycasts = false;
                if (_leave > 1.15f) { root.SetActive(false); return; }
            }
            else
            {
                float left = Mathf.Clamp01(alibiSystem.TimeLeft / alibiSystem.TimeTotal);
                timeFill.anchorMax = new Vector2(left, 1f);
                _tremble = Mathf.InverseLerp(0.4f, 0f, left);
                Listen(left);
            }
            _letters += Time.deltaTime * 70f;
            question.text = _fullQuestion.Substring(0, Mathf.Min(_fullQuestion.Length, (int)_letters));
            Layout();
        }

        // Dia memerhati jawapan yang disentuh kursor, dan semakin marah apabila masa hampir tamat.
        private void Listen(float left)
        {
            PortraitStage stage = portrait.Stage;
            if (stage == null) return;
            bool considering = false;
            foreach (Button b in buttons) if (b.GetComponent<UiButton>().Hovered) considering = true;
            if (_karuko)
            {
                Expression e = left < 0.35f ? Expression.Hollow : considering ? Expression.Curious : _furious ? Expression.Stare : Expression.Wary;
                stage.SetScene(considering ? BodyPose.Think : BodyPose.HandsFront, e);
            }
            else
            {
                Expression e = left < 0.35f || _furious && !considering ? Expression.Angry : considering ? Expression.Wary : Expression.Pout;
                stage.SetScene(left < 0.35f ? BodyPose.BothHips : BodyPose.Crossed, e);
            }
        }

        private void Layout()
        {
            float hidden = Mathf.Pow(1f - _slide, 3f);
            // Semasa keluar: kad pergi dahulu, potret kekal lebih lama untuk reaksi.
            float cardOut = _leave < 0f ? 0f : Mathf.Pow(Mathf.InverseLerp(0.45f, 0.75f, _leave), 2f);
            float faceOut = _leave < 0f ? 0f : Mathf.Pow(Mathf.InverseLerp(0.85f, 1.15f, _leave), 2f);
            portraitRect.anchoredPosition = new Vector2(-_side * 40f + _side * (hidden + faceOut) * 700f, -20f);
            Vector2 shake = _leave < 0f ? new Vector2(Mathf.Sin(Time.time * 47f), Mathf.Cos(Time.time * 39f)) * (3f * _tremble) : Vector2.zero;
            card.anchoredPosition = new Vector2(_side * 70f - _side * (hidden * 260f + cardOut * 1300f), 0f) + shake;
            card.localRotation = Quaternion.Euler(0f, 0f, -_side * 4f * (hidden + cardOut));
            group.alpha = Mathf.Clamp01(_slide * 2f);
            Color c = dim.color;
            c.a = 0.62f * (1f - Mathf.InverseLerp(0.2f, 0.9f, _leave));
            dim.color = c;
            for (int i = 0; i < buttons.Length; i++)
            {
                // Jawapan masuk satu demi satu.
                float t = Mathf.Clamp01(_slide * 1.9f - 0.3f * i);
                RectTransform r = (RectTransform)buttons[i].transform;
                r.anchoredPosition = _buttonHome[i] + new Vector2(-_side * 220f * Mathf.Pow(1f - t, 3f), 0f);
            }
        }
    }
}
