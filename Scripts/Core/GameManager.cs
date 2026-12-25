using System;
using System.Collections;
using UnityEngine;

namespace TwoHearts
{
    public enum GameState { Title, Intro, Playing, Alibi, Discovery, Paused, Ended }
    public enum GameOutcome { None, DayComplete, TrueEnding, LoseKarukoCaught, LoseRukaCaught, LoseTimeOut }

    // Satu-satunya pemilik keadaan permainan. Skrip lain hanya membaca State atau mendengar event.
    public class GameManager : MonoBehaviour
    {
        public const string HouseScene = "DayScene_House";
        public const string SchoolScene = "DayScene_School";
        public const string CafeScene = "DayScene_Cafe";
        public const string EndingScene = "Ending_Marriage";
        public const string PrologueScene = "Prologue";
        public const string SpecialScene = "Special_Date";

        public SuspicionSystem suspicionSystem;
        public DayCycleManager dayCycle;
        public AlibiSystem alibiSystem;

        public GameState State { get; private set; }
        public GameOutcome Outcome { get; private set; }
        // Benar jika hari ini masih bersambung di tempat lain (Hari 5: sekolah, kemudian rumah).
        public bool HasNextPart { get; private set; }
        public event Action<GameState> OnStateChanged;
        // Menu bertanya kesukaran dahulu sebelum Story Mode bermula.
        public event Action OnAskMode;

        // Benar semasa tetapan dibuka supaya kekunci tidak menekan menu di belakangnya.
        public bool MenuOpen { get; set; }
        private int _closeMenuFrame = -1;
        private GameState _stateBeforePause;
        private int _discoveriesLeft;
        // Kamera sedang menunjukkan reaksinya: kawalan pemain dan paparan disembunyikan.
        public bool Cinema { get; set; }

        private void Awake() { Time.timeScale = 1f; }

        private void OnEnable()
        {
            suspicionSystem.OnCaught += HandleCaught;
            dayCycle.OnTimeOut += HandleTimeOut;
        }

        private void OnDisable()
        {
            suspicionSystem.OnCaught -= HandleCaught;
            dayCycle.OnTimeOut -= HandleTimeOut;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (GameProgress.TitleSeen && dayCycle.WrongScene) { LoadDay(); return; }
            SetState(GameProgress.TitleSeen ? GameState.Intro : GameState.Title);
            GameProgress.TitleSeen = true;
        }

        // Tutup pada frame seterusnya supaya Esc yang sama tidak turut menutup menu jeda.
        public void CloseMenuNextFrame() { if (MenuOpen) _closeMenuFrame = Time.frameCount; }

        // Berhenti sendiri apabila pemain beralih ke tetingkap lain.
        private void OnApplicationFocus(bool focused)
        {
            if (focused || Application.isEditor) return;
            if (State == GameState.Playing || State == GameState.Discovery || State == GameState.Alibi) Pause();
        }

        private void Update()
        {
            if (SceneFader.Busy) return;
            if (MenuOpen)
            {
                if (_closeMenuFrame >= 0 && Time.frameCount > _closeMenuFrame) { MenuOpen = false; _closeMenuFrame = -1; }
                return;
            }

            switch (State)
            {
                case GameState.Title: UpdateTitle(); break;

                case GameState.Intro:
                    if (ContinuePressed()) StartDay();
                    else if (Keys.Down(KeyCode.Escape)) ToTitle();
                    break;

                case GameState.Alibi:
                    if (Keys.Down(KeyCode.Escape)) Pause();
                    break;

                case GameState.Playing:
                    suspicionSystem.Tick(Time.deltaTime);
                    dayCycle.Tick(Time.deltaTime);
                    if (State == GameState.Playing && Keys.Down(KeyCode.Escape)) Pause();
                    break;

                case GameState.Discovery:
                    if (Keys.Down(KeyCode.Escape)) Pause();
                    break;

                case GameState.Paused:
                    if (Keys.Down(KeyCode.Escape)) Resume();
                    else if (Keys.Down(KeyCode.R)) LoadDay();
                    else if (Keys.Down(KeyCode.T)) ToTitle();
                    break;

                case GameState.Ended:
                    if (Keys.Down(KeyCode.R)) Replay();
                    else if (ContinuePressed()) Continue();
                    break;
            }
        }

        private void UpdateTitle()
        {
            if (ContinuePressed()) { if (GameProgress.Started) ShowIntro(); else if (OnAskMode != null) OnAskMode(); else StoryMode(); return; }
            for (int d = 1; d <= GameProgress.UnlockedDay; d++)
            {
                if (!Keys.Down(KeyCode.Alpha0 + d)) continue;
                SelectDay(d);
                return;
            }
        }

        // ---------- Dipanggil oleh butang menu ----------

        public void ShowIntro() 
        {
            if (State != GameState.Title) return;
            GameAudio.Sfx("ui_start");
            if (dayCycle.WrongScene) LoadDay();
            else SetState(GameState.Intro);
        }
        public void StoryMode()
        {
            GameAudio.Sfx("ui_start");
            GameProgress.StartStory();
            SceneFader.Load(PrologueScene);
        }

        public void SpecialMode() { GameAudio.Sfx("ui_start"); SceneFader.Load(SpecialScene); }

        public void SelectDay(int day)
        {
            if (day > GameProgress.UnlockedDay) return;
            GameProgress.CurrentDay = day;
            LoadDay();
        }

        public void ToTitle() { GameProgress.TitleSeen = false; LoadDay(); }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void StartDay()
        {
            if (State != GameState.Intro) return;
            GameAudio.Sfx("day_start", 0.7f);
            // Petunjuk hari ini dipadam sekali sahaja, iaitu pada bahagian pertamanya.
            if (dayCycle.Day.part == 0) GameProgress.SetClue(dayCycle.Day.dayNumber, false);
            SetState(GameState.Playing);
            StartCoroutine(Opening(dayCycle.Day));
        }

        // Bunyi pembukaan hari, kemudian gadis itu bersungut sendirian selepas beberapa saat.
        private IEnumerator Opening(DaySetup day)
        {
            if (day.startSound != "") GameAudio.Sfx(day.startSound, 0.45f);
            if (day.openingLine == "") yield break;
            for (float t = 0f; t < 4.2f; t += State == GameState.Playing ? Time.deltaTime : 0f) yield return null;
            foreach (PartnerStealthAI p in dayCycle.partners)
            {
                if (!p.gameObject.activeSelf || GameAudio.IsSpeaking(p.Id)) continue;
                p.Say(day.openingLine);
                CharacterVisual actor = p.GetComponentInChildren<CharacterVisual>();
                if (actor != null && !p.IsWatching) actor.Act(BodyPose.BothHips, Expression.Pout, 2.6f, Emote.Vein);
                break;
            }
        }

        public void BeginAlibi() { if (State == GameState.Playing || State == GameState.Discovery) SetState(GameState.Alibi); }
        public void EndAlibi(GameState next) { if (State == GameState.Alibi) SetState(next); }

        // Satu langkah tugasan siap. Jika semua siap, watak akan menemui kejutan itu.
        public void CompleteStep()
        {
            if (State != GameState.Playing) return;
            if (!dayCycle.AdvanceStep())
            {
                Debug.Log("[Permainan] Langkah siap. Baki langkah: " + (dayCycle.Day.steps.Length - dayCycle.StepIndex));
                return;
            }

            Debug.Log("[Permainan] Semua langkah siap.");
            SetState(GameState.Discovery);
            _discoveriesLeft = dayCycle.Day.plans.Length;
            foreach (PartnerStealthAI p in dayCycle.partners)
            {
                PartnerPlan plan = dayCycle.Day.PlanFor(p.Id);
                if (plan != null) p.GoDiscover(plan.discoverPoint, plan.discoverLine, HandleDiscovered);
            }
        }

        // Hari 6: kejutan di kafe, kemudian soalan terakhir.
        public void BeginSurprise() { if (State == GameState.Playing) SetState(GameState.Discovery); }
        public void BeginFinale() { alibiSystem.BeginFinale(HandleFinalePassed); }

        private void HandleDiscovered()
        {
            _discoveriesLeft--;
            if (_discoveriesLeft > 0 || State == GameState.Ended) return;
            if (dayCycle.Day.isFinale) alibiSystem.BeginFinale(HandleFinalePassed);
            else FinishDay(GameOutcome.DayComplete);
        }

        private void HandleFinalePassed() { FinishDay(GameOutcome.TrueEnding); }

        private void FinishDay(GameOutcome outcome)
        {
            suspicionSystem.AddBond(dayCycle.Day.bondReward);
            End(outcome);
        }

        private void HandleCaught(CharacterId id)
        {
            End(id == CharacterId.Karuko ? GameOutcome.LoseKarukoCaught : GameOutcome.LoseRukaCaught);
        }

        private void HandleTimeOut() { End(GameOutcome.LoseTimeOut); }

        private void End(GameOutcome outcome)
        {
            if (State == GameState.Ended) return;
            Outcome = outcome;
            HasNextPart = outcome == GameOutcome.DayComplete && GameProgress.CompletePart(dayCycle.Day.dayNumber, dayCycle.Day.part);
            Debug.Log("[Permainan] Hari " + dayCycle.Day.dayNumber + " tamat. Keputusan: " + outcome);
            SetState(GameState.Ended);
        }

        // Main semula hari yang sama.
        public void Replay()
        {
            GameProgress.CurrentDay = dayCycle.Day.dayNumber;
            GameProgress.Part = dayCycle.Day.part;
            LoadDay();
        }

        // Teruskan ke hari seterusnya atau ke pengakhiran.
        public void Continue()
        {
            if (Outcome == GameOutcome.TrueEnding) { Time.timeScale = 1f; SceneFader.Load(EndingScene); }
            else if (Outcome == GameOutcome.DayComplete) LoadDay();
            else Replay();
        }

        private void Pause()
        {
            _stateBeforePause = State;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(_stateBeforePause);
        }

        private static void LoadDay()
        {
            Time.timeScale = 1f;
            SceneFader.Load(SceneOf(GameProgress.CurrentDay, GameProgress.Part));
        }

        public static string SceneOf(int day, int part)
        {
            if (day == GameProgress.TotalDays) return CafeScene;
            return day == 5 && part == 0 ? SchoolScene : HouseScene;
        }

        private static bool ContinuePressed()
        {
            return Keys.Confirm;
        }

        private void SetState(GameState next)
        {
            State = next;
            bool lockCursor = next == GameState.Playing || next == GameState.Discovery;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            if (OnStateChanged != null) OnStateChanged(next);
        }
    }
}
