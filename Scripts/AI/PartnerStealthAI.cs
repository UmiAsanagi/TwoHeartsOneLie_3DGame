using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    // Karuko dan Ruka: meronda, berhenti, menoleh, mendengar tapak kaki dan memandang pemain.
    public class PartnerStealthAI : MonoBehaviour
    {
        private enum Mode { Walking, Pausing, Investigating, Staring, Following, Discovering, Done }

        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public LineOfSightDetector detector;
        public FirstPersonController player;
        public Transform headPivot;
        public Renderer[] eyeRenderers;

        [Header("Laluan")]
        [Tooltip("Hanya dilawati apabila syak melebihi had di bawah.")]
        public Waypoint bedroomPoint;
        public float bedroomSuspicion = 60f;

        [Header("Pergerakan")]
        public float moveSpeed = 1.6f;
        [Tooltip("Berapa cepat dia mula berjalan dan berhenti (m/s sesaat).")]
        public float speedUp = 2.6f, slowDown = 3.2f;
        [Tooltip("Bawah 1 bermakna dia tidak suka berdiam lama.")]
        public float pauseScale = 1f;
        public float turnSpeed = 200f;
        public float personalSpace = 0.95f;

        [Header("Pendengaran")]
        public float hearingRange = 3.2f;
        public float hearingCooldown = 5f;
        public float investigateSeconds = 2f;

        [Header("Renungan")]
        [Tooltip("Paling lama dia berdiri memandang pemain apabila tiada apa yang mencurigakan. Selepas itu dia berjalan semula, tetapi matanya masih pada pemain.")]
        public float calmStare = 6f;
        [Tooltip("Mulai paras ini dia berhenti berjalan dan merenung selagi pemain kelihatan.")]
        public float stareSuspicion = 30f;
        [Tooltip("Mulai paras ini dia mengekori pemain.")]
        public float followSuspicion = 60f;
        [Tooltip("Dia berhenti mengekori apabila syak turun ke paras ini.")]
        public float calmDownSuspicion = 45f;
        [Tooltip("Berapa saat dia masih memandang tempat terakhir pemain dilihat.")]
        public float keepWatching = 3.5f;
        public float followSpeed = 2f;
        public float followDistance = 1.9f;

        [Header("Kepala")]
        public float headSweepAngle = 40f;
        public float headTurnSpeed = 140f;
        public float maxHeadAngle = 65f;

        [Header("Dialog & Mata")]
        public string hearLine = "Hm? Darling, is that you?";
        public string waryLine = "You're acting a little strange today, darling.";
        public string dangerLine = "...What are you hiding from me?";
        public string blockedLine = "Darling, you're in my way.";
        public Color calmEyes = new Color(0.12f, 0.08f, 0.1f);
        public Color waryEyes = new Color(0.55f, 0.1f, 0.12f);
        public Color dangerEyes = new Color(0.9f, 0.05f, 0.1f);

        public CharacterId Id { get { return detector.ownerId; } }
        [Header("Hari 6 (kafe)")]
        [Tooltip("Duduk dan digerakkan oleh CafeGuest, bukan rondaan.")]
        public bool scripted;
        [HideInInspector] public Transform lookTarget;

        public event Action<CharacterId, string> OnSpeak;
        public event Action OnHeard;
        public event Action OnBlocked;
        public event Action OnLost;

        // Dibaca oleh CharacterVisual untuk memilih gaya badan.
        public bool IsWalking { get { return !scripted && _path.Count > 0 && (_mode == Mode.Walking || _mode == Mode.Discovering || _moved); } }
        public bool IsFollowing { get { return _mode == Mode.Following; } }
        // Benar selagi dia memandang pemain, atau tempat terakhir pemain dilihat.
        public bool IsWatching { get { return !detector.blind && Time.time - _seenAt < (Wary ? keepWatching : 1.4f); } }
        public Vector3 WatchPoint { get { return _seenPoint; } }
        public string StopName { get { return _node != null ? _node.name : ""; } }
        // Berapa lama lagi dia berada di hentian ini, dan sudah berapa lama dia di situ.
        public bool IsStopped { get { return !scripted && _mode == Mode.Pausing; } }
        public float StopTimeLeft { get { return IsStopped ? _timer : 0f; } }
        // Benar semasa badannya sudah menghadap arah hentian.
        public bool IsSettled { get { return IsStopped && !IsWatching && Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, _node.faceYaw)) < 12f; } }
        // Semasa dia menuju ke kejutan: berapa jauh lagi, dan di mana. Dibaca oleh ReactionShot.
        public bool IsFinding { get { return _mode == Mode.Discovering; } }
        public float FindDistance { get { return _path.Count == 0 ? 0f : _path.Count == 1 ? Flat(_path[0].transform.position - transform.position) : 99f; } }
        public Waypoint FindPoint { get { return Goal; } }
        // Ditetapkan oleh ReactionShot: dia berpusing sedikit ke arah kamera, dan sejauh mana dia menunduk (darjah).
        [NonSerialized] public float? showYaw;
        [NonSerialized] public float findPitch = 23f;
        // Ditetapkan oleh CharacterVisual: tangannya sedang membuat sesuatu, jadi kepalanya kurang menoleh dan dia lambat perasan.
        [NonSerialized] public bool busy;

        private Mode _mode = Mode.Pausing;
        private readonly List<Waypoint> _path = new List<Waypoint>();
        private Waypoint _node;
        private int _stopIndex = -1;
        private bool _checkedBedroom;
        private float _timer;
        private float _nextHearTime;
        private float _headYaw;
        private Vector3 _noisePosition;
        private int _mood;
        private Action _onDiscovered;
        private float _noticed;
        private bool _told;
        private string _discoverLine;
        private PartnerPlan _plan;
        private float _blockedTime;
        private float _ignoreBlockUntil;
        private float _seenAt = -99f;
        private Vector3 _seenPoint;
        private float _stared, _calmFor, _rethink;
        private bool _moved;
        private float _pace, _turnVelocity, _headVelocity, _headPitch, _pitchVelocity;
        private Vector3 _heading;
        private bool _facing, _wasMoving;
        private float _glance, _nextGlance;
        private readonly Dictionary<Waypoint, bool> _narrow = new Dictionary<Waypoint, bool>();

        // Dipanggil oleh DayCycleManager sebelum hari bermula.
        public void Configure(PartnerPlan plan)
        {
            _plan = plan;
            _node = plan.start;
            transform.position = plan.start.transform.position;
            transform.rotation = Quaternion.Euler(0f, plan.start.faceYaw, 0f);
            _timer = plan.start.pauseSeconds * pauseScale;
        }

        private void Update()
        {
            GameState state = gameManager.State;
            _moved = false;
            detector.attention = busy ? 0.6f : 1f;
            if (state == GameState.Playing) Remember();
            if (scripted) { UpdateMood(); return; }
            if (state == GameState.Alibi) { _pace = 0f; TurnTowards(player.transform.position); return; }
            if (state != GameState.Playing && state != GameState.Discovery) return;

            UpdateMood();
            if (state == GameState.Playing) { Listen(); Attend(); }

            switch (_mode)
            {
                case Mode.Walking:
                    if (Walk()) { _mode = Mode.Pausing; _timer = _node.pauseSeconds * pauseScale; }
                    break;

                case Mode.Pausing:
                    // Badan turut berpusing supaya pemain tidak terlepas dari pandangannya.
                    if (IsWatching) { Face(_seenPoint); _stared += Time.deltaTime; }
                    else { TurnToYaw(_node.faceYaw); _stared = 0f; }
                    if (IsWatching && _stared < calmStare) break;
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) GoTo(NextStop());
                    break;

                case Mode.Staring:
                    if (LeaveDoorway()) break;
                    Face(_seenPoint);
                    break;

                case Mode.Following:
                    Follow();
                    break;

                case Mode.Investigating:
                    Face(IsWatching ? _seenPoint : _noisePosition);
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) ResumePatrol();
                    break;

                case Mode.Discovering:
                    if (!Walk()) break;
                    TurnToYaw(showYaw != null ? showYaw.Value : _node.faceYaw);
                    if (_onDiscovered == null) break;
                    // Dia sampai dan memandang ke bawah sekejap, barulah dia sedar.
                    _noticed += Time.deltaTime;
                    if (_noticed < 0.6f) break;
                    if (!_told)
                    {
                        _told = true;
                        Speak(_discoverLine);
                        _timer = Mathf.Max(5.6f, GameAudio.VoiceLeft + 1.3f);
                    }
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        Action done = _onDiscovered;
                        _onDiscovered = null;
                        _mode = Mode.Done;
                        done();
                    }
                    break;
            }
            if (!_moved) _pace = 0f;
            _wasMoving = _moved;
        }

        private void LateUpdate()
        {
            GameState state = gameManager.State;
            if (state == GameState.Paused || state == GameState.Ended) return;

            float target = 0f;
            float pitch = 0f;
            bool lookAtPlayer = state == GameState.Alibi || IsWatching;
            if (detector.blind)
            {
                // Mata ditutup: dia hanya menelengkan kepala untuk mendengar.
                target = Mathf.Sin(Time.time * 0.8f + (int)Id * 2f) * 14f;
                pitch = 4f;
            }
            else if (lookTarget != null)
            {
                target = Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, YawOf(lookTarget.position - headPivot.position)), -maxHeadAngle, maxHeadAngle);
            }
            else if (lookAtPlayer)
            {
                Vector3 toCam = (state == GameState.Alibi ? player.playerCamera.position : _seenPoint) - headPivot.position;
                target = Mathf.DeltaAngle(transform.eulerAngles.y, YawOf(toCam));
                pitch = -Mathf.Atan2(toCam.y, new Vector2(toCam.x, toCam.z).magnitude) * Mathf.Rad2Deg;
                // Jika pemain berada di belakang, kepala tidak boleh berpusing terlalu jauh.
                target = Mathf.Clamp(target, -maxHeadAngle, maxHeadAngle);
            }
            else if (state == GameState.Discovery && _mode == Mode.Discovering && _path.Count == 0)
            {
                pitch = findPitch;
            }
            else if (IsWalking && _path.Count > 0)
            {
                // Kepala melihat ke arah selekoh seterusnya sebelum badan sampai ke situ.
                Vector3 next = _path[0].transform.position - transform.position;
                next.y = 0f;
                if (_path.Count > 1 && next.magnitude < 1.5f)
                {
                    Vector3 corner = _path[1].transform.position - transform.position;
                    corner.y = 0f;
                    next = Vector3.Slerp(corner.normalized, next.normalized, Mathf.Clamp01(next.magnitude / 1.5f));
                }
                target = Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, YawOf(next)), -45f, 45f) + Glance(12f);
            }
            else if (_mode == Mode.Pausing || scripted)
            {
                target = Glance(busy ? 7f : headSweepAngle);
            }

            bool quick = lookAtPlayer || lookTarget != null;
            _headYaw = Mathf.SmoothDampAngle(_headYaw, target, ref _headVelocity, quick ? 0.13f : 0.24f, headTurnSpeed * (quick ? 2.2f : 1.4f), Time.deltaTime);
            _headPitch = Mathf.SmoothDampAngle(_headPitch, Mathf.Clamp(pitch, -30f, 40f), ref _pitchVelocity, 0.14f, 300f, Time.deltaTime);
            headPivot.localRotation = Quaternion.Euler(_headPitch, _headYaw, 0f);
        }

        // Kepala tidak menyapu seperti kipas: ia menoleh, berhenti sekejap, kemudian menoleh ke tempat lain.
        private float Glance(float range)
        {
            if (Time.time > _nextGlance)
            {
                _nextGlance = Time.time + UnityEngine.Random.Range(1.0f, 2.4f);
                float side = _glance > 0f ? -1f : 1f;
                _glance = UnityEngine.Random.value < 0.3f ? UnityEngine.Random.Range(-0.15f, 0.15f) : side * UnityEngine.Random.Range(0.55f, 1f);
            }
            return _glance * range;
        }

        // Dipanggil apabila tugasan siap.
        public void GoDiscover(Waypoint point, string line, Action onDiscovered)
        {
            _onDiscovered = onDiscovered;
            _discoverLine = line;
            GoTo(point);
            _noticed = 0f;
            _told = false;
            _mode = Mode.Discovering;
        }

        // Pemain menekan kekunci untuk mempercepat reaksi.
        public void HurryFind() { if (_mode == Mode.Discovering && _told) _timer = Mathf.Min(_timer, 0.05f); }

        private void Listen()
        {
            if (_mode == Mode.Investigating || _mode == Mode.Staring || _mode == Mode.Following || Time.time < _nextHearTime) return;
            if (player.IsHidden || player.IsCrouching || player.CurrentSpeed < 0.1f) return;
            if (detector.CanSeePlayer) return;
            if (Vector3.Distance(transform.position, player.transform.position) > hearingRange) return;

            // Berjalan biasa berhampirannya membuatkan dia berpaling.
            _nextHearTime = Time.time + hearingCooldown;
            _noisePosition = player.transform.position;
            _timer = investigateSeconds;
            _mode = Mode.Investigating;
            if (OnHeard != null) OnHeard();
            Speak(hearLine);
            Debug.Log("[" + Id + "] Terdengar tapak kaki pemain.");
        }

        // ---------- Renungan ----------

        private float Suspicion { get { return suspicionSystem.Get(detector.ownerId); } }
        private bool Wary { get { return Suspicion >= stareSuspicion || detector.Awareness > 0.1f; } }

        // Ingat di mana pemain kali terakhir dilihat, supaya dia tidak terus berpaling apabila pemain hilang sekejap.
        private void Remember()
        {
            bool guess = !player.IsHidden && Time.time - _seenAt < 0.7f;
            if (detector.CanSeePlayer) _seenAt = Time.time;
            if (detector.CanSeePlayer || guess) _seenPoint = player.playerCamera.position;
        }

        // Tukar antara meronda, merenung dan mengekori.
        private void Attend()
        {
            if (_mode == Mode.Discovering || _mode == Mode.Done) return;
            bool sees = detector.CanSeePlayer;

            if (sees && Suspicion >= followSuspicion && _mode != Mode.Following)
            {
                _mode = Mode.Following;
                _rethink = 0f;
                Debug.Log("[" + Id + "] Syak tinggi, dia mengekori pemain.");
                return;
            }
            if (_mode == Mode.Following)
            {
                if (Suspicion < calmDownSuspicion) { _mode = Mode.Staring; _calmFor = 0f; }
                else if (!IsWatching && _path.Count == 0) Lose();
                return;
            }
            if (_mode == Mode.Staring)
            {
                _calmFor = sees && !Wary ? _calmFor + Time.deltaTime : 0f;
                if (!IsWatching) Lose();
                else if (_calmFor > 1.5f) ResumePatrol();
                return;
            }
            if (sees && Wary) { _mode = Mode.Staring; _calmFor = 0f; }
        }

        // Pemain berjaya lari atau bersembunyi.
        private void Lose()
        {
            if (OnLost != null) OnLost();
            Debug.Log("[" + Id + "] Pemain hilang dari pandangan.");
            ResumePatrol();
        }

        private Waypoint Goal { get { return _path.Count > 0 ? _path[_path.Count - 1] : _node; } }

        // Gadis lain sedang berdiri betul-betul di hadapan: tunggu, jangan menembusinya.
        private bool FriendInTheWay(Vector3 direction)
        {
            foreach (PartnerStealthAI other in gameManager.dayCycle.partners)
            {
                if (other == this || !other.gameObject.activeSelf) continue;
                Vector3 to = other.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude < 0.8f && Vector3.Angle(direction, to) < 60f) return true;
            }
            return false;
        }

        private void Follow()
        {
            if (LeaveDoorway()) return;
            Vector3 gap = _seenPoint - transform.position;
            gap.y = 0f;
            if (detector.CanSeePlayer && gap.magnitude <= followDistance) { TurnTowards(_seenPoint); return; }

            _rethink -= Time.deltaTime;
            if (_rethink <= 0f)
            {
                _rethink = 0.4f;
                Waypoint goal = ClosestTo(_seenPoint);
                if (goal != Goal) { GoTo(goal); _mode = Mode.Following; }
            }
            if (Walk()) TurnTowards(_seenPoint);
        }

        // Jangan berdiri di ambang pintu, kerana pemain mungkin terperangkap di dalam bilik.
        private bool LeaveDoorway()
        {
            if (_path.Count > 0) { if (!IsNarrow(transform.position)) return false; }
            else
            {
                if (!NarrowPoint(_node)) return false;
                Waypoint best = _node.neighbours[0];
                foreach (Waypoint n in _node.neighbours)
                    if (Flat(n.transform.position - _seenPoint) < Flat(best.transform.position - _seenPoint)) best = n;
                _path.Add(best);
            }
            Walk();
            return true;
        }

        private static float Flat(Vector3 v) { return new Vector2(v.x, v.z).magnitude; }

        private bool NarrowPoint(Waypoint w)
        {
            bool narrow;
            if (!_narrow.TryGetValue(w, out narrow)) _narrow[w] = narrow = IsNarrow(w.transform.position);
            return narrow;
        }

        // Dinding rapat di kedua-dua belah bermakna ambang pintu. Badannya tebal, jadi selangkah sebelum dan selepas pintu juga dikira.
        private static bool IsNarrow(Vector3 p)
        {
            p.y = 1f;
            // Dinding dalam rumah hanya 12 cm tebal, jadi jarak antara sinar mesti lebih rapat daripada itu.
            for (int i = -4; i <= 4; i++)
            {
                Vector3 x = p + Vector3.right * (i * 0.105f), z = p + Vector3.forward * (i * 0.105f);
                if (Wall(z, Vector3.right) && Wall(z, Vector3.left)) return true;
                if (Wall(x, Vector3.forward) && Wall(x, Vector3.back)) return true;
            }
            return false;
        }

        private static bool Wall(Vector3 p, Vector3 dir) { return Physics.Raycast(p, dir, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); }

        // Titik laluan terbaik untuk memandang pemain dari dekat, tanpa dinding di antara.
        private Waypoint ClosestTo(Vector3 point)
        {
            Waypoint best = _node;
            float bestScore = float.MaxValue;
            HashSet<Waypoint> known = new HashSet<Waypoint> { _node };
            Queue<Waypoint> queue = new Queue<Waypoint>();
            queue.Enqueue(_node);
            while (queue.Count > 0)
            {
                Waypoint w = queue.Dequeue();
                Vector3 p = w.transform.position;
                float score = Flat(p - point) + 0.1f * Flat(p - transform.position);
                if (NarrowPoint(w)) score += 3f;
                // Beri ruang kepada gadis yang seorang lagi supaya mereka tidak berdiri di tempat yang sama.
                foreach (PartnerStealthAI other in gameManager.dayCycle.partners)
                    if (other != this && other.gameObject.activeSelf && (Flat(p - other.transform.position) < 1f || other.Goal == w)) score += 4f;
                if (Physics.Linecast(p + Vector3.up * 1.4f, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) score += 6f;
                if (score < bestScore) { bestScore = score; best = w; }
                foreach (Waypoint n in w.neighbours) if (known.Add(n)) queue.Enqueue(n);
            }
            return best;
        }

        private void ResumePatrol()
        {
            if (_path.Count > 0) _mode = Mode.Walking;
            else GoTo(NextStop());
        }

        private Waypoint NextStop()
        {
            if (suspicionSystem.Get(detector.ownerId) >= bedroomSuspicion && !_checkedBedroom)
            {
                _checkedBedroom = true;
                Debug.Log("[" + Id + "] Syak tinggi, dia memeriksa bilik tidur.");
                return bedroomPoint;
            }
            _checkedBedroom = false;
            // Susunan rawak: lompat 1 hingga N-1 supaya tidak memilih tempat yang sama dua kali.
            int step = _plan.randomOrder ? UnityEngine.Random.Range(1, _plan.stops.Length) : 1;
            _stopIndex = (_stopIndex + step + _plan.stops.Length) % _plan.stops.Length;
            return _plan.stops[_stopIndex];
        }

        // Cari laluan terpendek antara titik (BFS).
        private void GoTo(Waypoint goal)
        {
            // Jika sedang di antara dua titik, habiskan langkah semasa dahulu supaya tidak menembusi dinding.
            Waypoint from = _path.Count > 0 ? _path[0] : _node;
            bool midway = _path.Count > 0;

            Dictionary<Waypoint, Waypoint> cameFrom = new Dictionary<Waypoint, Waypoint>();
            Queue<Waypoint> queue = new Queue<Waypoint>();
            cameFrom[from] = null;
            queue.Enqueue(from);
            while (queue.Count > 0 && !cameFrom.ContainsKey(goal))
            {
                Waypoint current = queue.Dequeue();
                foreach (Waypoint n in current.neighbours)
                {
                    if (cameFrom.ContainsKey(n)) continue;
                    cameFrom[n] = current;
                    queue.Enqueue(n);
                }
            }

            _path.Clear();
            if (cameFrom.ContainsKey(goal))
            {
                for (Waypoint w = goal; w != null; w = cameFrom[w]) _path.Insert(0, w);
                if (!midway) _path.RemoveAt(0);
                // Jika laluan berpatah balik melalui titik yang baru ditinggalkan, terus sahaja ke sana.
                else if (_path.Count > 1 && _path[1] == _node) _path.RemoveAt(0);
            }
            else
            {
                Debug.LogError("[" + Id + "] Tiada laluan ke " + goal.name + ". Semak sambungan Waypoint.");
                if (midway) _path.Add(from);
            }
            _mode = Mode.Walking;
        }

        // Pulangkan true apabila sampai ke destinasi.
        private bool Walk()
        {
            if (_path.Count == 0) return true;
            CutCorner();

            Vector3 toTarget = _path[0].transform.position - transform.position;
            toTarget.y = 0f;
            float left = toTarget.magnitude;
            if (left < 0.05f)
            {
                _node = _path[0];
                _path.RemoveAt(0);
                return _path.Count == 0;
            }

            TurnToYaw(YawOf(toTarget));
            float off = Vector3.Angle(transform.forward, toTarget);
            // Pusingan besar dibuat sambil berdiri. Pusingan kecil dibuat sambil terus berjalan.
            if (off > (_pace > 0.3f ? 80f : 42f)) { _pace = Mathf.MoveTowards(_pace, 0f, slowDown * 2f * Time.deltaTime); if (_pace <= 0.05f) return false; }
            if (_mode != Mode.Discovering && WaitForPlayer(toTarget)) return false;
            if (_mode == Mode.Following && FriendInTheWay(toTarget)) { TurnTowards(_seenPoint); return false; }

            float top = _mode == Mode.Following ? followSpeed : moveSpeed;
            top *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(20f, 80f, off));
            // Perlahan sebelum sampai ke hentian terakhir.
            if (_path.Count == 1) top = Mathf.Min(top, Mathf.Sqrt(2f * slowDown * Mathf.Max(0f, left - 0.04f)) + 0.16f);
            _pace = Mathf.MoveTowards(_pace, top, (top > _pace ? speedUp : slowDown * 1.6f) * Time.deltaTime);

            // Arah langkah membelok perlahan, jadi dia melalui selekoh sebagai lengkung.
            Vector3 want = toTarget / left;
            if (_heading == Vector3.zero || !_wasMoving) _heading = want;
            float turn = Mathf.Max(260f * Mathf.Deg2Rad, 2.6f * _pace / left);
            _heading = Vector3.RotateTowards(_heading, want, turn * Time.deltaTime, 0f);
            _moved = true;
            transform.position += _heading * Mathf.Min(_pace * Time.deltaTime, left);
            return false;
        }

        // Jika titik seterusnya sudah boleh dituju terus, jangan berjalan tepat ke tengah selekoh.
        private void CutCorner()
        {
            if (_path.Count < 2) return;
            Vector3 here = transform.position, next = _path[1].transform.position;
            if (Flat(_path[0].transform.position - here) > 0.85f) return;
            Vector3 dir = next - here;
            dir.y = 0f;
            Vector3 low = here + Vector3.up * 0.42f, high = here + Vector3.up * 1.3f;
            if (Physics.CapsuleCast(low, high, 0.30f, dir.normalized, dir.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            _node = _path[0];
            _path.RemoveAt(0);
        }

        // Tunggu sebentar jika pemain menghalang, kemudian tolak lalu supaya laluan tidak boleh disekat.
        private bool WaitForPlayer(Vector3 direction)
        {
            if (Time.time < _ignoreBlockUntil || !PlayerInTheWay(direction)) { _blockedTime = 0f; return false; }
            _blockedTime += Time.deltaTime;
            if (_mode == Mode.Following) return true;
            if (_blockedTime < 1.5f) return true;
            _blockedTime = 0f;
            _ignoreBlockUntil = Time.time + 2.5f;
            if (OnBlocked != null) OnBlocked();
            if (!GameAudio.IsSpeaking(Id)) Speak(blockedLine);
            return false;
        }

        private bool PlayerInTheWay(Vector3 direction)
        {
            if (player.IsHidden) return false;
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            return toPlayer.magnitude < personalSpace && Vector3.Angle(direction, toPlayer) < 60f;
        }

        private void UpdateMood()
        {
            float s = suspicionSystem.Get(detector.ownerId);
            int mood = s >= 60f ? 2 : s >= 30f ? 1 : 0;
            if (mood == _mood) return;

            if (mood > _mood && gameManager.State == GameState.Playing) Speak(mood == 2 ? dangerLine : waryLine);
            _mood = mood;
            Color c = mood == 2 ? dangerEyes : mood == 1 ? waryEyes : calmEyes;
            foreach (Renderer r in eyeRenderers) r.material.color = c;
        }

        public void Say(string line) { Speak(line); }
        private void Speak(string line) { if (OnSpeak != null) OnSpeak(Id, line); }

        // Kepala berpaling dahulu. Badan hanya ikut berpusing apabila sudutnya besar.
        private void Face(Vector3 position)
        {
            Vector3 dir = position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            float yaw = YawOf(dir), off = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, yaw));
            if (off > 32f) _facing = true;
            else if (off < 5f) _facing = false;
            if (_facing) TurnToYaw(yaw);
        }

        private void TurnTowards(Vector3 position)
        {
            Vector3 dir = position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) TurnToYaw(YawOf(dir));
        }

        // Pusingan bermula dan berakhir dengan lembut.
        private void TurnToYaw(float yaw)
        {
            float now = transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, Mathf.SmoothDampAngle(now, yaw, ref _turnVelocity, 0.15f, turnSpeed * 1.25f, Time.deltaTime), 0f);
        }

        private static float YawOf(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }
    }
}
