using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Paparan semasa bermain: objektif, bond, masa, meter syak, arahan dan dialog.
    public class GameHUD : MonoBehaviour
    {
        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public DayCycleManager dayCycle;
        public AlibiSystem alibiSystem;
        public PlayerInteraction playerInteraction;
        public Camera mainCamera;
        public GameObject hudPanel;

        [Header("Atas")]
        public Image dayTab;
        public Text dayNumber;
        public Text dayTitle;
        public Text objective;
        public Text bondText;
        public RectTransform bondLeft;
        public RectTransform bondRight;
        public Text timer;
        public Image timerIcon;

        [Header("Meter")]
        public SuspicionMeterUI karukoMeter;
        public SuspicionMeterUI rukaMeter;

        [Header("Tengah")]
        public GameObject reticle;
        public Image reticleRing;
        public Image holdRing;
        public GameObject prompt;
        public GameObject promptKey;
        public Text promptKeyText;
        public Text promptText;
        public GameObject spotted;
        public Image spottedCard;
        public Image spottedIcon;
        public Text spottedText;

        [Header("Interaktif")]
        [Tooltip("Susunan: Karuko, Ruka")]
        public SightArrow[] sightArrows;
        public NotebookMap notebook;
        public RectTransform dayCard;
        public Image stepTick;
        public RectTransform heldCard;
        public Text heldText;

        [Header("Dialog")]
        public LivePortrait subtitleFace;
        public GameObject subtitle;
        public Image subtitleTag;
        public Text subtitleName;
        public Text subtitleText;
        public float lettersPerSecond = 42f;

        [Header("Kesan Skrin")]
        public RawImage vignette;
        [Tooltip("Susunan: pintu almari, langsir, semak")]
        public GameObject[] hideOverlays;
        public float normalFov = 60f;
        public float dangerFov = 52f;
        public Color karukoColor = new Color(0.78f, 0.20f, 0.29f);
        public Color rukaColor = new Color(0.24f, 0.47f, 0.79f);
        public Color ink = new Color(0.17f, 0.11f, 0.15f);

        private string _line = "";
        private CharacterId _speaker;
        private float _letters;
        private int _lastBlip;
        private float _subtitleUntil;
        private bool _voiced;
        private float _pace;
        private float _subtitlePop;
        private Vector2 _subtitleHome;
        private int _lastStep;
        private float _tick;
        private float _heldPop;
        private string _lastObjective = "";
        private float _cinema;
        private readonly System.Collections.Generic.List<CanvasGroup> _fading = new System.Collections.Generic.List<CanvasGroup>();
        private float _objectivePop;

        private void Awake()
        {
            vignette.texture = BuildVignette();
            bool karuko = dayCycle.IsPresent(CharacterId.Karuko), ruka = dayCycle.IsPresent(CharacterId.Ruka);
            dayTab.color = karuko ? karukoColor : rukaColor;
            dayNumber.text = dayCycle.Day.dayNumber.ToString();
            dayTitle.text = dayCycle.Day.title;
            karukoMeter.gameObject.SetActive(karuko);
            rukaMeter.gameObject.SetActive(ruka);
            subtitle.SetActive(false);
            _subtitleHome = ((RectTransform)subtitle.transform).anchoredPosition;
            stepTick.gameObject.SetActive(false);
            foreach (PartnerStealthAI p in dayCycle.partners)
            {
                CharacterVisual actor = p.GetComponentInChildren<CharacterVisual>(true);
                (p.Id == CharacterId.Karuko ? karukoMeter : rukaMeter).actor = actor;
                sightArrows[(int)p.Id].partner = p;
            }
        }

        private void OnEnable()
        {
            gameManager.OnStateChanged += HandleState;
            foreach (PartnerStealthAI p in dayCycle.partners) p.OnSpeak += ShowLine;
            alibiSystem.OnReaction += ShowReaction;
        }

        private void OnDisable()
        {
            gameManager.OnStateChanged -= HandleState;
            foreach (PartnerStealthAI p in dayCycle.partners) p.OnSpeak -= ShowLine;
            alibiSystem.OnReaction -= ShowReaction;
        }

        private void HandleState(GameState state)
        {
            hudPanel.SetActive(state == GameState.Playing || state == GameState.Discovery || state == GameState.Alibi);
            if (state == GameState.Alibi) _subtitleUntil = 0f;
        }

        public void ShowLine(CharacterId id, string line) { Present(id, line, HeadOf(id)); }
        // Jawapan alibi disebut oleh potret, jadi suaranya tidak datang dari dalam bilik.
        private void ShowReaction(CharacterId id, string line) { Present(id, line, null); }

        private void Present(CharacterId id, string line, Transform from)
        {
            _speaker = id;
            _line = line;
            _letters = 0f;
            _lastBlip = -3;
            // Dengan suara, teks bergerak seiring rakaman. Tanpa suara, bunyi pendek dimainkan huruf demi huruf.
            float voice = GameAudio.Speak(id, line, from);
            _voiced = voice > 0f;
            _pace = _voiced ? Mathf.Clamp(line.Length / (voice * 0.8f), 14f, 70f) : lettersPerSecond;
            _subtitleUntil = Time.time + (_voiced ? Mathf.Max(voice + 0.9f, line.Length / _pace + 1.4f) : line.Length / _pace + 3.2f);
            subtitleName.text = id.ToString();
            subtitleTag.color = ColorOf(id);
            subtitleFace.id = id;
            _subtitlePop = 0f;
            (id == CharacterId.Karuko ? karukoMeter : rukaMeter).Speak(line, 24f);
        }

        private Transform HeadOf(CharacterId id)
        {
            foreach (PartnerStealthAI p in dayCycle.partners) if (p.Id == id) return p.headPivot;
            return null;
        }

        private Color ColorOf(CharacterId id) { return id == CharacterId.Karuko ? karukoColor : rukaColor; }

        private void Update()
        {
            if (karukoMeter.gameObject.activeInHierarchy) karukoMeter.Refresh(suspicionSystem.karukoSuspicion);
            if (rukaMeter.gameObject.activeInHierarchy) rukaMeter.Refresh(suspicionSystem.rukaSuspicion);
            foreach (SightArrow a in sightArrows) a.Refresh(mainCamera.transform);
            UpdateTop();
            UpdateSteps();
            UpdateHeld();
            UpdatePrompt();
            UpdateSpotted();
            UpdateSubtitle();
            for (int i = 0; i < hideOverlays.Length; i++) hideOverlays[i].SetActive(playerInteraction.HideOverlay == i && gameManager.State != GameState.Ended && !gameManager.Cinema);
            UpdateDanger();
            UpdateCinema();
        }

        // Semasa reaksi ditunjukkan, hanya dialognya kekal di skrin.
        private void UpdateCinema()
        {
            float goal = gameManager.Cinema ? 1f : 0f;
            if (_cinema == goal) return;
            if (_fading.Count == 0)
                foreach (Transform t in hudPanel.transform)
                    if (t.gameObject != subtitle && t.GetComponent<CanvasGroup>() == null) _fading.Add(t.gameObject.AddComponent<CanvasGroup>());
            _cinema = Mathf.MoveTowards(_cinema, goal, Time.deltaTime * 5f);
            foreach (CanvasGroup g in _fading) g.alpha = 1f - _cinema;
        }

        private void UpdateTop()
        {
            // Dua hati bertemu di tengah apabila bond mencapai 100%.
            float half = Mathf.Clamp01(suspicionSystem.bondProgress / 100f) * 0.5f;
            bondLeft.anchorMax = new Vector2(half, 1f);
            bondRight.anchorMin = new Vector2(1f - half, 0f);
            bondText.text = "Bond " + Mathf.RoundToInt(suspicionSystem.bondProgress) + "%";

            int seconds = Mathf.CeilToInt(dayCycle.RemainingTime);
            timer.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
            bool hurry = seconds <= 30;
            timer.color = timerIcon.color = hurry ? Color.Lerp(karukoColor, ink, Mathf.PingPong(Time.time * 2f, 1f) * 0.5f) : ink;

            string now = CurrentObjective();
            if (now != _lastObjective) { _lastObjective = now; _objectivePop = 1f; }
            objective.text = now;
            _objectivePop = Mathf.MoveTowards(_objectivePop, 0f, Time.deltaTime * 1.2f);
            objective.color = Color.Lerp(new Color(ink.r, ink.g, ink.b, 0.8f), karukoColor, _objectivePop);
        }

        // Langkah siap: tanda betul muncul dan kad objektif melompat.
        private void UpdateSteps()
        {
            if (dayCycle.StepIndex != _lastStep) { _lastStep = dayCycle.StepIndex; _tick = 2f; UiBurst.Play(dayCard, RectTransformUtility.WorldToScreenPoint(null, stepTick.transform.position), new Color(0.55f, 0.85f, 0.62f), 10); }
            _tick = Mathf.MoveTowards(_tick, 0f, Time.deltaTime);
            stepTick.gameObject.SetActive(_tick > 0f);
            float t = Mathf.Clamp01((2f - _tick) / 0.3f);
            stepTick.rectTransform.localScale = Vector3.one * (_tick > 0f ? Mathf.Lerp(2.4f, 1f, 1f - Mathf.Pow(1f - t, 3f)) : 1f);
            Color c = stepTick.color;
            c.a = Mathf.Min(t, Mathf.Clamp01(_tick * 2f));
            stepTick.color = c;
            dayCard.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(_objectivePop * Mathf.PI));
        }

        // Peringatan barang di tangan, kerana dilihat memegangnya menaikkan syak.
        private void UpdateHeld()
        {
            EvidenceObject item = playerInteraction.HeldItem;
            _heldPop = Mathf.MoveTowards(_heldPop, item != null ? 1f : 0f, Time.deltaTime * 4f);
            heldCard.gameObject.SetActive(_heldPop > 0f);
            if (item != null)
            {
                int cut = item.prompt.IndexOf("Take ");
                heldText.text = "Holding " + (cut >= 0 ? item.prompt.Substring(cut + 5) : "something");
            }
            float back = 1f - Mathf.Pow(1f - _heldPop, 3f);
            heldCard.anchoredPosition = new Vector2(0f, Mathf.Lerp(-70f, 22f, back));
            heldCard.localRotation = Quaternion.Euler(0f, 0f, playerInteraction.IsPlacing ? Mathf.Sin(Time.time * 26f) * 1.2f : 0f);
        }

        private string CurrentObjective()
        {
            if (CafeDirector.Instance != null) return CafeDirector.Instance.Objective;
            if (gameManager.State == GameState.Discovery || dayCycle.CurrentStep == null) return "Act natural...";
            string count = dayCycle.Day.steps.Length > 1 ? "(" + (dayCycle.StepIndex + 1) + "/" + dayCycle.Day.steps.Length + ") " : "";
            return count + (playerInteraction.HasItem ? dayCycle.CurrentStep.placeObjective : dayCycle.CurrentStep.findObjective);
        }

        private void UpdatePrompt()
        {
            string text = playerInteraction.Prompt;
            // Semasa tangan sedang bekerja, arahan disembunyikan supaya gerakannya jelas kelihatan.
            bool show = !string.IsNullOrEmpty(text);
            prompt.SetActive(show && !playerInteraction.IsPlacing);
            reticle.SetActive(!playerInteraction.IsHidden);
            Color ring = reticleRing.color;
            ring.a = Mathf.MoveTowards(ring.a, show ? 0.9f : 0f, Time.deltaTime * 6f);
            reticleRing.color = ring;
            holdRing.fillAmount = playerInteraction.HoldProgress;
            if (!show) return;

            // Tukar "[E] Take" kepada ikon kekunci dan teks.
            int close = text.IndexOf(']');
            bool hasKey = text[0] == '[' && close > 0;
            promptKey.SetActive(hasKey);
            if (hasKey) promptKeyText.text = text.Substring(1, close - 1).ToUpper();
            promptText.text = hasKey ? text.Substring(close + 2) : text;
        }

        private void UpdateSpotted()
        {
            string watching = "", alarmed = "", following = "";
            foreach (PartnerStealthAI p in dayCycle.partners)
            {
                if (!p.gameObject.activeSelf) continue;
                if (p.detector.IsAlarmed) alarmed += (alarmed == "" ? "" : " and ") + p.Id;
                else if (p.IsFollowing) following += (following == "" ? "" : " and ") + p.Id;
                else if (p.detector.CanSeePlayer) watching += (watching == "" ? "" : " and ") + p.Id;
            }
            bool alarm = alarmed != "", chased = following != "";
            spotted.SetActive(alarm || chased || watching != "");
            if (!spotted.activeSelf) return;
            spottedText.text = alarm ? alarmed + (alarmed.Contains(" and ") ? " are watching you!" : " is watching you!")
                : chased ? following + (following.Contains(" and ") ? " are following you" : " is following you") : watching + " can see you";
            spottedCard.color = alarm ? karukoColor : new Color(1f, 0.97f, 0.94f, 0.95f);
            spottedText.color = spottedIcon.color = alarm ? Color.white : ink;
            spotted.transform.localScale = Vector3.one * (alarm ? 1.04f + 0.04f * Mathf.Sin(Time.time * 12f) : 1f);
        }

        private void UpdateSubtitle()
        {
            bool show = _line != "" && Time.time < _subtitleUntil && gameManager.State != GameState.Alibi;
            subtitle.SetActive(show);
            if (!show) return;

            // Kad dialog melantun masuk, dan bergegar jika dia menjerit.
            _subtitlePop = Mathf.MoveTowards(_subtitlePop, 1f, Time.deltaTime * 4.5f);
            float back = 1f + 2f * Mathf.Pow(_subtitlePop - 1f, 3f) + Mathf.Pow(_subtitlePop - 1f, 2f);
            RectTransform box = (RectTransform)subtitle.transform;
            bool loud = _line.IndexOf('!') >= 0 && _letters < _line.Length;
            box.anchoredPosition = _subtitleHome + new Vector2(loud ? Mathf.Sin(Time.time * 55f) * 2.5f : 0f, -60f * (1f - back));
            box.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, back);

            _letters += _pace * Time.deltaTime;
            int count = Mathf.Min(_line.Length, Mathf.FloorToInt(_letters));
            subtitleText.text = _line.Substring(0, count);
            if (!_voiced && count < _line.Length && count - _lastBlip >= 3 && count > 0 && char.IsLetter(_line[count - 1]))
            {
                _lastBlip = count;
                GameAudio.VoiceBlip(_speaker);
            }
        }

        private void UpdateDanger()
        {
            float danger = gameManager.State == GameState.Ended || gameManager.State == GameState.Title ? 0f : Mathf.InverseLerp(55f, 95f, suspicionSystem.Highest);
            float pulse = 1f - 0.2f * Mathf.PingPong(Time.time * 2f, 1f);
            Color tint = suspicionSystem.karukoSuspicion >= suspicionSystem.rukaSuspicion ? karukoColor : rukaColor;
            vignette.color = new Color(tint.r * 0.85f, tint.g * 0.85f, tint.b * 0.85f, danger * pulse * 0.85f);
            mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, Mathf.Lerp(normalFov, dangerFov, danger), Time.deltaTime * 4f);
        }

        // Tekstur bulat: lutsinar di tengah, pekat di tepi.
        private static Texture2D BuildVignette()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
