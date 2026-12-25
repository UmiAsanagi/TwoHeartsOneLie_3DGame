using System;
using UnityEngine;

namespace TwoHearts
{
    // Watak tanpa AI, dikawal oleh babak cerita dan Special Mode: berjalan, duduk, memandang dan bercakap.
    public class Actor : MonoBehaviour
    {
        public CharacterId id;
        public BodyRig body;
        public FaceRig face;
        public EmoteBubble emote;
        public string stepSound = "step_tile_";

        [NonSerialized] public Transform lookAt;
        [NonSerialized] public float headLimit = 62f;
        [NonSerialized] public float sit;
        [NonSerialized] public float turnSpeed = 240f;
        [NonSerialized] public bool eyesClosed;
        // Badan dipusing sebanyak ini daripada arah berjalan, supaya dia boleh menoleh kepada orang di sebelahnya.
        [NonSerialized] public float twist;
        // Jika ditetapkan, dia berjalan menghadap arah ini dan hanya condong sedikit ke arah langkahnya.
        // Digunakan semasa berpegangan tangan, supaya tangannya tidak tertarik ke belakang badan.
        [NonSerialized] public float? heading;

        // Dipanggil setiap frame selepas dia bergerak: sebelum dan selepas tulangnya digayakan.
        public event Action<float> BeforePose, AfterPose;

        public bool IsWalking { get; private set; }
        public Vector3 Eyes { get { return body.Head.position + Vector3.up * 0.09f; } }

        private Vector3 _goal;
        private float _speed;
        private float _yaw;
        private BodyPose _pose;
        private float _headYaw, _headPitch;

        private void Awake()
        {
            face.id = id;
            body.Setup(transform);
            face.Setup(body.Head, transform);
            emote.head = body.Head;
            body.energy = id == CharacterId.Karuko ? 0.85f : 1.15f;
            body.OnFootstep += Step;
            _yaw = transform.eulerAngles.y;
        }

        private void Step()
        {
            if (IsWalking || body.Walk01 > 0.4f) GameAudio.Sfx(stepSound + UnityEngine.Random.Range(1, 5), 0.45f, 0.06f);
        }

        public void Place(Vector3 position, float yaw)
        {
            IsWalking = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _yaw = yaw;
            body.Settle();
        }

        public void Face(float yaw) { _yaw = yaw; }
        public void FaceTowards(Vector3 point) { Vector3 d = point - transform.position; _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        public void Walk(Vector3 to, float speed) { _goal = to; _speed = speed; IsWalking = true; }

        public void Act(BodyPose pose, Expression look, Emote icon = Emote.None)
        {
            _pose = pose;
            face.SetMood(look);
            body.tremble = look == Expression.Angry ? 0.7f : 0f;
            body.stiffness = look == Expression.Stare || look == Expression.Hollow ? 1f : 0f;
            body.headTilt = look == Expression.Tender ? 5f : look == Expression.Curious ? (id == CharacterId.Karuko ? 8f : -8f) : 0f;
            if (icon != Emote.None) emote.Show(icon, 2.2f);
        }

        // Pulangkan panjang dialog dalam saat.
        public float Say(string line)
        {
            float length = GameAudio.Speak(id, line, body.Head);
            if (length > 0f) return length;
            face.Talk(line, 22f);
            return line.Length / 16f;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            if (IsWalking)
            {
                Vector3 to = _goal - transform.position;
                to.y = 0f;
                if (to.magnitude < 0.03f) IsWalking = false;
                else
                {
                    _yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    if (heading.HasValue)
                    {
                        float off = Mathf.DeltaAngle(heading.Value, _yaw);
                        _yaw = heading.Value + (Mathf.Abs(off) > 100f ? 0f : Mathf.Clamp(off, -25f, 25f));
                    }
                    _yaw += twist;
                    if (Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, _yaw)) < 50f)
                        transform.position += to.normalized * Mathf.Min(_speed * dt, to.magnitude);
                }
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, _yaw, 0f), turnSpeed * dt);
            body.sit = Mathf.MoveTowards(body.sit, sit, dt * 2.5f);
            body.SetPose(_pose);
            Aim(dt);
            face.eyesClosed = eyesClosed;
            if (BeforePose != null) BeforePose(dt);
            body.Animate(dt);
            if (AfterPose != null) AfterPose(dt);
            face.Animate(dt);
            emote.Animate(dt);
        }

        private void Aim(float dt)
        {
            float yaw = 0f, pitch = 0f;
            face.hasGaze = lookAt != null;
            if (lookAt != null)
            {
                Vector3 local = Quaternion.Inverse(transform.rotation) * (lookAt.position - Eyes);
                yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                // Terlalu jauh ke belakang: jangan putar leher seperti burung hantu.
                if (Mathf.Abs(yaw) > 125f) yaw = pitch = 0f;
                face.gazePoint = lookAt.position;
            }
            float k = 1f - Mathf.Exp(-6f * dt);
            _headYaw = Mathf.Lerp(_headYaw, Mathf.Clamp(yaw, -headLimit, headLimit), k);
            _headPitch = Mathf.Lerp(_headPitch, Mathf.Clamp(pitch, -22f, 25f), k);
            body.headYaw = _headYaw;
            body.headPitch = _headPitch;
        }
    }
}
