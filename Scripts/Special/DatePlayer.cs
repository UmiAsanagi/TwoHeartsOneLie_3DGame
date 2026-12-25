using System;
using UnityEngine;

namespace TwoHearts
{
    // Pemain dalam Special Mode: berjalan perlahan dalam kawasan yang dibenarkan, atau duduk dan memandang sekeliling.
    public class DatePlayer : MonoBehaviour
    {
        public Camera cam;
        public Rect[] areas;            // x dan z
        public Vector3[] blockers;      // x, z, jejari
        public float eyeHeight = 1.60f;

        [NonSerialized] public bool canMove, canLook;
        [NonSerialized] public float speed = 2.4f;
        [NonSerialized] public float seatedYaw, seatedRange = 360f;
        // Jika ditetapkan, W sentiasa menuju ke arah ini walaupun pemain sedang memandangnya.
        [NonSerialized] public float? moveYaw;
        // Diisi oleh ujian automatik.
        [NonSerialized] public Vector2 autoMove;
        [NonSerialized] public Transform autoLook;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Speed { get; private set; }

        private float _step, _bob, _settle;
        private bool _held;
        private Transform _guide;
        private Vector3 _guideOffset;
        private float _guideLeft;

        public void Warp(Vector3 position, float yaw, float pitch = 0f)
        {
            transform.position = position;
            Yaw = yaw;
            Pitch = pitch;
            Apply();
        }

        // Semasa memilih dialog, tetikus menggerakkan kursor sahaja, bukan kepala pemain.
        public void HoldLook(bool on)
        {
            _held = on;
            // Kursor yang baru dikunci semula boleh memberi satu lompatan besar: abaikan seketika.
            if (!on) _settle = 0.15f;
        }

        // Kamera dipandu perlahan-lahan ke arah sesuatu, contohnya apabila dia bercakap.
        public void Guide(Transform target, float seconds, Vector3 offset = default(Vector3)) { _guide = target; _guideLeft = seconds; _guideOffset = offset; }

        // Sudut antara pusat pandangan dan satu titik.
        public float AngleTo(Vector3 point) { return Vector3.Angle(cam.transform.forward, point - cam.transform.position); }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            _settle -= dt;
            if (canLook && !_held && _settle <= 0f && !DateDirector.Auto)
            {
                float k = 2f * GameSettings.SensitivityScale;
                Vector2 look = Keys.Look * k;
                float dx = look.x, dy = look.y;
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > 0.6f) _guideLeft = 0f;
                Yaw += dx;
                Pitch -= dy;
            }
            if (autoLook != null) { _guide = autoLook; _guideOffset = Vector3.zero; _guideLeft = 0.1f; }
            if (_guideLeft > 0f && _guide != null)
            {
                _guideLeft -= dt;
                Vector3 e = Quaternion.LookRotation(_guide.position + _guideOffset - cam.transform.position).eulerAngles;
                float s = 1f - Mathf.Exp(-3.4f * dt);
                Yaw = Mathf.LerpAngle(Yaw, e.y, s);
                Pitch = Mathf.Lerp(Pitch, Mathf.DeltaAngle(0f, e.x), s);
            }
            Pitch = Mathf.Clamp(Pitch, -60f, 55f);
            if (seatedRange < 180f) Yaw = seatedYaw + Mathf.Clamp(Mathf.DeltaAngle(seatedYaw, Yaw), -seatedRange, seatedRange);

            Speed = 0f;
            if (canMove) Move(dt);
            Apply();
        }

        private void Move(float dt)
        {
            Vector2 want = autoMove != Vector2.zero ? autoMove : Keys.Move;
            Vector3 dir = Quaternion.Euler(0f, moveYaw ?? Yaw, 0f) * new Vector3(want.x, 0f, want.y);
            if (dir.sqrMagnitude < 0.01f) return;
            Vector3 before = transform.position;
            Vector3 next = before + dir.normalized * speed * dt;
            foreach (Vector3 b in blockers)
            {
                Vector2 away = new Vector2(next.x - b.x, next.z - b.y);
                if (away.magnitude < b.z) { away = away.normalized * b.z; next.x = b.x + away.x; next.z = b.y + away.y; }
            }
            if (!Allowed(next))
            {
                if (Allowed(new Vector3(next.x, 0f, before.z))) next.z = before.z;
                else if (Allowed(new Vector3(before.x, 0f, next.z))) next.x = before.x;
                else next = before;
            }
            transform.position = next;
            Speed = (next - before).magnitude / dt;
            _step += Speed * dt;
            _bob += Speed * dt * 4.6f;
            if (_step > 0.72f) { _step = 0f; GameAudio.Sfx("step_snow_" + UnityEngine.Random.Range(1, 5), 0.7f, 0.08f); }
        }

        private bool Allowed(Vector3 p)
        {
            foreach (Rect r in areas) if (r.Contains(new Vector2(p.x, p.z))) return true;
            return false;
        }

        private void Apply()
        {
            cam.transform.localPosition = new Vector3(0f, eyeHeight + Mathf.Sin(_bob * 2f) * 0.012f * Mathf.Clamp01(Speed), 0f);
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        }
    }
}
