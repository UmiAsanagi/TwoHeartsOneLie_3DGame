using UnityEngine;

namespace TwoHearts
{
    // Pelakon: membaca apa yang AI sedang buat dan memilih gaya badan, ekspresi muka dan ikon perasaan.
    [DefaultExecutionOrder(50)]
    public class CharacterVisual : MonoBehaviour
    {
        public PartnerStealthAI ai;
        public SuspicionSystem suspicionSystem;
        public AlibiSystem alibiSystem;
        public GameManager gameManager;
        public Transform headPivot;
        public BodyRig body;
        public FaceRig face;
        public EmoteBubble emote;
        [Tooltip("Barang yang dipegang semasa melakukan sesuatu. Boleh dibiarkan kosong.")]
        public ActivityProps props;

        [Header("Reaksi")]
        public float greetDistance = 7f;
        public float greetAgainAfter = 12f;
        public float shyDistance = 1.7f;

        public float sit { get { return body.sit; } set { body.sit = value; } }

        private Transform _root;
        private AudioSource _steps;
        private AudioLowPassFilter _muffle;

        // Reaksi sementara mengatasi gaya biasa.
        private BodyPose _actPose;
        private Expression _actFace;
        private float _actLeft;
        private struct Step { public BodyPose pose; public Expression face; public float seconds; public Emote icon; }
        private readonly System.Collections.Generic.Queue<Step> _next = new System.Collections.Generic.Queue<Step>();

        // Gaya santai semasa berhenti.
        private BodyPose _idlePose;
        private Expression _idleFace;
        private float _idleLeft;
        private int _idleIndex;

        // Aktiviti di hentian: membaca, mencuci pinggan, menyiram bunga dan sebagainya.
        private float _workFor;
        private bool _working, _walked;
        private BodyPose _walkPose;

        // Ditetapkan oleh CafeGuest pada Hari 6.
        private bool _staged;
        private BodyPose _stagePose;
        private Expression _stageFace;

        private float _lastSeen = -99f, _nearTime, _stareTime;
        private bool _wasSeeing, _wasAlarmed, _wasEnded;
        private int _lastStage;

        private bool IsKaruko { get { return ai.Id == CharacterId.Karuko; } }
        private float Suspicion { get { return suspicionSystem.Get(ai.Id); } }

        private void Awake()
        {
            _root = ai.transform;
            face.id = ai.Id;
            body.Setup(_root);
            face.Setup(body.Head, _root);
            emote.head = body.Head;
            body.OnFootstep += Footstep;
            if (IsKaruko) { body.energy = 0.85f; body.armSwing = 12f; body.strideLength = 0.96f; }
            else { body.energy = 1.2f; body.armSwing = 20f; body.strideLength = 1.06f; body.stepHeight = 0.07f; }

            // Tapak kaki 3D: pemain boleh mendengar dari mana dia datang.
            _steps = gameObject.AddComponent<AudioSource>();
            _steps.playOnAwake = false;
            _steps.spatialBlend = 1f;
            _steps.minDistance = 1.2f;
            _steps.maxDistance = 12f;
            _steps.rolloffMode = AudioRolloffMode.Linear;
            _muffle = gameObject.AddComponent<AudioLowPassFilter>();
            _muffle.cutoffFrequency = 22000f;
        }

        private void OnEnable()
        {
            body.Settle();
            if (alibiSystem != null) alibiSystem.OnReaction += HandleAnswer;
            ai.OnSpeak += HandleSpeak;
            ai.OnHeard += HandleHeard;
            ai.OnBlocked += HandleBlocked;
            ai.OnLost += HandleLost;
        }

        private void OnDisable()
        {
            if (alibiSystem != null) alibiSystem.OnReaction -= HandleAnswer;
            ai.OnSpeak -= HandleSpeak;
            ai.OnHeard -= HandleHeard;
            ai.OnBlocked -= HandleBlocked;
            ai.OnLost -= HandleLost;
        }

        // ---------- Arahan ----------

        // Reaksi sementara. Jika ada, reaksi kedua menyusul selepas yang pertama.
        public void Act(BodyPose pose, Expression expression, float seconds, Emote icon = Emote.None, float blend = 0.3f)
        {
            _next.Clear();
            Begin(pose, expression, seconds, icon, blend);
        }

        private void Begin(BodyPose pose, Expression expression, float seconds, Emote icon, float blend)
        {
            _actPose = pose;
            _actFace = expression;
            _actLeft = seconds;
            body.SetPose(pose, blend);
            face.ClearFlash();
            if (icon != Emote.None) emote.Show(icon, Mathf.Clamp(seconds, 1.2f, 3f));
        }

        // Boleh dipanggil beberapa kali: setiap reaksi menunggu gilirannya.
        public void Then(BodyPose pose, Expression expression, float seconds, Emote icon = Emote.None)
        {
            _next.Enqueue(new Step { pose = pose, face = expression, seconds = seconds, icon = icon });
        }

        // Gaya asas semasa di kafe.
        public void Stage(BodyPose pose, Expression expression)
        {
            _staged = true;
            _stagePose = pose;
            _stageFace = expression;
        }

        public bool IsActing { get { return _actLeft > 0f; } }

        // ---------- Peristiwa ----------

        // Jawapan alibi yang baik membuatkan dia tersipu, yang buruk membuatkan dia marah.
        private void HandleAnswer(CharacterId id, string line)
        {
            if (id != ai.Id) return;
            if (alibiSystem.LastChange < 0f)
            {
                if (IsKaruko) Act(BodyPose.Cheek, Expression.Blush, 3.6f, Emote.Heart);
                else Act(BodyPose.Fidget, Expression.Blush, 3.6f, Emote.Heart);
            }
            else if (IsKaruko) Act(BodyPose.None, Expression.Hollow, 3.6f, Emote.Gloom);
            else Act(BodyPose.Fists, Expression.Angry, 3.6f, Emote.Vein);
        }

        private void HandleSpeak(CharacterId id, string line)
        {
            face.Talk(line, 24f);
            body.Nod();
            if (gameManager.State == GameState.Discovery && !_staged)
            {
                Find();
            }
        }

        // Dia menjumpai kejutan itu: terkejut, mengangkatnya, membacanya, kemudian mendakap atau melambainya.
        private void Find()
        {
            Act(BodyPose.Shock, Expression.Shock, 0.8f, Emote.Exclaim, 0.18f);
            body.Hop();
            DayStep[] steps = gameManager.dayCycle.Day.steps;
            GameObject found = steps.Length > 0 ? steps[steps.Length - 1].task.placedVisual : null;
            // Kaset kekal di dalam radio: dia mendengar lagunya sahaja.
            if (found == null || found.GetComponent<SongPlayer>() != null || props == null)
            {
                Then(IsKaruko ? BodyPose.Cheek : BodyPose.Crossed, Expression.Blush, 2.6f, Emote.Note);
                Then(BodyPose.HandsBack, IsKaruko ? Expression.Tender : Expression.Smile, 30f, Emote.Note);
                return;
            }
            props.gift = found.transform;
            Then(BodyPose.Letter, IsKaruko ? Expression.Tender : Expression.Curious, 2.5f);
            if (IsKaruko) Then(BodyPose.Clasp, Expression.Tender, 30f, Emote.Heart);
            else Then(BodyPose.Cheer, Expression.Happy, 30f, Emote.Sparkle);
        }

        private void HandleHeard()
        {
            body.Hop();
            Act(IsKaruko ? BodyPose.HandsFront : BodyPose.Shock, Expression.Shock, 0.45f, Emote.Question, 0.2f);
            Then(IsKaruko ? BodyPose.Think : BodyPose.HandHip, Expression.Curious, ai.investigateSeconds);
        }

        private void HandleBlocked()
        {
            if (IsKaruko) Act(BodyPose.HandsBack, Expression.Tender, 1.8f, Emote.Dots);
            else Act(BodyPose.Stop, Expression.Pout, 1.8f, Emote.Sweat);
        }

        // Pemain hilang: dia tertanya-tanya sebentar sebelum meronda semula.
        private void HandleLost() { Act(IsKaruko ? BodyPose.Think : BodyPose.HandHip, Expression.Curious, 1.8f, Emote.Question); }

        // ---------- Setiap frame ----------

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            body.tremble = 0f;
            body.stiffness = 0f;
            body.headTilt = 0f;
            Watch(dt);
            Perform(dt);
            ai.busy = _working && IsActing == false && body.Settled > 0.5f;
            LookAround();
            body.Animate(dt);
            if (props != null) props.Follow(body, _root, dt);
            face.Animate(dt);
            emote.Animate(dt);
        }

        // Perubahan yang mencetuskan reaksi.
        private void Watch(float dt)
        {
            bool sees = ai.detector.CanSeePlayer, alarmed = ai.detector.IsAlarmed;
            float distance = Vector3.Distance(_root.position, ai.player.transform.position);
            int stage = Suspicion >= 85f ? 3 : Suspicion >= 60f ? 2 : Suspicion >= 30f ? 1 : 0;

            if (!_staged && gameManager.State == GameState.Playing)
            {
                if (alarmed && !_wasAlarmed)
                {
                    body.Hop();
                    Act(BodyPose.Shock, Expression.Shock, 0.5f, Emote.Exclaim, 0.18f);
                    if (IsKaruko) Then(BodyPose.HandsFront, stage >= 1 ? Expression.Stare : Expression.Wary, 2.2f);
                    else Then(BodyPose.BothHips, Expression.Angry, 2.2f, Emote.Vein);
                }
                else if (sees && !_wasSeeing && stage == 0 && !IsActing && distance < greetDistance && Time.time - _lastSeen > greetAgainAfter)
                {
                    if (IsKaruko) { Act(BodyPose.Wave, Expression.Happy, 1.9f, Emote.Note); Then(BodyPose.HandsBack, Expression.Tender, 2.6f); }
                    else { Act(BodyPose.Wave, Expression.Smile, 1.2f); Then(BodyPose.Fidget, Expression.Shy, 2.4f, Emote.Sweat); }
                }
                _nearTime = sees && stage == 0 && distance < shyDistance ? _nearTime + dt : 0f;
                if (_nearTime > 1.6f && !IsActing)
                {
                    _nearTime = -6f;
                    if (IsKaruko) Act(BodyPose.Cheek, Expression.Tender, 3.2f, Emote.Heart);
                    else Act(BodyPose.Fidget, Expression.Blush, 3.2f, Emote.Sweat);
                }
            }
            if (stage > _lastStage && !IsActing && gameManager.State == GameState.Playing)
            {
                if (stage == 1) emote.Show(Emote.Dots, 2f);
                else emote.Show(IsKaruko ? Emote.Gloom : Emote.Vein, 2.6f);
            }
            _lastStage = stage;
            _wasSeeing = sees;
            _wasAlarmed = alarmed;
            if (sees) _lastSeen = Time.time;

            if (gameManager.State == GameState.Ended && !_wasEnded)
            {
                _wasEnded = true;
                GameOutcome o = gameManager.Outcome;
                bool lost = o == GameOutcome.LoseKarukoCaught || o == GameOutcome.LoseRukaCaught;
                if (lost && IsKaruko) Act(BodyPose.None, Expression.Hollow, 999f, Emote.Gloom);
                else if (lost) Act(BodyPose.None, Expression.Sad, 999f);
                else if (o == GameOutcome.LoseTimeOut) Act(BodyPose.Crossed, Expression.Pout, 999f, Emote.Dots);
            }
        }

        private void Perform(float dt)
        {
            _actLeft -= dt;
            if (_actLeft <= 0f && _next.Count > 0) { Step s = _next.Dequeue(); Begin(s.pose, s.face, s.seconds, s.icon, 0.35f); }

            BodyPose pose;
            Expression look;
            if (_actLeft > 0f) { pose = _actPose; look = _actFace; }
            else if (_staged)
            {
                bool asking = gameManager.State == GameState.Alibi && alibiSystem.Current.speaker == ai.Id;
                pose = asking ? (IsKaruko ? BodyPose.SitCheek : BodyPose.Crossed) : _stagePose;
                look = asking ? (IsKaruko ? Expression.Stare : Expression.Angry) : _stageFace;
            }
            else ChooseUsual(dt, out pose, out look);

            // Rasa marah atau gelap kelihatan pada badan juga.
            bool dark = look == Expression.Stare || look == Expression.Hollow;
            if (look == Expression.Angry) body.tremble = 0.8f;
            if (dark) { body.stiffness = 1f; body.headTilt = 8f; }
            if (look == Expression.Curious) body.headTilt = IsKaruko ? 9f : -9f;
            if (look == Expression.Tender) body.headTilt = 5f;

            body.SetPose(pose);
            face.SetMood(look);
        }

        private void ChooseUsual(float dt, out BodyPose pose, out Expression look)
        {
            bool sees = ai.IsWatching;
            float s = Suspicion;
            _working = false;
            if (ai.IsWalking && !_walked)
            {
                // Setiap perjalanan ada gayanya sendiri.
                float r = Random.value;
                _walkPose = !IsKaruko || r < 0.4f ? BodyPose.None : r < 0.8f ? BodyPose.HandsBack : BodyPose.HandsFront;
            }
            _walked = ai.IsWalking;
            if (gameManager.State == GameState.Alibi)
            {
                bool asking = alibiSystem.Current != null && alibiSystem.Current.speaker == ai.Id;
                pose = asking ? (IsKaruko ? BodyPose.HandsFront : BodyPose.Crossed) : BodyPose.None;
                look = asking ? (IsKaruko ? Expression.Stare : Expression.Angry) : Expression.Curious;
                return;
            }
            if (s >= 60f)
            {
                pose = IsKaruko || ai.IsWalking ? BodyPose.None : BodyPose.Fists;
                look = IsKaruko ? (s >= 85f ? Expression.Hollow : Expression.Stare) : sees || s >= 85f ? Expression.Angry : Expression.Stare;
                return;
            }
            if (s >= 30f)
            {
                pose = ai.IsWalking ? (IsKaruko ? BodyPose.HandsFront : BodyPose.None) : (IsKaruko ? BodyPose.Think : BodyPose.Crossed);
                look = Expression.Wary;
                return;
            }
            if (ai.IsWalking)
            {
                _idleLeft = 0f;
                _workFor = 0f;
                pose = sees ? BodyPose.None : _walkPose;
                look = sees ? (IsKaruko ? Expression.Smile : Expression.Pout) : gameManager.State == GameState.Discovery ? Expression.Curious : IsKaruko ? Expression.Smile : Expression.Neutral;
                return;
            }

            // Dia baru sampai di sebelah kejutan itu dan memandangnya.
            if (ai.IsFinding) { pose = BodyPose.None; look = Expression.Curious; return; }

            // Setiap hentian ada kerjanya sendiri. Jika dia ternampak pemain, dia berhenti dan menoleh.
            if (sees) _workFor = 0f;
            else if (ai.IsSettled)
            {
                _workFor += dt;
                if (Work(ai.StopName, _workFor, ai.StopTimeLeft, out pose, out look)) { _working = pose != BodyPose.None; return; }
            }
            else if (ai.IsStopped)
            {
                // Baru sampai dan masih berpusing ke arah hentian.
                pose = BodyPose.None;
                look = IsKaruko ? Expression.Smile : Expression.Neutral;
                return;
            }

            // Berhenti tanpa kerja: tukar gaya setiap beberapa saat, mengikut personaliti.
            _idleLeft -= dt;
            if (_idleLeft <= 0f) PickIdle();
            pose = _idlePose;
            look = sees ? (IsKaruko ? Expression.Tender : Expression.Pout) : _idleFace;
        }

        // since: sudah berapa lama dia di sini. left: berapa lama lagi sebelum dia berjalan semula.
        private bool Work(string stop, float since, float left, out BodyPose pose, out Expression look)
        {
            pose = BodyPose.None;
            look = IsKaruko ? Expression.Tender : Expression.Neutral;
            // Barang diletakkan dahulu sebelum dia melangkah pergi.
            if (left < 0.75f) return true;
            switch (stop)
            {
                case "StudyShelf":
                case "BagShelf":
                    // Capai buku, baca, kemudian simpan semula.
                    pose = since < 1.25f || left < 1.9f ? BodyPose.Reach : BodyPose.Read;
                    look = pose == BodyPose.Reach ? Expression.Curious : IsKaruko ? Expression.Tender : Expression.Neutral;
                    return true;
                case "Shelf":
                case "TableSide":
                    pose = BodyPose.Read;
                    look = IsKaruko ? Expression.Tender : Expression.Curious;
                    return true;
                case "Sink":
                    pose = BodyPose.Wash;
                    look = IsKaruko ? Expression.Smile : Expression.Pout;
                    return true;
                case "Table":
                case "Radio":
                case "GardenTable":
                    pose = BodyPose.Drink;
                    look = body.Sip > 0.4f ? Expression.Happy : IsKaruko ? Expression.Tender : Expression.Smile;
                    return true;
                case "GardenFlowers":
                    pose = BodyPose.Water;
                    look = Expression.Smile;
                    return true;
                case "Window":
                case "ClassWindow":
                    pose = BodyPose.Sill;
                    return true;
                case "Desk":
                case "StudyDesk":
                case "MyDesk":
                    pose = BodyPose.Peek;
                    look = Expression.Curious;
                    return true;
                case "Board":
                case "BoardLeft":
                    pose = BodyPose.Wipe;
                    look = Expression.Pout;
                    return true;
                case "Sweep":
                case "SweepBack":
                    pose = BodyPose.Sweep;
                    return true;
                case "HallMirror":
                    pose = since % 5f < 3f ? BodyPose.HairTuck : BodyPose.HandsBack;
                    look = Expression.Smile;
                    return true;
                case "GardenTree":
                    if (since > 3f) return false;
                    pose = BodyPose.Stretch;
                    look = Expression.Happy;
                    return true;
                default:
                    return false;
            }
        }

        private void PickIdle()
        {
            _idleLeft = Random.Range(3.2f, 5.5f);
            _idleIndex++;
            int i = (_idleIndex + Random.Range(0, 2)) % 6;
            if (IsKaruko)
            {
                switch (i)
                {
                    case 0: Idle(BodyPose.Think, Expression.Curious); break;
                    case 1: Idle(BodyPose.HandsBack, Expression.Smile); break;
                    case 2: Idle(BodyPose.HairTuck, Expression.Tender); break;
                    case 3: Idle(BodyPose.HandsFront, Expression.Neutral); break;
                    case 4: Idle(BodyPose.Cheek, Expression.Tender); break;
                    default: Idle(BodyPose.Clasp, Expression.Smile); break;
                }
            }
            else
            {
                switch (i)
                {
                    case 0: Idle(BodyPose.Think, Expression.Neutral); break;
                    case 1: Idle(BodyPose.HandHip, Expression.Smirk); break;
                    case 2: Idle(BodyPose.Stretch, Expression.Happy); break;
                    case 3: Idle(BodyPose.Crossed, Expression.Pout); break;
                    case 4: Idle(BodyPose.BothHips, Expression.Neutral); break;
                    default: Idle(BodyPose.HairTuck, Expression.Smile); break;
                }
            }
        }

        private void Idle(BodyPose pose, Expression look) { _idlePose = pose; _idleFace = look; }

        // Arah kepala datang daripada AI supaya penglihatan dan model sentiasa sepadan. Mata bergerak dahulu.
        private void LookAround()
        {
            Vector3 e = headPivot.localEulerAngles;
            body.headYaw = Mathf.DeltaAngle(0f, e.y);
            body.headPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -22f, 25f);
            face.eyesCovered = ai.detector.blind;
            bool talking = gameManager.State == GameState.Alibi || gameManager.State == GameState.Ended;
            face.hasGaze = ai.lookTarget != null || ai.IsWatching || talking;
            face.gazePoint = ai.lookTarget != null ? ai.lookTarget.position : talking ? ai.player.playerCamera.position : ai.WatchPoint;
            // Mata mengikut kerja tangannya.
            if (!face.hasGaze && ai.busy) face.hasGaze = WorkPoint(out face.gazePoint);
        }

        private bool WorkPoint(out Vector3 point)
        {
            point = (body.LeftPalm + body.RightPalm) * 0.5f;
            switch (body.Pose)
            {
                case BodyPose.Read: case BodyPose.Wash: return true;
                case BodyPose.Wipe: case BodyPose.Peek: point = body.RightPalm; return true;
                case BodyPose.Water: point = _root.position + _root.forward * 0.85f + Vector3.up * 0.35f; return true;
                case BodyPose.Sweep: point = _root.position + _root.forward * 0.55f; return true;
                case BodyPose.Sill: point = _root.position + _root.forward * 6f + Vector3.up * 2.4f; return true;
                default: return false;
            }
        }

        private void Footstep()
        {
            AudioClip clip = GameAudio.StepClip(_root.position);
            Camera ears = Camera.main;
            if (clip == null || ears == null) return;
            // Bunyi menjadi redup apabila ada dinding di antara.
            bool blocked = Physics.Linecast(headPivot.position, ears.transform.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            _muffle.cutoffFrequency = blocked ? 1400f : 22000f;
            _steps.pitch = (IsKaruko ? 0.95f : 1.08f) * Random.Range(0.96f, 1.04f);
            float loud = Mathf.Lerp(0.3f, 1f, body.Walk01);
            _steps.PlayOneShot(clip, (blocked ? 0.55f : 0.8f) * loud * GameSettings.Sfx);
        }
    }
}
