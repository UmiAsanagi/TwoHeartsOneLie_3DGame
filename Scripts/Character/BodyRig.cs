using System;
using UnityEngine;

namespace TwoHearts
{
    // Menggerakkan tulang melalui kod: langkah kaki yang mencecah lantai, gaya tangan (IK), nafas, kepala dan rambut.
    // Skrip ini tidak tahu tentang AI. CharacterVisual atau PortraitStage yang menentukan gaya dan memanggil Animate.
    public class BodyRig : MonoBehaviour
    {
        [Header("Langkah")]
        public float strideLength = 1.12f;
        public float stepHeight = 0.055f;
        public float armSwing = 17f;
        public float armsDown = 11f;
        [Header("Personaliti")]
        [Tooltip("Lebih tinggi bermakna gerakan lebih bertenaga.")]
        public float energy = 1f;

        // Dikawal dari luar.
        [NonSerialized] public float sit;
        [NonSerialized] public float headYaw, headPitch, headTilt;
        [NonSerialized] public float tremble;
        [NonSerialized] public float stiffness;   // 1: berdiri kaku, hampir tidak bernafas
        // Tangan kiri mengikut satu titik di dunia, contohnya tangan pemain. HandClasp mengawal semua nilai ini.
        [NonSerialized] public bool holding;
        [NonSerialized] public Vector3 holdPoint, holdFingers, holdPalm;
        // Tapak tangan kiri disembunyikan apabila model genggaman mengambil tempatnya.
        [NonSerialized] public bool handHidden;
        private float _hold;
        public event Action OnFootstep;

        public BodyPose Pose { get; private set; }
        // 0 semasa gaya baru bermula, 1 apabila tangan sudah sampai.
        public float Settled { get { return _hasQueued ? 0f : _blend; } }
        public Transform Head { get { return _head; } }
        public Vector3 LeftPalm { get { return _armL.finger1 != null ? _armL.finger1.position : _armL.c.position; } }
        public Vector3 RightPalm { get { return _armR.finger1 != null ? _armR.finger1.position : _armR.c.position; } }
        public Vector3 LeftWrist { get { return _armL.c.position; } }
        public Vector3 LeftElbow { get { return _armL.b.position; } }
        public float Held01 { get { return _hold; } }
        public float Walk01 { get { return _walk; } }

        private class Limb
        {
            public Transform a, b, c;               // bahu-siku-pergelangan atau pinggul-lutut-buku lali
            public Transform finger1, finger2;
            public Quaternion restA, restB, restC;  // relatif kepada akar
            public Vector3 posA, posB, posC;
            public float lengthA, lengthB, side;
            // Gaya sebelum ini, untuk peralihan lancar.
            public Quaternion fromA, fromB, fromC, nowA, nowB, nowC;
            public float fromCurl, nowCurl;
            public Quaternion restF1, restF2;       // jari, tempatan
        }

        private class Strand
        {
            public Transform bone;
            public Vector3 localTip;
            public float limit, stiff, damp;
            public Vector3 tip, velocity;
        }

        private Transform _root;
        private Transform[] _bones;
        private Quaternion[] _rest;
        private Transform _hips, _spine, _chest, _neck, _head;
        private Vector3 _hipsRest, _hipsPos, _chestPos, _headPos;
        private Quaternion _hipsRot, _chestRot, _headRot;
        private Limb _armL, _armR, _legL, _legR;
        private Strand[] _hair;

        private Vector3 _lastPosition, _lastWorld;
        private Transform _lastParent;
        private float _lastYaw, _phase, _walk, _turning, _speed;
        private float _shift, _shiftTarget, _nextShift;
        private float _time, _seed;
        private float _nod, _hop = 1f;
        private PoseData _pose = PoseLibrary.Get(BodyPose.None);
        private BodyPose _queued;
        private bool _hasQueued;
        private float _blend = 1f, _blendTime = 0.4f, _queuedTime;
        private Vector3 _spineTurn, _chestTurn, _headTurn, _hipMove;

        private bool _ready;

        // root: objek watak yang bergerak (model berada di bawahnya).
        public void Setup(Transform root)
        {
            if (_ready) return;
            _ready = true;
            _root = root;
            _seed = UnityEngine.Random.value * 50f;
            _bones = GetComponentsInChildren<Transform>(true);
            _rest = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++) _rest[i] = _bones[i].localRotation;

            _hips = Find("Hips"); _spine = Find("Spine"); _chest = Find("Chest"); _neck = Find("Neck"); _head = Find("Head");
            _hipsRest = _hips.localPosition;
            _hipsPos = RootPoint(_hips); _chestPos = RootPoint(_chest); _headPos = RootPoint(_head);
            _hipsRot = RootTurn(_hips); _chestRot = RootTurn(_chest); _headRot = RootTurn(_head);
            _armL = MakeLimb("LeftUpperArm", "LeftLowerArm", "LeftHand", -1f);
            _armR = MakeLimb("RightUpperArm", "RightLowerArm", "RightHand", 1f);
            _legL = MakeLimb("LeftUpperLeg", "LeftLowerLeg", "LeftFoot", -1f);
            _legR = MakeLimb("RightUpperLeg", "RightLowerLeg", "RightFoot", 1f);
            _armL.finger1 = FindOptional("LeftFingers1"); _armL.finger2 = FindOptional("LeftFingers2");
            _armR.finger1 = FindOptional("RightFingers1"); _armR.finger2 = FindOptional("RightFingers2");
            foreach (Limb arm in new[] { _armL, _armR })
                if (arm.finger1 != null) { arm.restF1 = arm.finger1.localRotation; arm.restF2 = arm.finger2.localRotation; }

            System.Collections.Generic.List<Strand> hair = new System.Collections.Generic.List<Strand>();
            AddStrand(hair, "Pony1", "Pony2", 0.055f, 130f, 7f);
            AddStrand(hair, "Pony2", null, 0.085f, 95f, 6f);
            AddStrand(hair, "HairBack1", "HairBack2", 0.022f, 130f, 9f);
            AddStrand(hair, "HairBack2", null, 0.035f, 100f, 7f);
            AddStrand(hair, "HairLeft", null, 0.028f, 120f, 7f);
            AddStrand(hair, "HairRight", null, 0.028f, 120f, 7f);
            _hair = hair.ToArray();
            Settle();
        }

        // Selepas watak dipindahkan secara mendadak, supaya kaki dan rambut tidak tersentak.
        public void Settle()
        {
            _lastParent = _root.parent;
            _lastPosition = _root.localPosition;
            _lastWorld = _root.position;
            _lastYaw = _root.eulerAngles.y;
            foreach (Strand s in _hair) { s.tip = s.bone.TransformPoint(s.localTip); s.velocity = Vector3.zero; }
        }

        public void SetPose(BodyPose pose, float seconds = 0.42f)
        {
            if (_hasQueued ? _queued == pose : Pose == pose) return;
            // Tangan di belakang mesti turun dahulu, jika tidak ia menembusi badan.
            bool behind = Pose == BodyPose.HandsBack || pose == BodyPose.HandsBack;
            if (behind && Pose != BodyPose.None && pose != BodyPose.None)
            {
                _hasQueued = true;
                _queued = pose;
                _queuedTime = seconds;
                Begin(BodyPose.None, seconds * 0.6f);
                return;
            }
            _hasQueued = false;
            Begin(pose, seconds);
        }

        public void Nod() { _nod = 1f; }
        public void Hop() { if (_hop >= 1f) _hop = 0f; }

        private void Begin(BodyPose pose, float seconds)
        {
            Pose = pose;
            _pose = PoseLibrary.Get(pose);
            _blend = 0f;
            _blendTime = Mathf.Max(0.05f, seconds);
            foreach (Limb arm in new[] { _armL, _armR })
            {
                arm.fromA = arm.nowA; arm.fromB = arm.nowB; arm.fromC = arm.nowC;
                arm.fromCurl = arm.nowCurl;
            }
        }

        // ---------- Setiap frame ----------

        public void Animate(float dt)
        {
            if (dt <= 0f || !_ready) return;
            dt = Mathf.Min(dt, 0.05f);
            _time += dt;
            for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = _rest[i];

            MeasureMovement(dt);
            BlendTorso(dt);
            float breath = Mathf.Sin((_time + _seed) * 1.7f) * (1f - 0.8f * stiffness);
            PoseTorso(breath);
            PlaceLeg(_legL, 0f);
            PlaceLeg(_legR, 0.5f);

            _blend = Mathf.MoveTowards(_blend, 1f, dt / _blendTime);
            PlaceArm(_armL, Wiggle(_pose.left, -1f, breath), breath);
            PlaceArm(_armR, Wiggle(_pose.right, 1f, breath), breath);
            HoldOn(dt);
            if (_blend >= 1f && _hasQueued) { _hasQueued = false; Begin(_queued, _queuedTime); }

            PoseHead(breath);
            foreach (Strand s in _hair) Swing(s, dt);
        }

        private void MeasureMovement(float dt)
        {
            // Langkah diukur terhadap induknya. Kabin roda ferris yang bergerak bukan bermakna dia sedang berjalan.
            if (_root.parent != _lastParent) Settle();
            Vector3 step = _root.localPosition - _lastPosition;
            if (_root.parent != null) step = _root.parent.TransformVector(step);
            // Rambut dibawa bersama induk, supaya ia tidak ditiup oleh gerakan kabin.
            Vector3 carried = _root.position - _lastWorld - step;
            foreach (Strand s in _hair) s.tip += carried;
            _lastPosition = _root.localPosition;
            _lastWorld = _root.position;
            step.y = 0f;
            float moved = step.magnitude;
            if (moved > 1f) { moved = 0f; Settle(); }
            _speed = Mathf.Lerp(_speed, moved / dt, 1f - Mathf.Exp(-14f * dt));
            // Orang yang duduk tidak melangkah.
            _walk = Mathf.MoveTowards(_walk, Mathf.Clamp01(_speed / 0.9f) * (1f - sit), dt * 4.5f);

            float yaw = _root.eulerAngles.y;
            float turned = Mathf.Abs(Mathf.DeltaAngle(_lastYaw, yaw));
            _lastYaw = yaw;
            bool pivot = turned / dt > 40f && _walk < 0.35f && sit < 0.2f;
            _turning = Mathf.MoveTowards(_turning, pivot ? 1f : 0f, dt * (pivot ? 9f : 4f));

            float before = _phase;
            // Berundur: kitaran kaki diputar ke belakang.
            float change = moved / Stride() * (Vector3.Dot(step, _root.forward) < -0.5f * moved ? -1f : 1f) + _turning * dt * 1.7f;
            _phase = Mathf.Repeat(_phase + change, 1f);
            bool landed = change >= 0f ? _phase < before || (before < 0.5f && _phase >= 0.5f) : _phase > before || (before >= 0.5f && _phase < 0.5f);
            if (landed && (_walk > 0.3f || _turning > 0.5f) && OnFootstep != null) OnFootstep();
        }

        private float Stride() { return Mathf.Lerp(0.7f, strideLength, Mathf.Clamp01(_speed / 1.5f)); }

        private void BlendTorso(float dt)
        {
            float k = 1f - Mathf.Exp(-7f * dt);
            _spineTurn = Vector3.Lerp(_spineTurn, _pose.spine, k);
            _chestTurn = Vector3.Lerp(_chestTurn, _pose.chest, k);
            _headTurn = Vector3.Lerp(_headTurn, _pose.head, k);
            _hipMove = Vector3.Lerp(_hipMove, _pose.hips, k);

            // Berat badan beralih dari satu kaki ke kaki lain semasa berdiri.
            if (_time > _nextShift)
            {
                _nextShift = _time + UnityEngine.Random.Range(3.5f, 7.5f) / energy;
                _shiftTarget = _shiftTarget > 0f ? UnityEngine.Random.Range(-1f, -0.4f) : UnityEngine.Random.Range(0.4f, 1f);
            }
            _shift = Mathf.Lerp(_shift, _shiftTarget * (1f - _walk) * (1f - sit) * (1f - stiffness), 1f - Mathf.Exp(-2.6f * dt));
            _nod = Mathf.MoveTowards(_nod, 0f, dt * 2.6f);
            _hop = Mathf.MoveTowards(_hop, 1f, dt * 3.4f);
        }

        private float HopHeight { get { return _hop < 1f ? 0.055f * Mathf.Sin(_hop * Mathf.PI) : 0f; } }

        private void PoseTorso(float breath)
        {
            float p = _phase * Mathf.PI * 2f;
            float stance = Mathf.Cos(p - 0.31f * Mathf.PI * 2f);
            float bob = Mathf.Cos(2f * p - 0.62f * Mathf.PI * 2f);
            float idle = 1f - _walk;

            Vector3 hip = _hipMove;
            hip.x += -0.014f * stance * _walk + 0.020f * _shift;
            hip.y += (0.013f * bob - 0.024f) * _walk - 0.004f * Mathf.Abs(_shift) - 0.010f * _turning - 0.32f * sit + HopHeight;
            _hips.localPosition = _hipsRest;
            _hips.position += _root.rotation * hip;

            Turn(_hips, Vector3.up, 5f * Mathf.Cos(p) * _walk + 3f * _shift);
            Turn(_hips, Vector3.forward, -2.4f * stance * _walk - 2.2f * _shift);
            TurnBy(_spine, _spineTurn);
            Turn(_spine, Vector3.forward, 1.6f * stance * _walk + 2.6f * _shift);
            Turn(_spine, Vector3.up, Mathf.Sin((_time + _seed) * 0.43f) * 1.6f * idle * (1f - stiffness));
            TurnBy(_chest, _chestTurn);
            Turn(_chest, Vector3.up, -9f * Mathf.Cos(p) * _walk - 2.5f * _shift);
            Turn(_chest, Vector3.right, breath * 0.8f + 2f * _walk * energy);
            if (tremble > 0f)
            {
                Turn(_chest, Vector3.forward, (Mathf.PerlinNoise(_time * 17f, 1f) - 0.5f) * 2.4f * tremble);
                Turn(_chest, Vector3.right, (Mathf.PerlinNoise(_time * 19f, 7f) - 0.5f) * 2.0f * tremble);
            }
        }

        // ---------- Kaki ----------

        private void PlaceLeg(Limb leg, float offset)
        {
            const float duty = 0.62f;
            float f = Mathf.Repeat(_phase + offset, 1f);
            float reach = duty * Stride();
            float front = reach * 0.35f, back = -reach * 0.65f;
            float z, lift = 0f, pitch;
            if (f < duty)
            {
                // Kaki di lantai: bergerak ke belakang sama laju dengan badan ke depan, jadi tidak tergelincir.
                float u = f / duty;
                z = Mathf.Lerp(front, back, u);
                pitch = u < 0.14f ? Mathf.Lerp(-15f, 0f, u / 0.14f) : u > 0.62f ? 42f * Mathf.Pow((u - 0.62f) / 0.38f, 1.4f) : 0f;
            }
            else
            {
                float v = (f - duty) / (1f - duty);
                z = Mathf.Lerp(back, front, v * v * (3f - 2f * v));
                lift = Mathf.Sin(v * Mathf.PI) * stepHeight;
                pitch = v < 0.45f ? Mathf.Lerp(42f, 4f, v / 0.45f) : Mathf.Lerp(4f, -15f, (v - 0.45f) / 0.55f);
            }

            float pivotLift = f >= duty ? Mathf.Sin((f - duty) / (1f - duty) * Mathf.PI) * 0.03f * _turning * (1f - _walk) : 0f;
            pitch *= _walk;
            Vector3 ankle = leg.posC;
            ankle.x *= Mathf.Lerp(1f, 0.6f, _walk);
            ankle.z += z * _walk;
            ankle.y += lift * _walk + pivotLift + HopHeight * 0.8f;
            if (pitch > 0f)
            {
                // Tumit terangkat: buku lali berputar mengelilingi hujung kaki.
                float a = pitch * Mathf.Deg2Rad;
                ankle.y += Mathf.Sin(a) * 0.115f;
                ankle.z += (1f - Mathf.Cos(a)) * 0.115f;
            }

            Quaternion r = _root.rotation;
            Quaternion a1, b1;
            SolveTwoBone(leg, _root.TransformPoint(ankle), r * new Vector3(leg.side * 0.10f, 0f, 1f), r, new Vector3(0f, 0f, 1f), out a1, out b1);
            Quaternion foot = r * Quaternion.AngleAxis(leg.side * 6f, Vector3.up) * Quaternion.AngleAxis(pitch, Vector3.right) * leg.restC;

            if (sit > 0f)
            {
                a1 = Quaternion.Slerp(a1, r * Quaternion.AngleAxis(-84f, Vector3.right) * leg.restA, sit);
                b1 = Quaternion.Slerp(b1, r * leg.restB, sit);
                foot = Quaternion.Slerp(foot, r * leg.restC, sit);
            }
            leg.a.rotation = a1;
            leg.b.rotation = b1;
            leg.c.rotation = foot;
        }

        // ---------- Tangan ----------

        // Gerakan kecil di atas gaya: melambai, bersorak, gelisah.
        private Hand Wiggle(Hand h, float side, float breath)
        {
            if (h.space == HandSpace.Free) return h;
            h.wrist.y += breath * 0.003f;
            float t = _time * energy;
            switch (Pose)
            {
                case BodyPose.Wave:
                case BodyPose.WaveLeft:
                    float w = Mathf.Sin(t * 11f);
                    h.fingers = Quaternion.AngleAxis(24f * w, Vector3.forward) * h.fingers;
                    h.wrist.x -= 0.022f * w;
                    break;
                case BodyPose.Cheer:
                    h.wrist.y += 0.045f * Mathf.Abs(Mathf.Sin(t * 7f));
                    break;
                case BodyPose.Fidget:
                    h.fingers = Quaternion.AngleAxis(9f * Mathf.Sin(t * 5f + side), Vector3.up) * h.fingers;
                    h.wrist.z += 0.008f * Mathf.Sin(t * 5f + side * 1.5f);
                    break;
                case BodyPose.Stretch:
                    h.wrist.y += 0.012f * Mathf.Sin(t * 2.2f);
                    break;
                case BodyPose.Read:
                    // Sesekali tangan kanan menyelak muka surat.
                    if (side > 0f) { float turn = Pulse(_time, 5.2f, 0.7f); h.wrist += new Vector3(-0.10f, 0.055f, 0.015f) * turn; }
                    break;
                case BodyPose.Drink:
                    if (side > 0f)
                    {
                        float sip = Sip;
                        h.wrist = Vector3.Lerp(h.wrist, new Vector3(0.090f, 1.312f, 0.172f), sip);
                        h.fingers = Vector3.Slerp(h.fingers, new Vector3(-0.62f, 0.55f, 0.56f), sip);
                    }
                    break;
                case BodyPose.Wash:
                    if (side > 0f) h.wrist += new Vector3(Mathf.Cos(t * 5.4f) * 0.036f, 0f, Mathf.Sin(t * 5.4f) * 0.034f);
                    else h.wrist.y += 0.006f * Mathf.Sin(t * 2.1f);
                    break;
                case BodyPose.Wipe:
                    if (side > 0f) h.wrist += new Vector3(Mathf.Sin(t * 3.7f) * 0.135f, Mathf.Sin(t * 0.9f) * 0.075f, -Mathf.Abs(Mathf.Sin(t * 3.7f)) * 0.012f);
                    break;
                case BodyPose.Sweep:
                    // Tangan bawah menghayun batang penyapu, tangan atas menjadi paksinya.
                    float swing = Mathf.Sin(t * 2.75f);
                    h.wrist += side < 0f ? new Vector3(swing * 0.060f, 0f, 0.015f * Mathf.Cos(t * 2.75f)) : new Vector3(-swing * 0.012f, 0f, 0f);
                    break;
                case BodyPose.Water:
                    if (side > 0f) h.wrist += new Vector3(Mathf.Sin(t * 0.9f) * 0.055f, 0f, Mathf.Sin(t * 1.7f) * 0.010f);
                    break;
                case BodyPose.Peek:
                    if (side > 0f) h.wrist += new Vector3(Mathf.Sin(t * 3.1f) * 0.022f, Mathf.Sin(t * 2.3f) * 0.014f, 0f);
                    break;
            }
            if (tremble > 0f)
            {
                h.wrist.x += (Mathf.PerlinNoise(_time * 21f, side) - 0.5f) * 0.012f * tremble;
                h.wrist.y += (Mathf.PerlinNoise(_time * 23f, side + 4f) - 0.5f) * 0.012f * tremble;
            }
            return h;
        }

        // 0 kebanyakan masa, naik ke 1 dan turun semula sekali setiap beberapa saat.
        private static float Pulse(float time, float every, float width)
        {
            float t = Mathf.Repeat(time, every) / width;
            return t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);
        }

        // Berapa dekat cawan ke mulut semasa gaya Drink.
        public float Sip { get { return Mathf.Pow(Pulse(_time, 4.6f, 1.9f), 0.7f); } }

        // Arah jari dan tapak tangan kanan dalam dunia, untuk memasang barang pada tangan.
        public Quaternion RightGrip
        {
            get
            {
                Quaternion moved = _armR.c.rotation * Quaternion.Inverse(_armR.restC);
                return Quaternion.LookRotation(moved * new Vector3(0.27f, -0.96f, 0.02f), moved * new Vector3(-0.96f, -0.27f, 0f));
            }
        }

        private void PlaceArm(Limb arm, Hand h, float breath)
        {
            Quaternion a, b, c;
            float curl;
            if (h.space == HandSpace.Free) { SwingArm(arm, breath, out a, out b, out c); curl = 0.16f; }
            else { ReachArm(arm, h, out a, out b, out c); curl = h.curl; }

            Quaternion toRoot = Quaternion.Inverse(_root.rotation);
            float t = _blend * _blend * (3f - 2f * _blend);
            arm.nowA = _blend >= 1f ? toRoot * a : Quaternion.Slerp(arm.fromA, toRoot * a, t);
            arm.nowB = _blend >= 1f ? toRoot * b : Quaternion.Slerp(arm.fromB, toRoot * b, t);
            arm.nowC = _blend >= 1f ? toRoot * c : Quaternion.Slerp(arm.fromC, toRoot * c, t);
            arm.nowCurl = Mathf.Lerp(arm.fromCurl, curl, t);
            arm.a.rotation = _root.rotation * arm.nowA;
            arm.b.rotation = _root.rotation * arm.nowB;
            arm.c.rotation = _root.rotation * arm.nowC;
            Curl(arm, arm.nowCurl);
        }

        private void HoldOn(float dt)
        {
            _hold = Mathf.MoveTowards(_hold, holding ? 1f : 0f, dt * 3f);
            float t = _hold * _hold * (3f - 2f * _hold);
            _armL.c.localScale = Vector3.one * (handHidden ? 0.02f : 1f);
            if (_hold <= 0f) return;
            Quaternion a, b;
            // Tangan di hadapan: siku ke bawah. Tangan yang dihulur ke belakang: siku ke belakang, bukan menembusi badan.
            float behind = Mathf.InverseLerp(0.12f, -0.12f, _root.InverseTransformPoint(holdPoint).z);
            Vector3 pole = Vector3.Slerp(new Vector3(-0.35f, -1f, -0.15f), new Vector3(-0.35f, -0.25f, -1f), behind);
            SolveTwoBone(_armL, holdPoint, _root.rotation * pole, _root.rotation, new Vector3(-0.35f, 0f, -1f), out a, out b);
            _armL.a.rotation = Quaternion.Slerp(_armL.a.rotation, a, t);
            _armL.b.rotation = Quaternion.Slerp(_armL.b.rotation, b, t);
            // Tapak tangan menghala ke tangan pemain, sama seperti dalam model genggaman.
            _armL.c.rotation = Quaternion.Slerp(_root.rotation * _armL.nowC, PalmTurn(_armL, holdFingers, holdPalm), t);
            if (_armL.finger1 == null) return;
            _armL.finger1.localRotation = _armL.restF1;
            _armL.finger2.localRotation = _armL.restF2;
            Curl(_armL, Mathf.Lerp(_armL.nowCurl, 0.12f, t));
        }

        // Mula babak dalam keadaan sudah berpegangan.
        public void GrabNow() { holding = true; _hold = 1f; }

        private static Quaternion PalmTurn(Limb arm, Vector3 fingers, Vector3 palm)
        {
            Vector3 f = new Vector3(0.27f * arm.side, -0.96f, 0.02f), p = new Vector3(-0.96f * arm.side, -0.27f, 0f);
            return Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(Quaternion.LookRotation(f, p)) * arm.restC;
        }

        private void SwingArm(Limb arm, float breath, out Quaternion a, out Quaternion b, out Quaternion c)
        {
            float s = Mathf.Cos(_phase * Mathf.PI * 2f) * (arm.side < 0f ? 1f : -1f);
            Turn(arm.a, Vector3.forward, -arm.side * (armsDown + breath * 0.5f + 2f * _walk));
            Turn(arm.a, Vector3.right, s * armSwing * energy * _walk - 2f - 16f * sit);
            Turn(arm.b, Vector3.right, -9f - (6f - 9f * s) * _walk * energy - 34f * sit);
            a = arm.a.rotation; b = arm.b.rotation; c = arm.c.rotation;
        }

        private void ReachArm(Limb arm, Hand h, out Quaternion a, out Quaternion b, out Quaternion c)
        {
            Transform bone = h.space == HandSpace.Head ? _head : h.space == HandSpace.Chest ? _chest : _hips;
            Vector3 origin = h.space == HandSpace.Head ? _headPos : h.space == HandSpace.Chest ? _chestPos : _hipsPos;
            Quaternion rest = h.space == HandSpace.Head ? _headRot : h.space == HandSpace.Chest ? _chestRot : _hipsRot;
            // frame: menukar arah ruang watak kepada dunia, mengikut condong tulang rujukan.
            Quaternion frame = bone.rotation * Quaternion.Inverse(rest);
            Vector3 target = bone.position + frame * (h.wrist - origin);
            SolveTwoBone(arm, target, frame * h.elbow, _root.rotation, new Vector3(0.35f * arm.side, 0f, -1f), out a, out b);
            c = PalmTurn(arm, frame * h.fingers, frame * h.palm);
        }

        private void Curl(Limb arm, float amount)
        {
            if (arm.finger1 == null) return;
            Quaternion moved = arm.c.rotation * Quaternion.Inverse(arm.restC);
            Vector3 axis = moved * Vector3.Cross(new Vector3(0.27f * arm.side, -0.96f, 0.02f), new Vector3(-0.96f * arm.side, -0.27f, 0f));
            arm.finger1.rotation = Quaternion.AngleAxis(70f * amount, axis) * arm.finger1.rotation;
            arm.finger2.rotation = Quaternion.AngleAxis(85f * amount, axis) * arm.finger2.rotation;
        }

        // Dua tulang ke satu sasaran. pole: arah siku atau lutut. restPole: arah yang sama dalam ruang akar semasa rehat.
        private void SolveTwoBone(Limb l, Vector3 target, Vector3 pole, Quaternion root, Vector3 restPole, out Quaternion a, out Quaternion b)
        {
            Vector3 start = l.a.position;
            Vector3 dir = target - start;
            float d = Mathf.Clamp(dir.magnitude, 0.05f, (l.lengthA + l.lengthB) * 0.9995f);
            dir.Normalize();
            pole -= dir * Vector3.Dot(pole, dir);
            pole.Normalize();
            float cos = Mathf.Clamp((l.lengthA * l.lengthA + d * d - l.lengthB * l.lengthB) / (2f * l.lengthA * d), -1f, 1f);
            Vector3 mid = start + dir * (l.lengthA * cos) + pole * (l.lengthA * Mathf.Sqrt(1f - cos * cos));
            Vector3 end = start + dir * d;
            a = Quaternion.LookRotation(mid - start, pole) * Quaternion.Inverse(Quaternion.LookRotation(l.posB - l.posA, restPole)) * l.restA;
            b = Quaternion.LookRotation(end - mid, pole) * Quaternion.Inverse(Quaternion.LookRotation(l.posC - l.posB, restPole)) * l.restB;
        }

        // ---------- Kepala dan rambut ----------

        private void PoseHead(float breath)
        {
            float nod = Mathf.Sin(_nod * Mathf.PI * 2f) * 5f * _nod;
            float pitch = headPitch + nod - breath * 0.4f + _headTurn.x;
            float yaw = headYaw + _headTurn.y;
            Turn(_neck, Vector3.up, yaw * 0.35f);
            Turn(_head, Vector3.up, yaw * 0.65f);
            Quaternion facing = _root.rotation * Quaternion.Euler(0f, yaw, 0f);
            _neck.rotation = Quaternion.AngleAxis(pitch * 0.3f, facing * Vector3.right) * _neck.rotation;
            _head.rotation = Quaternion.AngleAxis(pitch * 0.7f, facing * Vector3.right) * _head.rotation;
            float tilt = headTilt + _headTurn.z + Mathf.Sin((_time + _seed) * 0.61f) * 1.2f * (1f - stiffness);
            _head.rotation = Quaternion.AngleAxis(tilt, facing * Vector3.forward) * _head.rotation;
        }

        private void AddStrand(System.Collections.Generic.List<Strand> list, string bone, string next, float limit, float stiff, float damp)
        {
            Transform t = FindOptional(bone);
            if (t == null) return;
            Transform n = next != null ? FindOptional(next) : null;
            Vector3 tip = n != null ? n.position : t.position + _root.rotation * new Vector3(0f, -0.16f, -0.01f);
            list.Add(new Strand { bone = t, localTip = t.InverseTransformPoint(tip), limit = limit, stiff = stiff, damp = damp });
        }

        // Hujung rambut mengejar kedudukan asal seperti spring.
        private void Swing(Strand s, float dt)
        {
            Vector3 target = s.bone.TransformPoint(s.localTip);
            s.velocity += (target - s.tip) * (s.stiff * dt);
            s.velocity *= Mathf.Exp(-s.damp * dt);
            s.tip += s.velocity * dt;
            Vector3 offset = Vector3.ClampMagnitude(s.tip - target, s.limit);
            s.tip = target + offset;
            Vector3 rest = target - s.bone.position;
            s.bone.rotation = Quaternion.FromToRotation(rest, rest + offset) * s.bone.rotation;
        }

        // ---------- Pembantu ----------

        private void Turn(Transform bone, Vector3 localAxis, float angle)
        {
            bone.rotation = Quaternion.AngleAxis(angle, _root.TransformDirection(localAxis)) * bone.rotation;
        }

        private void TurnBy(Transform bone, Vector3 angles)
        {
            Turn(bone, Vector3.right, angles.x);
            Turn(bone, Vector3.up, angles.y);
            Turn(bone, Vector3.forward, angles.z);
        }

        private Vector3 RootPoint(Transform t) { return _root.InverseTransformPoint(t.position); }
        private Quaternion RootTurn(Transform t) { return Quaternion.Inverse(_root.rotation) * t.rotation; }

        private Limb MakeLimb(string a, string b, string c, float side)
        {
            Limb l = new Limb { a = Find(a), b = Find(b), c = Find(c), side = side };
            l.restA = RootTurn(l.a); l.restB = RootTurn(l.b); l.restC = RootTurn(l.c);
            l.posA = RootPoint(l.a); l.posB = RootPoint(l.b); l.posC = RootPoint(l.c);
            l.lengthA = Vector3.Distance(l.posA, l.posB);
            l.lengthB = Vector3.Distance(l.posB, l.posC);
            l.nowA = l.fromA = l.restA; l.nowB = l.fromB = l.restB; l.nowC = l.fromC = l.restC;
            return l;
        }

        private Transform Find(string boneName)
        {
            Transform found = FindOptional(boneName);
            if (found != null) return found;
            Debug.LogError("[Model] Tulang tidak dijumpai: " + boneName);
            return transform;
        }

        // Hanya tulang tanpa mesh, kerana mesh kepala juga boleh bernama "Head".
        private Transform FindOptional(string boneName)
        {
            foreach (Transform t in _bones)
                if (t.name == boneName && t.GetComponent<Renderer>() == null) return t;
            return null;
        }
    }
}
