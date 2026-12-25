using System.Collections;
using UnityEngine;

namespace TwoHearts
{
    // Hari 6 di kafe. Dua meja, dua gadis, dan kedua-duanya menyangka hanya dia yang dijemput.
    // Di sini meter syak bermaksud "ke mana awak pergi?": ia naik apabila dia ditinggalkan.
    public class CafeDirector : MonoBehaviour
    {
        public static CafeDirector Instance { get; private set; }

        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public PlayerInteraction interaction;
        public FirstPersonController player;
        public CafeGuest karuko;
        public CafeGuest ruka;

        [Header("Barang")]
        public EvidenceObject[] cakes;
        public EvidenceObject[] ribbons;
        [Tooltip("Pinggan kek di atas meja masing-masing. Susunan: Karuko, Ruka.")]
        public GameObject[] servedCakes;

        [Header("Kejutan")]
        public Transform banner;
        public ParticleSystem[] confetti;
        public Light partyLight;

        [Header("Kesabaran")]
        public float waitingRate = 1.4f;
        public float blindRate = 1.6f;
        public float callMultiplier = 1.8f;
        public float talkRelief = 15f;
        public float nearDistance = 2.4f;
        public float callEvery = 16f;

        [Header("Memimpin")]
        public float leadSpeed = 0.55f;
        public float hearingDistance = 3f;
        public float hearingRate = 14f;

        [Header("Dialog")]
        public string[] karukoCalls;
        public string[] rukaCalls;
        public string[] karukoTalk;
        public string[] rukaTalk;
        public string[] karukoBlindTalk;
        public string[] rukaBlindTalk;

        private CafeGuest _leading;
        private float _nextCall;
        private float _nextTalkLine;
        private float _nextHearLine;
        private int _talkIndex;
        private float _hold;
        private int _holdFrame = -1;
        private bool _revealed;

        private bool BothServed { get { return karuko.Served && ruka.Served; } }
        private bool BothBlind { get { return karuko.Blindfolded && ruka.Blindfolded; } }
        private bool BothAtParty { get { return karuko.AtParty && ruka.AtParty; } }

        private void Awake()
        {
            Instance = this;
            banner.localScale = new Vector3(1f, 0.04f, 1f);
            partyLight.enabled = false;
            foreach (EvidenceObject r in ribbons) r.GetComponent<Collider>().enabled = false;
            foreach (GameObject c in servedCakes) c.SetActive(false);
            _nextCall = callEvery * 0.8f;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private CafeGuest Other(CafeGuest g) { return g == karuko ? ruka : karuko; }

        private int Count(bool a, bool b) { return (a ? 1 : 0) + (b ? 1 : 0); }

        public string Objective
        {
            get
            {
                if (_revealed) return "No more hiding. Tell them the truth";
                if (!BothServed) return "Serve the cakes: strawberry for Karuko, chocolate for Ruka (" + Count(karuko.Served, ruka.Served) + "/2)";
                if (!BothBlind) return "Take the ribbons from the counter and cover their eyes (" + Count(karuko.Blindfolded, ruka.Blindfolded) + "/2)";
                if (_leading != null) return "Lead " + _leading.Id + " to the party table" + (Other(_leading).AtParty ? "" : ". Stay away from " + Other(_leading).Id + ", she can hear you");
                if (!BothAtParty) return "Take each girl's hand and lead her to the party table (" + Count(karuko.AtParty, ruka.AtParty) + "/2)";
                return "Take off both blindfolds!";
            }
        }

        // ---------- Masa berjalan ----------

        private void Update()
        {
            if (_hold > 0f && _holdFrame < Time.frameCount - 1) _hold = Mathf.Max(0f, _hold - Time.deltaTime * 1.5f);
            if (gameManager.State != GameState.Playing || _revealed) return;

            player.speedScale = _leading != null ? leadSpeed : 1f;
            Wait(karuko);
            Wait(ruka);
            UpdateCalls();
            if (_leading != null) UpdateLeading();
        }

        private bool IsNear(CafeGuest g)
        {
            Vector3 d = player.transform.position - g.transform.position;
            d.y = 0f;
            return d.magnitude < nearDistance;
        }

        private void Wait(CafeGuest g)
        {
            if (g == _leading || g.IsEntering) { suspicionSystem.ApplyRawChange(g.Id, -2f * Time.deltaTime); return; }
            if (IsNear(g)) return;
            float rate = g.Blindfolded ? blindRate : waitingRate;
            if (g.AtParty) rate *= 0.5f;
            if (g.Calling) rate *= callMultiplier;
            suspicionSystem.AddSuspicion(g.Id, rate * Time.deltaTime);
        }

        // Sekali-sekala seorang daripada mereka memanggil. Berbual dengannya untuk menenangkannya.
        private void UpdateCalls()
        {
            if (BothBlind || karuko.Calling || ruka.Calling) return;
            _nextCall -= Time.deltaTime;
            if (_nextCall > 0f) return;
            _nextCall = callEvery * Random.Range(0.85f, 1.25f);
            CafeGuest g = suspicionSystem.karukoSuspicion >= suspicionSystem.rukaSuspicion ? karuko : ruka;
            if (IsNear(g)) return;
            g.Calling = true;
            GameAudio.Sfx("call", 0.8f);
            if (g == karuko) g.visual.Act(BodyPose.SitCheek, Expression.Sad, 2.4f, Emote.Dots);
            else g.visual.Act(BodyPose.Wave, Expression.Pout, 2.4f, Emote.Vein);
            g.ai.Say(Pick(g == karuko ? karukoCalls : rukaCalls));
        }

        private void UpdateLeading()
        {
            CafeGuest other = Other(_leading);
            if (other.AtParty || Vector3.Distance(_leading.transform.position, other.transform.position) > hearingDistance) return;
            suspicionSystem.AddSuspicion(other.Id, hearingRate * Time.deltaTime);
            if (Time.time < _nextHearLine) return;
            _nextHearLine = Time.time + 6f;
            other.visual.Act(BodyPose.Think, Expression.Wary, 2.5f, Emote.Question);
            other.ai.Say(other == karuko ? "I hear two people walking. Who is with you, darling?" : "Wait, whose footsteps are those?! There's two of you!");
        }

        private string Pick(string[] lines) { return lines[_talkIndex++ % lines.Length]; }

        // ---------- Dipanggil oleh PlayerInteraction setiap frame semasa menyasar ----------

        // Pulangkan arahan untuk dipaparkan. progress: 0 hingga 1 untuk bulatan tahan.
        public string Interact(CafeSpot spot, out float progress)
        {
            progress = 0f;
            if (_revealed) return "";
            return spot.guest == null ? UsePartyTable(ref progress) : UseGuest(spot.guest, ref progress);
        }

        private string UsePartyTable(ref float progress)
        {
            if (_leading != null)
            {
                // SeatLeading mengosongkan _leading, jadi arahan disediakan dahulu.
                string help = "[E] Help " + _leading.Id + " sit down";
                if (Keys.Down(KeyCode.E)) SeatLeading();
                return help;
            }
            if (!BothAtParty) return "";
            if (Hold(1.5f, ref progress)) Reveal();
            return "[Hold E] Take off both blindfolds";
        }

        private string UseGuest(CafeGuest g, ref float progress)
        {
            if (_leading != null) return "";
            if (g.AtParty) return UsePartyTable(ref progress);

            EvidenceObject item = interaction.HeldItem;
            if (item != null)
            {
                if (item.owner != g.Id) return "This one is for " + item.owner;
                if (!g.Served)
                {
                    if (Hold(0.8f, ref progress)) Serve(g);
                    return "[Hold E] Serve the cake";
                }
                if (Hold(2f, ref progress)) TieBlindfold(g);
                return "[Hold E] Cover her eyes with the ribbon";
            }

            if (BothBlind)
            {
                if (Keys.Down(KeyCode.E)) Lead(g);
                return "[E] Take " + g.Id + "'s hand";
            }

            if (Keys.Held(KeyCode.E)) Talk(g);
            return g.Calling ? "[Hold E] Answer " + g.Id : "[Hold E] Talk to " + g.Id;
        }

        private bool Hold(float seconds, ref float progress)
        {
            if (Keys.Down(KeyCode.E)) GameAudio.Sfx("rustle", 0.5f, 0.05f);
            if (Keys.Held(KeyCode.E)) { _hold += Time.deltaTime; _holdFrame = Time.frameCount; }
            progress = Mathf.Clamp01(_hold / seconds);
            if (_hold < seconds) return false;
            _hold = 0f;
            return true;
        }

        // ---------- Tindakan ----------

        public void Talk(CafeGuest g)
        {
            g.Calling = false;
            suspicionSystem.ApplyRawChange(g.Id, -talkRelief * Time.deltaTime);
            if (Time.time < _nextTalkLine) return;
            _nextTalkLine = Time.time + 4.5f;
            bool k = g == karuko;
            if (k) g.visual.Act(BodyPose.SitCheek, Expression.Tender, 3.6f, Emote.Heart);
            else g.visual.Act(BodyPose.Fidget, Expression.Shy, 3.6f, Emote.Sweat);
            g.ai.Say(Pick(g.Blindfolded ? (k ? karukoBlindTalk : rukaBlindTalk) : (k ? karukoTalk : rukaTalk)));
            _nextTalkLine = Mathf.Max(_nextTalkLine, Time.time + GameAudio.VoiceLeft + 1f);
        }

        public void Serve(CafeGuest g)
        {
            interaction.UseHeldItem();
            g.Served = true;
            g.Calling = false;
            servedCakes[g == karuko ? 0 : 1].SetActive(true);
            GameAudio.Sfx("plate", 0.9f);
            suspicionSystem.ApplyRawChange(g.Id, -30f);
            if (g == karuko) { g.visual.Act(BodyPose.Clasp, Expression.Happy, 2.2f, Emote.Sparkle); g.visual.Then(BodyPose.SitCheek, Expression.Tender, 3f, Emote.Heart); }
            else { g.visual.Act(BodyPose.Cheer, Expression.Happy, 2f, Emote.Sparkle); g.visual.Then(BodyPose.Crossed, Expression.Shy, 3f); }
            g.ai.Say(g == karuko ? "Strawberry. You remembered, darling. This is our first café date, isn't it?" : "D-double chocolate?! How did you know? ...I mean, it's just okay.");
            if (!BothServed) return;
            foreach (EvidenceObject r in ribbons) r.GetComponent<Collider>().enabled = true;
            Debug.Log("[Kafe] Kedua-dua kek sudah dihidang. Reben boleh diambil.");
        }

        public void TieBlindfold(CafeGuest g)
        {
            interaction.UseHeldItem();
            g.SetBlindfold(true);
            g.Calling = false;
            GameAudio.Sfx("ribbon", 0.9f);
            suspicionSystem.ApplyRawChange(g.Id, -20f);
            if (g == karuko) g.visual.Act(BodyPose.Clasp, Expression.Smile, 3f, Emote.Heart);
            else g.visual.Act(BodyPose.Shock, Expression.Blush, 3f, Emote.Exclaim);
            g.ai.Say(g == karuko ? "A surprise? Then I won't peek. I trust you." : "Wha- a blindfold?! F-fine! But this surprise had better be good!");
            Debug.Log("[Kafe] " + g.Id + " sudah ditutup mata.");
        }

        public void Lead(CafeGuest g)
        {
            _leading = g;
            g.StartFollowing();
            GameAudio.Sfx("pickup", 0.5f);
            g.ai.Say(g == karuko ? "Your hand is warm. Don't let go." : "D-don't walk too fast! And don't let go!");
        }

        public void SeatLeading()
        {
            CafeGuest g = _leading;
            _leading = null;
            player.speedScale = 1f;
            g.SitAtParty();
            GameAudio.Sfx("place", 0.7f);
            g.ai.Say(Other(g).AtParty ? (g == karuko ? "Is it time? ...Is someone breathing next to me?" : "Can I look now? ...Who's giggling?") : (g == karuko ? "I'll be good and wait right here." : "I'm counting to a hundred! Hurry up!"));
        }

        public void Reveal()
        {
            if (_revealed) return;
            _revealed = true;
            // Pemain dibawa ke hadapan meja supaya kedua-dua wajah kelihatan. Dia masih boleh menoleh.
            player.GlideTo(new Vector3(0f, player.transform.position.y, -1.66f), 180f, 11f, 1.1f);
            player.speedScale = 0f;
            gameManager.BeginSurprise();
            StartCoroutine(Surprise());
        }

        // Tunggu sehingga dialog habis disebut, sekurang-kurangnya selama yang diberi.
        private static IEnumerator WaitLine(float least)
        {
            float start = Time.time;
            while (Time.time - start < least || (GameAudio.VoiceLeft > 0f && Time.time - start < least + 7f)) yield return null;
            yield return new WaitForSeconds(0.25f);
        }

        private IEnumerator Surprise()
        {
            karuko.SetBlindfold(false);
            karuko.visual.Act(BodyPose.Shock, Expression.Shock, 2.4f, Emote.Exclaim, 0.2f);
            yield return new WaitForSeconds(0.35f);
            ruka.SetBlindfold(false);
            ruka.visual.Act(BodyPose.Shock, Expression.Shock, 2.4f, Emote.Exclaim, 0.2f);
            GameAudio.Sfx("surprise");
            partyLight.enabled = true;
            foreach (ParticleSystem p in confetti) p.Play();
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.8f)
            {
                // Sepanduk terbuka dan melantun sedikit di hujung.
                float s = 1f - Mathf.Pow(1f - t, 3f) * Mathf.Cos(t * 7f);
                banner.localScale = new Vector3(1f, Mathf.Max(0.04f, s), 1f);
                yield return null;
            }
            banner.localScale = Vector3.one;
            yield return new WaitForSeconds(1.1f);

            // Kedua-duanya menoleh serentak.
            karuko.ai.lookTarget = ruka.ai.headPivot;
            ruka.ai.lookTarget = karuko.ai.headPivot;
            karuko.visual.Act(BodyPose.SitLap, Expression.Curious, 3f, Emote.Question);
            yield return new WaitForSeconds(0.9f);
            ruka.visual.Act(BodyPose.Fists, Expression.Angry, 4.5f, Emote.Vein, 0.2f);
            ruka.ai.Say("Wh-what is SHE doing here?!");
            yield return WaitLine(3.4f);
            karuko.visual.Act(BodyPose.SitCheek, Expression.Smirk, 4.8f, Emote.Dots);
            ruka.visual.Act(BodyPose.Crossed, Expression.Pout, 4.8f);
            karuko.ai.Say("Darling... there are two chairs. Two gifts. And one cake for both of us.");
            yield return WaitLine(4.8f);
            karuko.ai.lookTarget = ruka.ai.lookTarget = null;
            gameManager.BeginFinale();
        }
    }
}
