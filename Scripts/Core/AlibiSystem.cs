using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    public enum AlibiContext { Placing, Carrying, Other }

    [Serializable]
    public class AlibiChoice
    {
        public string text;
        public float suspicionChange;
        public string reaction;

        public AlibiChoice(string text, float suspicionChange, string reaction)
        {
            this.text = text;
            this.suspicionChange = suspicionChange;
            this.reaction = reaction;
        }
    }

    [Serializable]
    public class AlibiQuestion
    {
        public CharacterId speaker;
        public AlibiContext context;
        [TextArea] public string line;
        public AlibiChoice[] choices;

        public AlibiQuestion(CharacterId speaker, AlibiContext context, string line, params AlibiChoice[] choices)
        {
            this.speaker = speaker;
            this.context = context;
            this.line = line;
            this.choices = choices;
        }
    }

    // Soalan bermasa apabila syak mencecah 85% (sekali sehari bagi setiap watak),
    // dan pusingan soalan terakhir pada Hari 6.
    public class AlibiSystem : MonoBehaviour
    {
        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public DayCycleManager dayCycle;
        public PlayerInteraction playerInteraction;

        [Header("Tetapan")]
        public float triggerThreshold = 85f;
        public float duration = 6f;
        public float timeoutPenalty = 15f;
        public float graceAfterAlibi = 3f;

        [Header("Dialog Umum")]
        public AlibiQuestion[] fallbackQuestions;

        [Header("Semakan Alibi Terakhir (Hari 6)")]
        public AlibiQuestion[] finaleQuestions;
        public int finaleBaseCount = 3;
        public float finaleDuration = 9f;
        public float finaleTimeoutPenalty = 30f;
        public float finaleStartSuspicion = 40f;
        public float finalePause = 3f;

        public AlibiQuestion Current { get; private set; }
        public AlibiChoice[] ShuffledChoices { get; private set; }
        public float TimeLeft { get; private set; }
        public float TimeTotal { get; private set; }
        public float LastChange { get; private set; }
        // Jawapan yang dipilih, atau -1 jika masa tamat.
        public int LastChoice { get; private set; }
        public int FinaleTotal { get; private set; }
        public int FinaleNumber { get; private set; }
        public event Action<CharacterId, string> OnReaction;

        private Action _onFinalePassed;
        private float _nextQuestionIn;
        private bool InFinale { get { return _onFinalePassed != null; } }

        private void OnEnable() { suspicionSystem.OnSuspicionChanged += HandleSuspicion; }
        private void OnDisable() { suspicionSystem.OnSuspicionChanged -= HandleSuspicion; }

        private void HandleSuspicion(CharacterId id, float value)
        {
            if (InFinale || value < triggerThreshold || gameManager.State != GameState.Playing) return;
            if (!suspicionSystem.IsAlibiAvailable(id)) return;

            GameProgress.SetClue(dayCycle.Day.dayNumber, true);
            Debug.Log("[Alibi] " + id + " mula menyoal pemain. Syak: " + Mathf.RoundToInt(value) + "%");
            Ask(PickQuestion(id), duration);
        }

        private void Ask(AlibiQuestion question, float seconds)
        {
            Current = question;
            // Beri masa untuk mendengar soalan sebelum masa hampir tamat.
            seconds = Mathf.Max(seconds, GameAudio.VoiceLength(question.speaker, question.line) + 3.5f) + GameSettings.AnswerExtra;
            ShuffledChoices = Shuffle(question.choices);
            TimeLeft = TimeTotal = seconds;
            gameManager.BeginAlibi();
        }

        private void Update()
        {
            if (InFinale && gameManager.State == GameState.Discovery) { UpdateFinalePause(); return; }
            if (gameManager.State != GameState.Alibi) return;

            for (int i = 0; i < ShuffledChoices.Length; i++)
            {
                if (Keys.Down(KeyCode.Alpha1 + i) || Keys.Down(KeyCode.Keypad1 + i))
                {
                    Choose(i);
                    return;
                }
            }

            TimeLeft -= Time.deltaTime;
            if (TimeLeft > 0f) return;
            LastChoice = -1;
            string silence = Current.speaker == CharacterId.Karuko ? "...You're not even going to answer me?" : "Hey! Say something, idiot!";
            Resolve(InFinale ? finaleTimeoutPenalty : timeoutPenalty, silence);
        }

        public void Choose(int index)
        {
            if (gameManager.State != GameState.Alibi || index < 0 || index >= ShuffledChoices.Length) return;
            LastChoice = index;
            Resolve(ShuffledChoices[index].suspicionChange, ShuffledChoices[index].reaction);
        }

        private void Resolve(float change, string reaction)
        {
            // Selepas ini tiada lagi peluang kedua dengan watak ini untuk hari ini.
            CharacterId speaker = Current.speaker;
            LastChange = change;
            suspicionSystem.UseAlibi(speaker);
            foreach (PartnerStealthAI p in dayCycle.partners) p.detector.Suppress(graceAfterAlibi);

            gameManager.EndAlibi(InFinale ? GameState.Discovery : GameState.Playing);
            if (OnReaction != null) OnReaction(speaker, reaction);
            _nextQuestionIn = Mathf.Max(finalePause, GameAudio.VoiceLeft + 0.6f);
            Debug.Log("[Alibi] Jawapan diterima oleh " + speaker + ". Perubahan syak: " + change);
            suspicionSystem.ApplyRawChange(speaker, change);
        }

        // ---------- Pusingan akhir ----------

        public void BeginFinale(Action onPassed)
        {
            _onFinalePassed = onPassed;
            FinaleNumber = 0;

            // Setiap petunjuk yang tertinggal pada hari sebelumnya menambah satu soalan.
            FinaleTotal = Mathf.Min(finaleBaseCount + GameProgress.CountCluesBefore(dayCycle.Day.dayNumber), finaleQuestions.Length);
            foreach (CharacterId id in new[] { CharacterId.Karuko, CharacterId.Ruka })
            {
                suspicionSystem.UseAlibi(id);
                suspicionSystem.ApplyRawChange(id, Mathf.Max(0f, finaleStartSuspicion - suspicionSystem.Get(id)));
            }
            _nextQuestionIn = 1f;
            Debug.Log("[Alibi] Semakan terakhir bermula. Bilangan soalan: " + FinaleTotal);
        }

        private void UpdateFinalePause()
        {
            _nextQuestionIn -= Time.deltaTime;
            if (_nextQuestionIn > 0f) return;

            if (FinaleNumber >= FinaleTotal)
            {
                Action passed = _onFinalePassed;
                _onFinalePassed = null;
                passed();
                return;
            }
            FinaleNumber++;
            Ask(finaleQuestions[FinaleNumber - 1], finaleDuration);
        }

        // ---------- Pemilihan soalan ----------

        private AlibiQuestion PickQuestion(CharacterId id)
        {
            AlibiContext context = AlibiContext.Other;
            if (playerInteraction.IsPlacing) context = AlibiContext.Placing;
            else if (playerInteraction.HasItem) context = AlibiContext.Carrying;

            foreach (AlibiQuestion q in dayCycle.Day.questions)
                if (q.speaker == id && q.context == context) return q;

            // Pilih soalan umum secara rawak bagi watak ini.
            List<AlibiQuestion> pool = new List<AlibiQuestion>();
            foreach (AlibiQuestion q in fallbackQuestions) if (q.speaker == id) pool.Add(q);
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        // Susunan jawapan dirawak supaya pemain perlu membaca, bukan menghafal.
        private static AlibiChoice[] Shuffle(AlibiChoice[] source)
        {
            AlibiChoice[] result = (AlibiChoice[])source.Clone();
            for (int i = result.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                AlibiChoice temp = result[i];
                result[i] = result[j];
                result[j] = temp;
            }
            return result;
        }
    }
}
