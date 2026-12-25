using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    // Tetamu kafe: duduk menunggu, ditutup mata, kemudian dipimpin pemain ke meja kejutan.
    public class CafeGuest : MonoBehaviour
    {
        private enum Move { Sitting, Rising, Following, Entering }

        public PartnerStealthAI ai;
        public CharacterVisual visual;
        public FirstPersonController player;
        public GameObject blindfold;
        public GameObject lapBlanket;
        public Collider talkBox;

        [Header("Meja sendiri")]
        public float exitSide = 0.95f;
        public float exitForward = 0.45f;

        [Header("Meja kejutan")]
        public Vector3[] partyPath;
        public float partyYaw;

        [Header("Pergerakan")]
        public float followDistance = 0.95f;
        public float walkSpeed = 2.2f;
        public float sitDrop = 0.32f;

        public CharacterId Id { get { return ai.Id; } }
        public bool Served { get; set; }
        public bool AtParty { get; private set; }
        public bool Calling { get; set; }
        public bool Blindfolded { get { return ai.detector.blind; } }
        public bool IsEntering { get { return _move == Move.Entering; } }

        private Move _move = Move.Sitting;
        private readonly List<Vector3> _trail = new List<Vector3>();
        private Vector3 _exit;
        private float _headHeight;
        private int _pathIndex;
        private int _seatPose;
        private float _seatTimer = 4f;

        private void Awake()
        {
            _headHeight = ai.headPivot.localPosition.y;
            blindfold.SetActive(false);
            visual.sit = 1f;
            ApplySit();
        }

        public void SetBlindfold(bool on)
        {
            blindfold.SetActive(on);
            ai.detector.blind = on;
        }

        // Pemain memegang tangannya. Dia bangun di sisi meja yang dekat dengan pemain.
        public void StartFollowing()
        {
            Vector3 side = transform.right * exitSide;
            if (Vector3.Dot(player.transform.position - transform.position, transform.right) < 0f) side = -side;
            _exit = transform.position + side + transform.forward * exitForward;
            _trail.Clear();
            _move = Move.Rising;
            talkBox.enabled = false;
        }

        public void SitAtParty()
        {
            _pathIndex = 0;
            _move = Move.Entering;
        }

        private void Update()
        {
            GameState state = ai.gameManager.State;
            if (state != GameState.Playing && state != GameState.Discovery) return;

            bool seated = _move == Move.Sitting;
            visual.sit = Mathf.MoveTowards(visual.sit, seated ? 1f : 0f, Time.deltaTime * 2.5f);
            ApplySit();
            Pose();

            switch (_move)
            {
                case Move.Rising:
                    RecordTrail();
                    if (visual.sit < 0.35f && Step(_exit, 1.5f)) _move = Move.Following;
                    break;

                case Move.Following:
                    RecordTrail();
                    if (_trail.Count > 0 && Flat(player.transform.position - transform.position).magnitude > followDistance && Step(_trail[0], walkSpeed))
                        _trail.RemoveAt(0);
                    break;

                case Move.Entering:
                    if (!Step(partyPath[_pathIndex], 1.7f)) break;
                    _pathIndex++;
                    if (_pathIndex < partyPath.Length) break;
                    _move = Move.Sitting;
                    AtParty = true;
                    break;

                case Move.Sitting:
                    if (AtParty) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, partyYaw, 0f), 240f * Time.deltaTime);
                    break;
            }
        }

        // Gaya duduk berubah mengikut kesabaran, kek dan kain penutup mata.
        private void Pose()
        {
            bool k = Id == CharacterId.Karuko;
            if (_move != Move.Sitting)
            {
                visual.Stage(_move == Move.Following ? BodyPose.Reach : BodyPose.None, k ? Expression.Tender : Expression.Blush);
                return;
            }
            float worry = ai.suspicionSystem.Get(Id);
            _seatTimer -= Time.deltaTime;
            if (_seatTimer <= 0f) { _seatTimer = Random.Range(4f, 7f); _seatPose = (_seatPose + 1) % 3; }

            BodyPose pose = _seatPose == 0 ? BodyPose.SitLap : _seatPose == 1 ? (k ? BodyPose.SitCheek : BodyPose.SitTable) : (k ? BodyPose.SitLap : BodyPose.SitChin);
            Expression look = k ? Expression.Smile : Expression.Neutral;
            if (Blindfolded)
            {
                pose = _seatPose == 1 && !k ? BodyPose.Fidget : BodyPose.SitLap;
                look = worry >= 60f ? Expression.Wary : k ? Expression.Smile : Expression.Shy;
            }
            else if (worry >= 60f)
            {
                pose = k ? BodyPose.SitLap : BodyPose.Crossed;
                look = k ? Expression.Stare : Expression.Angry;
            }
            else if (Calling || worry >= 30f)
            {
                pose = k ? BodyPose.SitCheek : BodyPose.SitTable;
                look = k ? Expression.Wary : Expression.Pout;
            }
            else if (Served) look = k ? Expression.Tender : Expression.Smile;
            visual.Stage(pose, look);
        }

        // Ikut jejak langkah pemain, supaya dia tidak menembusi meja.
        private void RecordTrail()
        {
            Vector3 p = player.transform.position;
            p.y = 0f;
            if (_trail.Count == 0 || Vector3.Distance(_trail[_trail.Count - 1], p) > 0.2f) _trail.Add(p);
        }

        // Pulangkan true apabila sampai.
        private bool Step(Vector3 target, float speed)
        {
            Vector3 to = Flat(target - transform.position);
            if (to.magnitude < 0.08f) return true;
            Quaternion look = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 260f * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, look) < 60f)
                transform.position += to.normalized * Mathf.Min(speed * Time.deltaTime, to.magnitude);
            return false;
        }

        private void ApplySit()
        {
            Vector3 h = ai.headPivot.localPosition;
            h.y = _headHeight - sitDrop * visual.sit;
            ai.headPivot.localPosition = h;
            lapBlanket.SetActive(visual.sit > 0.75f);
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
