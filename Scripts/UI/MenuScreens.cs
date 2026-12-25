using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Skrin tajuk, kad hari, jeda, tetapan dan keputusan.
    public class MenuScreens : MonoBehaviour
    {
        public GameManager gameManager;
        public DayCycleManager dayCycle;
        public SuspicionSystem suspicionSystem;

        [Header("Tajuk")]
        public Text creditText;
        public Slider voiceSlider;
        public Text voiceValue;
        public LivePortrait titleKaruko;
        public LivePortrait titleRuka;
        public GameObject titleScreen;
        public Button continueButton;
        public Text continueText;
        public Text continueSub;
        public Button storyButton;
        public Button specialButton;
        public GameObject note;
        public Image noteHeart;
        public Text noteFrom;
        public Text noteText;
        public Button titleSettingsButton;
        public Button quitButton;
        public Button creditsButton;
        public GameObject creditsScreen;
        public Button creditsBackButton;
        public Button[] dayButtons;
        public GameObject[] dayLocks;
        public Text[] dayNumbers;
        public Image[] dayHearts;
        public GameObject[] dayGloss;
        public Color[] dayColors;
        public Color lockedColor = new Color(0.36f, 0.20f, 0.29f);
        public string[] dayTitles;
        public Text dayHint;

        [Header("Kad Hari")]
        public GameObject dayScreen;
        public Image dayArt;
        public LivePortrait dayPortraitA;
        public LivePortrait dayPortraitB;
        public Text dayLabel;
        public Text dayTitle;
        public Text dayBody;
        public Button startButton;
        public Button dayBackButton;

        [Header("Kesukaran")]
        public GameObject modeScreen;
        public Button easyButton;
        public Button normalButton;
        public Button modeBackButton;

        [Header("Jeda")]
        public GameObject pauseScreen;
        public Text pauseObjective;
        public Text pauseDay;
        public Text pauseDayWord;
        public Text pauseDayNumber;
        public Text pauseTime;
        [Tooltip("Susunan sama dengan ControlsGrid dalam HouseSceneBuilder.")]
        public Text[] pauseKeyTexts;
        public Text pauseBond;
        public Image pauseStamp;
        [Tooltip("Susunan: Karuko, Ruka, kedua-duanya")]
        public Sprite[] stamps;
        public Image pauseSide;
        public LivePortrait pausePortraitA;
        public LivePortrait pausePortraitB;
        public Text pauseLine;
        public Text pauseSpeaker;
        public Image pauseSpeakerTag;
        public Button resumeButton;
        public Button restartButton;
        public Button pauseSettingsButton;
        public Button toTitleButton;

        [Header("Tetapan")]
        public GameObject settingsScreen;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Slider sensitivitySlider;
        public Text musicValue;
        public Text sfxValue;
        public Text sensitivityValue;
        public Button settingsBackButton;
        public UiChoice difficultyChoice;
        public UiChoice qualityChoice;
        public UiChoice screenChoice;
        public UiChoice swayChoice;
        public Text settingsNote;

        [Header("Keputusan")]
        public GameObject endScreen;
        public Image endArt;
        public LivePortrait endPortraitA;
        public LivePortrait endPortraitB;
        public Text endTitle;
        public Text endBody;
        public GameObject endBond;
        public RectTransform endBondLeft;
        public RectTransform endBondRight;
        public Text endBondText;
        public Button nextButton;
        public Text nextText;
        public Button replayButton;

        [Header("Warna")]
        public Color karukoColor = new Color(0.78f, 0.20f, 0.29f);
        public Color rukaColor = new Color(0.24f, 0.47f, 0.79f);
        public Color bothColor = new Color(0.48f, 0.32f, 0.52f);

        [Header("Pudar")]
        public Image fade;

        private float _fade = 1f;
        private float _bondShown;
        private float _bondTarget;
        private float _lateVoiceIn;
        private float _nextSample;

        public const string KarukoGone = "So that's what you were hiding from me... darling.";
        public const string RukaGone = "I trusted you... Don't call me again.";
        private int _hoveredDay = -1;
        private float _nextTitleAct = 3f;

        private void Awake()
        {
            fade.gameObject.SetActive(true);
            titleScreen.SetActive(false);
            dayScreen.SetActive(false);
            pauseScreen.SetActive(false);
            settingsScreen.SetActive(false);
            endScreen.SetActive(false);
            creditsScreen.SetActive(false);
            modeScreen.SetActive(false);

            continueButton.onClick.AddListener(delegate { if (GameProgress.Started) gameManager.ShowIntro(); else OpenMode(); });
            storyButton.onClick.AddListener(OpenMode);
            easyButton.onClick.AddListener(delegate { PickMode(true); });
            normalButton.onClick.AddListener(delegate { PickMode(false); });
            modeBackButton.onClick.AddListener(CloseMode);
            dayBackButton.onClick.AddListener(gameManager.ToTitle);
            specialButton.onClick.AddListener(gameManager.SpecialMode);
            quitButton.onClick.AddListener(gameManager.Quit);
            titleSettingsButton.onClick.AddListener(OpenSettings);
            creditsButton.onClick.AddListener(OpenCredits);
            creditsBackButton.onClick.AddListener(CloseCredits);
            for (int i = 0; i < dayButtons.Length; i++)
            {
                int day = i + 1;
                dayButtons[i].onClick.AddListener(delegate { gameManager.SelectDay(day); });
            }
            startButton.onClick.AddListener(gameManager.StartDay);
            resumeButton.onClick.AddListener(gameManager.Resume);
            restartButton.onClick.AddListener(gameManager.Replay);
            toTitleButton.onClick.AddListener(gameManager.ToTitle);
            pauseSettingsButton.onClick.AddListener(OpenSettings);
            settingsBackButton.onClick.AddListener(CloseSettings);
            nextButton.onClick.AddListener(gameManager.Continue);
            replayButton.onClick.AddListener(gameManager.Replay);

            musicSlider.value = GameSettings.Music;
            sfxSlider.value = GameSettings.Sfx;
            sensitivitySlider.value = GameSettings.Sensitivity;
            voiceSlider.value = GameSettings.Voice;
            musicSlider.onValueChanged.AddListener(delegate(float v) { GameSettings.Music = v; ShowSettingValues(); });
            sfxSlider.onValueChanged.AddListener(delegate(float v) { GameSettings.Sfx = v; ShowSettingValues(); });
            sensitivitySlider.onValueChanged.AddListener(delegate(float v) { GameSettings.Sensitivity = v; ShowSettingValues(); });
            voiceSlider.onValueChanged.AddListener(delegate(float v) { GameSettings.Voice = v; ShowSettingValues(); SampleVoice(); });
            ShowSettingValues();
            difficultyChoice.OnPick += delegate(int i) { GameSettings.Easy = i == 0; ShowChoices(); };
            qualityChoice.OnPick += delegate(int i) { GameSettings.Quality = i; };
            screenChoice.OnPick += delegate(int i) { GameSettings.SetFullScreen(i == 0); };
            swayChoice.OnPick += delegate(int i) { GameSettings.Sway = i == 0; };
            ShowChoices();
        }

        private void ShowChoices()
        {
            difficultyChoice.Set(GameSettings.Easy ? 0 : 1);
            qualityChoice.Set(GameSettings.Quality);
            screenChoice.Set(Screen.fullScreen ? 0 : 1);
            swayChoice.Set(GameSettings.Sway ? 0 : 1);
            settingsNote.text = GameSettings.Easy ? "Easy: they get suspicious slowly and calm down faster. Extra time starts from the next day you play."
                : "Normal: they notice quickly, and the clock is strict.";
        }

        // Perdengarkan contoh semasa kelantangan suara dilaraskan.
        private void SampleVoice()
        {
            if (Time.unscaledTime < _nextSample) return;
            _nextSample = Time.unscaledTime + 1.2f;
            GameAudio.Speak(CharacterId.Karuko, "[tap 1]");
        }

        private void OnEnable() { gameManager.OnStateChanged += HandleState; gameManager.OnAskMode += OpenMode; }
        private void OnDisable() { gameManager.OnStateChanged -= HandleState; gameManager.OnAskMode -= OpenMode; }

        private void HandleState(GameState state)
        {
            titleScreen.SetActive(state == GameState.Title);
            dayScreen.SetActive(state == GameState.Intro);
            pauseScreen.SetActive(state == GameState.Paused);
            endScreen.SetActive(state == GameState.Ended);
            CloseSettings();
            CloseCredits();
            CloseMode();

            if (state == GameState.Title) FillTitle();
            else if (state == GameState.Intro) FillDay();
            else if (state == GameState.Ended) FillEnd();
            else if (state == GameState.Paused) FillPause();
        }

        private void Update()
        {
            _fade = Mathf.MoveTowards(_fade, 0f, Time.unscaledDeltaTime * 1.6f);
            fade.color = new Color(0.10f, 0.04f, 0.07f, _fade);
            fade.raycastTarget = false;

            if (endScreen.activeSelf)
            {
                _bondShown = Mathf.MoveTowards(_bondShown, _bondTarget, Time.unscaledDeltaTime * 22f);
                endBondLeft.anchorMax = new Vector2(_bondShown / 200f, 1f);
                endBondRight.anchorMin = new Vector2(1f - _bondShown / 200f, 0f);
                endBondText.text = "Bond " + Mathf.RoundToInt(_bondShown) + "%";
            }

            if (_lateVoiceIn > 0f)
            {
                _lateVoiceIn -= Time.unscaledDeltaTime;
                bool karuko = gameManager.Outcome == GameOutcome.LoseKarukoCaught;
                if (_lateVoiceIn <= 0f && endScreen.activeSelf) GameAudio.Speak(karuko ? CharacterId.Karuko : CharacterId.Ruka, karuko ? KarukoGone : RukaGone);
            }
            if (titleScreen.activeSelf && !creditsScreen.activeSelf && !modeScreen.activeSelf) UpdateTitle();
            if (settingsScreen.activeSelf && Keys.Down(KeyCode.Escape)) CloseSettings();
            if (creditsScreen.activeSelf && Keys.Down(KeyCode.Escape)) CloseCredits();
            if (modeScreen.activeSelf)
            {
                if (Keys.Down(KeyCode.Escape)) CloseMode();
                else if (Keys.Number(1)) PickMode(true);
                else if (Keys.Number(2)) PickMode(false);
            }
        }

        // ---------- Kesukaran ----------

        private void OpenMode() { GameAudio.Sfx("ui_click"); modeScreen.SetActive(true); gameManager.MenuOpen = true; }

        private void CloseMode()
        {
            if (!modeScreen.activeSelf) return;
            modeScreen.SetActive(false);
            gameManager.CloseMenuNextFrame();
        }

        private void PickMode(bool easy)
        {
            if (SceneFader.Busy) return;
            GameSettings.Easy = easy;
            PlayerPrefs.Save();
            gameManager.StoryMode();
        }

        // ---------- Tajuk ----------

        // Gadis pada hari yang disentuh kursor akan melambai. Jika dibiarkan, mereka bergerak sendiri.
        private void UpdateTitle()
        {
            int hovered = -1;
            for (int i = 0; i < dayButtons.Length; i++) if (dayButtons[i].GetComponent<UiButton>().Hovered) hovered = i;
            if (hovered != _hoveredDay)
            {
                _hoveredDay = hovered;
                dayHint.text = hovered >= 0 ? "Day " + (hovered + 1) + ", " + dayTitles[hovered] : "Choose a day";
                bool both = hovered == dayButtons.Length - 1;
                if (hovered >= 0 && (both || hovered % 2 == 0)) Greet(CharacterId.Karuko);
                if (hovered >= 0 && (both || hovered % 2 == 1)) Greet(CharacterId.Ruka);
            }
            _nextTitleAct -= Time.unscaledDeltaTime;
            if (_nextTitleAct > 0f) return;
            _nextTitleAct = Random.Range(4f, 7f);
            CharacterId id = Random.value < 0.5f ? CharacterId.Karuko : CharacterId.Ruka;
            PortraitStage stage = PortraitStage.Get(id);
            if (stage == null || stage.IsActing) return;
            int pick = Random.Range(0, 3);
            if (id == CharacterId.Karuko) stage.Act(pick == 0 ? BodyPose.HairTuck : pick == 1 ? BodyPose.Cheek : BodyPose.Clasp, pick == 2 ? Expression.Smile : Expression.Tender, 2.8f);
            else stage.Act(pick == 0 ? BodyPose.Stretch : pick == 1 ? BodyPose.Crossed : BodyPose.BothHips, pick == 0 ? Expression.Happy : pick == 1 ? Expression.Pout : Expression.Smirk, 2.8f);
        }

        private static void Greet(CharacterId id)
        {
            PortraitStage stage = PortraitStage.Get(id);
            if (stage != null) stage.Act(id == CharacterId.Karuko ? BodyPose.Wave : BodyPose.WaveLeft, id == CharacterId.Karuko ? Expression.Happy : Expression.Smile, 1.7f);
        }

        private static void Scene(CharacterId id, BodyPose pose, Expression look, Emote icon = Emote.None)
        {
            PortraitStage stage = PortraitStage.Get(id);
            if (stage == null) return;
            stage.ClearAct();
            stage.SetScene(pose, look);
            if (icon != Emote.None) stage.emote.Show(icon, 3f);
        }

        private void FillTitle()
        {
            Scene(CharacterId.Karuko, BodyPose.HandsBack, Expression.Smile);
            Scene(CharacterId.Ruka, BodyPose.HandHip, Expression.Smirk);
            creditText.text = GameAudio.VoiceCredit;
            int unlocked = GameProgress.UnlockedDay;
            bool started = GameProgress.Started;
            continueText.text = started ? "Continue" : "Story Mode";
            continueSub.text = started ? "Day " + GameProgress.CurrentDay + ", " + (GameProgress.Part > 0 ? "at home" : dayTitles[GameProgress.CurrentDay - 1]) : "Start from the very beginning";
            dayHint.text = "Choose a day";
            storyButton.gameObject.SetActive(started);
            // Sebelum permainan bermula, sampul itu sendiri ialah Story Mode: naikkan baris lain supaya tiada ruang kosong.
            PanelIntro layout = titleScreen.GetComponent<PanelIntro>();
            float up = started ? 0f : 64f;
            layout.Rehome((RectTransform)specialButton.transform, -646f + up);
            foreach (Button b in new[] { titleSettingsButton, creditsButton, quitButton }) layout.Rehome((RectTransform)b.transform, -714f + up);
            ShowNote();
            for (int i = 0; i < dayButtons.Length; i++)
            {
                bool open = i < unlocked;
                dayButtons[i].interactable = open;
                dayLocks[i].SetActive(!open);
                dayNumbers[i].gameObject.SetActive(open);
                dayGloss[i].SetActive(open);
                dayHearts[i].color = open ? dayColors[i] : lockedColor;
            }
        }

        // Mesej telefon selepas Special Mode, dipaparkan sekali sahaja.
        private void ShowNote()
        {
            string text = DateMemory.Note;
            note.SetActive(text != "");
            if (text == "") return;
            bool karuko = DateMemory.NoteFrom == CharacterId.Karuko;
            noteHeart.color = karuko ? karukoColor : rukaColor;
            noteFrom.text = karuko ? "Karuko" : "Ruka";
            noteText.text = text;
            DateMemory.ClearNote();
            GameAudio.Sfx("phone", 0.8f);
        }

        // ---------- Kad hari dan keputusan ----------

        private void FillDay()
        {
            DaySetup day = dayCycle.Day;
            dayLabel.text = "Day " + day.dayNumber + PartName(day);
            dayTitle.text = day.title;
            dayBody.text = day.intro;
            dayLabel.color = Tint();
            SetArt(dayArt, dayPortraitA, dayPortraitB);
            Scene(CharacterId.Karuko, BodyPose.HandsFront, Expression.Smile);
            Scene(CharacterId.Ruka, BodyPose.Crossed, Expression.Neutral);
        }

        // Hari 5 ada dua babak: di sekolah, kemudian di rumah.
        private static string PartName(DaySetup day) { return GameProgress.PartsOf(day.dayNumber) < 2 ? "" : day.part == 0 ? ", after school" : ", at home"; }

        // ---------- Jeda ----------

        private static readonly string[] KarukoCalm = { "Where are you going, darling?", "Take your time. I can wait.", "Come back soon. I am counting." };
        private static readonly string[] KarukoWary = { "You look nervous, darling.", "Stopping now? How strange." };
        private static readonly string[] RukaCalm = { "What, tired already?", "I'm not bored! ...Hurry up.", "Drink some water, dummy." };
        private static readonly string[] RukaWary = { "Hey. Why did you stop?", "You're hiding something. I knew it!" };

        private void FillPause()
        {
            DaySetup day = dayCycle.Day;
            pauseDay.text = day.title;
            pauseDayNumber.text = day.dayNumber.ToString();
            pauseObjective.text = CafeDirector.Instance != null ? CafeDirector.Instance.Objective : dayCycle.CurrentStep == null ? "Act natural..." : FindObjectOfType<PlayerInteraction>().HasItem ? dayCycle.CurrentStep.placeObjective : dayCycle.CurrentStep.findObjective;
            // Di kafe, E digunakan untuk perkara yang berbeza.
            if (CafeDirector.Instance != null)
            {
                pauseKeyTexts[4].text = "Take her hand";
                pauseKeyTexts[5].text = "Serve or blindfold";
            }
            int seconds = Mathf.CeilToInt(dayCycle.RemainingTime);
            pauseTime.text = (seconds / 60) + ":" + (seconds % 60).ToString("00") + " left";
            pauseBond.text = "Bond " + Mathf.RoundToInt(suspicionSystem.bondProgress) + "%";

            bool k = dayCycle.IsPresent(CharacterId.Karuko), r = dayCycle.IsPresent(CharacterId.Ruka);
            pauseStamp.sprite = stamps[k && r ? 2 : k ? 0 : 1];
            pauseDayWord.color = pauseDayNumber.color = pauseSide.color = Tint();
            // Dia yang menunggu berkata sesuatu. Kata-katanya berubah jika dia sudah mula curiga.
            bool wk = suspicionSystem.karukoSuspicion >= 45f, wr = suspicionSystem.rukaSuspicion >= 45f;
            Scene(CharacterId.Karuko, wk ? BodyPose.HandsFront : BodyPose.HandsBack, wk ? Expression.Stare : Expression.Smile);
            Scene(CharacterId.Ruka, wr ? BodyPose.BothHips : BodyPose.Crossed, wr ? Expression.Angry : Expression.Smirk);
            bool karuko = k && (!r || Random.value < 0.5f);
            // Yang bercakap berdiri di hadapan, dekat dengan belon katanya.
            pausePortraitA.id = karuko ? CharacterId.Karuko : CharacterId.Ruka;
            pausePortraitB.id = karuko ? CharacterId.Ruka : CharacterId.Karuko;
            pausePortraitB.gameObject.SetActive(k && r);
            ((RectTransform)pausePortraitA.transform).anchoredPosition = k && r ? new Vector2(-170f, -310f) : new Vector2(80f, -236f);
            ((RectTransform)pausePortraitB.transform).anchoredPosition = new Vector2(236f, -290f);
            string[] lines = karuko ? (wk ? KarukoWary : KarukoCalm) : wr ? RukaWary : RukaCalm;
            pauseLine.text = lines[Random.Range(0, lines.Length)];
            pauseSpeaker.text = karuko ? "Karuko" : "Ruka";
            pauseSpeakerTag.color = karuko ? karukoColor : rukaColor;
        }

        private Color Tint()
        {
            bool k = dayCycle.IsPresent(CharacterId.Karuko), r = dayCycle.IsPresent(CharacterId.Ruka);
            return k && r ? bothColor : k ? karukoColor : rukaColor;
        }

        private void SetArt(Image art, LivePortrait a, LivePortrait b)
        {
            bool k = dayCycle.IsPresent(CharacterId.Karuko), r = dayCycle.IsPresent(CharacterId.Ruka);
            art.color = Tint();
            a.id = k ? CharacterId.Karuko : CharacterId.Ruka;
            b.id = CharacterId.Ruka;
            b.gameObject.SetActive(k && r);
            ((RectTransform)a.transform).anchoredPosition = new Vector2(k && r ? -115f : 0f, -10f);
            ((RectTransform)b.transform).anchoredPosition = new Vector2(112f, -120f);
        }

        private void FillEnd()
        {
            GameOutcome o = gameManager.Outcome;
            bool won = o == GameOutcome.DayComplete || o == GameOutcome.TrueEnding;
            SetArt(endArt, endPortraitA, endPortraitB);
            if (won)
            {
                Scene(CharacterId.Karuko, BodyPose.Clasp, Expression.Happy, Emote.Heart);
                // Tangan terangkat akan menutup muka Karuko jika kedua-duanya dalam satu bingkai.
                Scene(CharacterId.Ruka, dayCycle.IsPresent(CharacterId.Karuko) ? BodyPose.HandHip : BodyPose.Cheer, Expression.Happy, Emote.Sparkle);
            }
            else
            {
                Scene(CharacterId.Karuko, BodyPose.HandsFront, o == GameOutcome.LoseKarukoCaught ? Expression.Hollow : Expression.Wary, o == GameOutcome.LoseKarukoCaught ? Emote.Gloom : Emote.None);
                Scene(CharacterId.Ruka, o == GameOutcome.LoseRukaCaught ? BodyPose.None : BodyPose.Crossed, o == GameOutcome.LoseRukaCaught ? Expression.Sad : Expression.Pout);
            }
            endBond.SetActive(won);
            // Kata-kata terakhirnya kedengaran selepas bunyi kalah.
            _lateVoiceIn = o == GameOutcome.LoseKarukoCaught || o == GameOutcome.LoseRukaCaught ? 1.5f : 0f;
            _bondTarget = suspicionSystem.bondProgress;
            _bondShown = Mathf.Max(0f, _bondTarget - dayCycle.Day.bondReward);
            replayButton.gameObject.SetActive(won);
            nextText.text = o == GameOutcome.DayComplete ? (gameManager.HasNextPart ? "Go home" : "Next day") : o == GameOutcome.TrueEnding ? "Continue" : "Try again";

            switch (o)
            {
                case GameOutcome.DayComplete: Message(gameManager.HasNextPart ? "One card delivered" : "Day " + dayCycle.Day.dayNumber + " complete", dayCycle.Day.completeText); break;
                case GameOutcome.TrueEnding: Message("No more secrets", dayCycle.Day.completeText); break;
                case GameOutcome.LoseTimeOut: Message("Out of time", "The day is over and the plan never came together."); break;
                case GameOutcome.LoseRukaCaught: Message("It's over", "\"" + RukaGone + "\"\n\nRuka leaves without looking back."); break;
                default: Message("She knows", "\"" + KarukoGone + "\"\n\nKaruko quietly locks the front door."); break;
            }
        }

        private void Message(string title, string body) { endTitle.text = title; endBody.text = body; }

        // ---------- Tetapan ----------

        private void OpenCredits() { creditsScreen.SetActive(true); gameManager.MenuOpen = true; }

        private void CloseCredits()
        {
            if (!creditsScreen.activeSelf) return;
            creditsScreen.SetActive(false);
            gameManager.CloseMenuNextFrame();
        }

        private void OpenSettings() { ShowChoices(); settingsScreen.SetActive(true); gameManager.MenuOpen = true; }

        private void CloseSettings()
        {
            if (settingsScreen.activeSelf) PlayerPrefs.Save();
            settingsScreen.SetActive(false);
            gameManager.CloseMenuNextFrame();
        }

        private void ShowSettingValues()
        {
            musicValue.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
            sfxValue.text = Mathf.RoundToInt(GameSettings.Sfx * 100f) + "%";
            voiceValue.text = Mathf.RoundToInt(GameSettings.Voice * 100f) + "%";
            sensitivityValue.text = Mathf.RoundToInt(GameSettings.Sensitivity * 100f) + "%";
        }
    }
}
