using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    // Pusat semua muzik dan bunyi. Bunyi dipanggil dengan nama fail, contohnya GameAudio.Sfx("pickup").
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        [Header("Kosongkan jika tiada dalam scene (contoh: scene pengakhiran)")]
        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public DayCycleManager dayCycle;
        public AlibiSystem alibiSystem;

        [Header("Muzik")]
        public AudioClip titleMusic;
        public AudioClip karukoMusic;
        public AudioClip rukaMusic;
        public AudioClip finaleMusic;
        public AudioClip endingMusic;
        public AudioClip tensionLayer;
        public AudioClip winJingle;
        public AudioClip loseJingle;
        public AudioClip roomTone;

        [Header("Suara")]
        public VoiceBank voiceBank;

        [Header("Bunyi")]
        public AudioClip[] sounds;

        [Header("Lantai (x, z, lebar, panjang)")]
        public Rect[] tileAreas = new Rect[0];
        public Rect[] grassAreas = new Rect[0];

        private readonly Dictionary<string, AudioClip> _byName = new Dictionary<string, AudioClip>();
        private AudioSource _music, _tension, _room, _voice;
        // Beberapa punca bunyi, supaya nada satu bunyi tidak mengubah bunyi lain yang masih berbunyi.
        private readonly AudioSource[] _effects = new AudioSource[8];
        private int _nextEffect;
        private float _musicLevel, _tensionLevel;
        // Satu punca suara bagi setiap gadis. Suara dalam dunia mengikut kedudukan kepalanya.
        private readonly AudioSource[] _speech = new AudioSource[2];
        private readonly VoiceBank.Line[] _speechLine = new VoiceBank.Line[2];
        private readonly Transform[] _speechFrom = new Transform[2];
        private float _duck = 1f;
        private float _nextTick;
        private float _nextAlert, _nextSpotted;
        private bool _wasAlarmed, _wasSeen;

        private void Awake()
        {
            Instance = this;
            foreach (AudioClip c in sounds) if (c != null) _byName[c.name] = c;
            _music = Source(true);
            _tension = Source(true);
            _room = Source(true);
            for (int i = 0; i < _effects.Length; i++) _effects[i] = Source(false);
            _voice = Source(false);
            for (int i = 0; i < 2; i++)
            {
                GameObject mouth = new GameObject("Suara_" + (CharacterId)i);
                mouth.transform.SetParent(transform, false);
                _speech[i] = mouth.AddComponent<AudioSource>();
                _speech[i].playOnAwake = false;
                _speech[i].minDistance = 3f;
                _speech[i].maxDistance = 30f;
                _speech[i].rolloffMode = AudioRolloffMode.Linear;
                _speech[i].dopplerLevel = 0f;
            }
            Loop(_tension, tensionLayer);
            Loop(_room, roomTone);
        }

        private void OnEnable()
        {
            if (gameManager != null) gameManager.OnStateChanged += HandleState;
            if (alibiSystem != null) alibiSystem.OnReaction += HandleReaction;
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.OnStateChanged -= HandleState;
            if (alibiSystem != null) alibiSystem.OnReaction -= HandleReaction;
        }

        private void Start()
        {
            if (gameManager == null) PlayMusic(endingMusic);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private AudioSource Source(bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = loop ? 0f : 1f;
            return s;
        }

        private static void Loop(AudioSource s, AudioClip clip)
        {
            if (clip == null) return;
            s.clip = clip;
            s.Play();
        }

        // ---------- Dipanggil oleh skrip lain ----------

        public static void Sfx(string soundName, float volume = 1f, float pitchJitter = 0f)
        {
            if (Instance != null) Instance.PlayNow(Instance.FreeEffect(), soundName, volume, pitchJitter);
        }

        public static AudioClip Clip(string soundName)
        {
            AudioClip c;
            return Instance != null && Instance._byName.TryGetValue(soundName, out c) ? c : null;
        }

        // Bunyi suara pendek semasa teks dialog keluar huruf demi huruf.
        public static void VoiceBlip(CharacterId id)
        {
            if (Instance == null) return;
            string voice = "voice_" + id.ToString().ToLowerInvariant() + "_" + Random.Range(1, 6);
            Instance.PlayNow(Instance._voice, voice, 0.5f, 0.05f);
        }

        // ---------- Dialog bersuara ----------

        public static string VoiceCredit { get { return Instance != null && Instance.voiceBank != null ? Instance.voiceBank.credit : ""; } }

        // Kredit satu watak sahaja, contohnya "VOICEVOX:九州そら". Susunan dalam bank: Karuko, kemudian Ruka.
        public static string VoiceOf(CharacterId id)
        {
            string[] parts = VoiceCredit.Replace("Voices: ", "").Split(new[] { ", " }, System.StringSplitOptions.None);
            return (int)id < parts.Length && parts[(int)id] != "" ? parts[(int)id] : "No voice recorded yet";
        }

        // Panjang rakaman dalam saat, atau 0 jika baris ini tiada suara.
        public static float VoiceLength(CharacterId id, string line)
        {
            VoiceBank.Line l = FindLine(id, line);
            return l != null ? l.clip.length : 0f;
        }

        // Sebut satu baris. from: kepala watak dalam dunia, atau kosong untuk potret UI. Pulangkan panjang rakaman.
        public static float Speak(CharacterId id, string line, Transform from = null)
        {
            VoiceBank.Line l = FindLine(id, line);
            if (l == null) return 0f;
            int i = (int)id;
            AudioSource s = Instance._speech[i];
            s.Stop();
            s.clip = l.clip;
            s.spatialBlend = from != null ? 0.6f : 0f;
            Instance._speechLine[i] = l;
            Instance._speechFrom[i] = from;
            if (from != null) s.transform.position = from.position;
            s.volume = GameSettings.Voice;
            s.Play();
            return l.clip.length;
        }

        // Tukar lagu dalam scene yang tiada GameManager.
        public static void Play(AudioClip clip) { if (Instance != null) Instance.PlayMusic(clip); }

        public static void HoldSpeech(bool on)
        {
            if (Instance == null) return;
            foreach (AudioSource s in Instance._speech) { if (on) s.Pause(); else s.UnPause(); }
        }

        public static void StopSpeech()
        {
            if (Instance == null) return;
            foreach (AudioSource s in Instance._speech) s.Stop();
        }

        public static bool IsSpeaking(CharacterId id) { return Instance != null && Instance._speech[(int)id].isPlaying; }

        // Baki masa suara yang paling lama.
        public static float VoiceLeft
        {
            get
            {
                float left = 0f;
                if (Instance != null) foreach (AudioSource s in Instance._speech) if (s.isPlaying) left = Mathf.Max(left, s.clip.length - s.time);
                return left;
            }
        }

        // Bentuk mulut semasa (lihat VoiceBank), atau -1 jika dia tidak bercakap.
        public static int MouthOf(CharacterId id)
        {
            if (!IsSpeaking(id)) return -1;
            return Instance._speechLine[(int)id].MouthAt(Instance._speech[(int)id].time);
        }

        private static VoiceBank.Line FindLine(CharacterId id, string line)
        {
            return Instance != null && Instance.voiceBank != null ? Instance.voiceBank.Find(id, line) : null;
        }

        private void UpdateSpeech(float dt)
        {
            bool any = false;
            for (int i = 0; i < 2; i++)
            {
                AudioSource s = _speech[i];
                if (!s.isPlaying) continue;
                any = true;
                if (_speechFrom[i] != null) s.transform.position = _speechFrom[i].position;
                // Jika kedua-duanya bercakap serentak, suara yang lebih awal direndahkan.
                bool older = _speech[1 - i].isPlaying && s.time > _speech[1 - i].time;
                s.volume = Mathf.MoveTowards(s.volume, GameSettings.Voice * (older ? 0.35f : 1f), dt * 4f);
            }
            // Muzik mengalah semasa dialog.
            _duck = Mathf.MoveTowards(_duck, any ? 0.5f : 1f, dt * 2f);
        }

        // Jenis lantai ditentukan oleh kawasan: jubin, rumput, atau kayu di tempat lain.
        public static AudioClip StepClip(Vector3 position)
        {
            if (Instance == null) return null;
            string surface = Inside(Instance.grassAreas, position) ? "step_grass_" : Inside(Instance.tileAreas, position) ? "step_tile_" : "step_wood_";
            return Clip(surface + Random.Range(1, 5));
        }

        private static bool Inside(Rect[] areas, Vector3 p)
        {
            foreach (Rect r in areas) if (r.Contains(new Vector2(p.x, p.z))) return true;
            return false;
        }

        private AudioSource FreeEffect()
        {
            foreach (AudioSource s in _effects) if (!s.isPlaying) return s;
            _nextEffect = (_nextEffect + 1) % _effects.Length;
            return _effects[_nextEffect];
        }

        private void PlayNow(AudioSource source, string soundName, float volume, float jitter)
        {
            AudioClip c;
            if (!_byName.TryGetValue(soundName, out c)) { Debug.LogWarning("[Audio] Bunyi tidak dijumpai: " + soundName); return; }
            source.pitch = 1f + Random.Range(-jitter, jitter);
            source.PlayOneShot(c, volume * GameSettings.Sfx);
        }

        // ---------- Muzik mengikut keadaan permainan ----------

        private void HandleState(GameState state)
        {
            foreach (AudioSource s in _speech)
            {
                if (state == GameState.Paused) s.Pause();
                else s.UnPause();
            }
            if (state == GameState.Ended) StopSpeech();
            switch (state)
            {
                case GameState.Title: PlayMusic(titleMusic); break;
                case GameState.Intro: PlayMusic(DayMusic()); break;
                case GameState.Playing: PlayMusic(DayMusic()); break;
                case GameState.Alibi: Sfx("alibi_start", 0.9f); _nextTick = 0f; break;
                case GameState.Ended:
                    bool won = gameManager.Outcome == GameOutcome.DayComplete || gameManager.Outcome == GameOutcome.TrueEnding;
                    PlayMusic(null);
                    AudioClip jingle = won ? winJingle : loseJingle;
                    if (jingle != null)
                    {
                        AudioSource s = FreeEffect();
                        s.pitch = 1f;
                        s.PlayOneShot(jingle, GameSettings.Music);
                    }
                    break;
            }
        }

        private void HandleReaction(CharacterId id, string line)
        {
            Sfx(alibiSystem.LastChange < 0f ? "answer_good" : "answer_bad");
        }

        private AudioClip DayMusic()
        {
            if (dayCycle.Day.isFinale) return finaleMusic;
            return dayCycle.IsPresent(CharacterId.Karuko) ? karukoMusic : rukaMusic;
        }

        private void PlayMusic(AudioClip clip)
        {
            if (_music.clip == clip) return;
            _music.Stop();
            _music.clip = clip;
            _musicLevel = 0f;
            if (clip != null) _music.Play();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _musicLevel = Mathf.MoveTowards(_musicLevel, MusicTarget(), dt * 0.8f);
            UpdateSpeech(dt);
            _music.volume = _musicLevel * GameSettings.Music * _duck;

            bool active = gameManager != null && (gameManager.State == GameState.Playing || gameManager.State == GameState.Alibi);
            float danger = active ? Mathf.InverseLerp(40f, 90f, suspicionSystem.Highest) : 0f;
            _tensionLevel = Mathf.MoveTowards(_tensionLevel, danger * 0.75f, dt * 0.6f);
            _tension.volume = _tensionLevel * GameSettings.Music;
            _room.volume = (gameManager != null && gameManager.State == GameState.Title ? 0f : 0.35f) * GameSettings.Sfx;

            if (gameManager == null) return;
            if (gameManager.State == GameState.Alibi) UpdateTicking();
            if (gameManager.State == GameState.Playing) UpdateWarnings();
        }

        private float MusicTarget()
        {
            if (gameManager == null) return 0.85f;
            if (SongPlayer.PlayingCount > 0) return 0.08f;
            switch (gameManager.State)
            {
                case GameState.Title: return 0.9f;
                case GameState.Intro: return 0.45f;
                case GameState.Alibi: return 0.18f;
                case GameState.Paused: return 0.25f;
                // Muzik mengalah kepada lapisan tegang apabila syak tinggi.
                default: return Mathf.Lerp(0.6f, 0.3f, Mathf.InverseLerp(50f, 95f, suspicionSystem.Highest));
            }
        }

        private void UpdateTicking()
        {
            _nextTick -= Time.deltaTime;
            if (_nextTick > 0f) return;
            bool hurry = alibiSystem.TimeLeft < 3f;
            Sfx(hurry ? "tick" : "tick_low", hurry ? 0.9f : 0.6f);
            _nextTick = hurry ? 0.5f : 1f;
        }

        // Bunyi amaran apabila pemain mula dilihat.
        private void UpdateWarnings()
        {
            bool seen = false, alarmed = false;
            foreach (PartnerStealthAI p in dayCycle.partners)
            {
                if (!p.gameObject.activeSelf) continue;
                seen |= p.detector.CanSeePlayer;
                alarmed |= p.detector.IsAlarmed;
            }
            if (alarmed && !_wasAlarmed && Time.time > _nextAlert) { Sfx("alert", 0.8f); _nextAlert = Time.time + 3f; }
            else if (seen && !_wasSeen && Time.time > _nextSpotted) { Sfx("spotted", 0.45f); _nextSpotted = Time.time + 4f; }
            _wasSeen = seen;
            _wasAlarmed = alarmed;
        }
    }
}
