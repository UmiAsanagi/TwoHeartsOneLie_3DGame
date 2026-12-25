using UnityEngine;

namespace TwoHearts
{
    // Tangan pemain: mencapai barang, membawanya di hadapan kamera, dan meletakkannya di tempat rahsia.
    [DefaultExecutionOrder(60)]
    public class PlayerHand : MonoBehaviour
    {
        public GameManager gameManager;
        public PlayerInteraction interaction;
        public FirstPersonController controller;
        [Tooltip("Hujung jari. Barang dipegang di sini.")]
        public Transform pinch;
        public SkinnedMeshRenderer mesh;
        public Transform cuff;
        public Transform sleeve;
        public Renderer[] renderers;

        [Tooltip("Pergelangan diukur dari hujung jari. Bahu diukur dari mata, mengikut arah badan dan bukan arah pandangan.")]
        public Vector3 wrist = new Vector3(0.0055f, -0.0323f, -0.136f);
        public Vector3 shoulder = new Vector3(0.21f, -0.31f, -0.10f);
        [Tooltip("Pergelangan tidak boleh bengkok lebih daripada ini.")]
        public float wristBend = 52f;

        private const float ReachSeconds = 0.15f, BringSeconds = 0.38f, LeaveSeconds = 0.32f;
        private static readonly Vector3 Below = new Vector3(0.10f, -0.42f, -0.10f);

        private struct Pose
        {
            public Vector3 p;
            public Quaternion r;
            public Pose(Vector3 p, Quaternion r) { this.p = p; this.r = r; }
            public static Pose Mix(Pose a, Pose b, float t) { return new Pose(Vector3.Lerp(a.p, b.p, t), Quaternion.Slerp(a.r, b.r, t)); }
            public Pose Then(Vector3 position, Quaternion turn) { return new Pose(p + r * position, r * turn); }
        }

        private EvidenceObject _item;
        private Transform _visual;
        private Pose _itemHome, _hand;
        private float _taken = 9f, _left = 9f;
        private float _open, _point, _openGoal, _pointGoal;
        private float _phase, _reach;
        private Vector2 _lag;
        private Quaternion _lastCamera;
        private SneakyTask _task;
        private PlacingAnimation _work;

        private Transform Cam { get { return controller.playerCamera; } }
        private Vector3 Shoulder { get { return Cam.position + Quaternion.Euler(0f, Cam.eulerAngles.y, 0f) * shoulder; } }

        private void Start() { Show(false); _lastCamera = Cam.rotation; }

        private void Show(bool on) { foreach (Renderer r in renderers) r.enabled = on; }

        // Dipanggil oleh PlayerInteraction.
        public void Grab(EvidenceObject item, Transform visual)
        {
            _item = item;
            _visual = visual;
            _itemHome = new Pose(visual.position, visual.rotation);
            _taken = 0f;
            _arm = Vector3.zero;
            _task = null;
            _work = null;
            _reach = 0f;
        }

        public void Drop()
        {
            if (_work != null && _task != null && _task.IsCompleted) _work.Show(1f);
            _work = null;
            _task = null;
            _item = null;
            _visual = null;
            _left = 0f;
        }

        // Tugasan yang sedang dibuat, supaya tangan tahu ke mana hendak pergi.
        public void WorkOn(SneakyTask task)
        {
            if (_task == task) return;
            _task = task;
            _work = task.GetComponent<PlacingAnimation>();
        }

        // Titik lentik ke hadapan semasa menghulurkan sesuatu tanpa tugasan khas (kafe).
        private float Offer { get { return _work == null || _task == null || _task.Progress01 <= 0f ? interaction.HoldProgress : 0f; } }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Sway(dt);
            _taken += dt;
            _left += dt;
            bool busy = _item != null || _left < LeaveSeconds;
            if (renderers.Length > 0 && renderers[0].enabled != busy) Show(busy);
            if (!busy) { controller.Lean(Vector3.zero, dt); return; }

            _openGoal = _pointGoal = 0f;
            Vector3 lean = Vector3.zero;
            if (_item == null)
            {
                // Tangan kosong ditarik balik ke bawah skrin.
                _openGoal = 1f;
                float t = PlacingAnimation.Ease(0f, LeaveSeconds, _left);
                _hand = Pose.Mix(_hand, Rest(Vector3.zero, new Vector3(-30f, -10f, 0f), 1f), Mathf.Clamp01(t * 0.6f));
            }
            else
            {
                Pose carry = Rest(_item.carryPosition, _item.carryRotation, 0f);
                Quaternion grip = Quaternion.Euler(_item.gripRotation);
                Pose item = carry.Then(_item.gripPosition, grip);
                float progress = _task != null && !_task.IsCompleted ? _task.Progress01 : 0f;

                if (_taken < ReachSeconds + BringSeconds) TakeUp(carry, grip);
                else if (_work != null && progress > 0f) lean = Place(carry, item, grip, progress, dt);
                else
                {
                    _reach = Mathf.MoveTowards(_reach, Offer, dt * 3f);
                    carry.p += Cam.forward * (0.24f * PlacingAnimation.Ease(0f, 1f, _reach)) + Cam.up * (0.05f * _reach);
                    _hand = carry;
                    Hold(carry.Then(_item.gripPosition, grip));
                }
            }
            controller.Lean(lean, dt);
            _open = Mathf.MoveTowards(_open, _openGoal, dt * 9f);
            _point = Mathf.MoveTowards(_point, _pointGoal, dt * 9f);
            mesh.SetBlendShapeWeight(0, _open * (1f - _point) * 100f);
            mesh.SetBlendShapeWeight(1, _point * 100f);
            pinch.SetPositionAndRotation(_hand.p, _hand.r);
            if (_visual != null) _visual.SetPositionAndRotation(_itemNow.p, _itemNow.r);
            DrawArm();
        }

        private Vector3 _arm;
        private Pose _itemNow;
        private void Hold(Pose item) { _itemNow = item; }

        // Kedudukan tangan di hadapan kamera, dengan ayunan langkah dan nafas.
        private Pose Rest(Vector3 position, Vector3 euler, float down)
        {
            float sway = GameSettings.Sway ? 1f : 0.25f;
            Vector3 p = position + Below * down;
            p.x += Mathf.Sin(_phase * Mathf.PI) * 0.007f * sway - _lag.x;
            p.y += (Mathf.Abs(Mathf.Cos(_phase * Mathf.PI)) * -0.009f + Mathf.Sin(Time.time * 1.7f) * 0.0022f) * sway + _lag.y;
            Quaternion r = Quaternion.Euler(_lag.y * 160f, -_lag.x * 160f, 0f) * Quaternion.Euler(euler);
            return new Pose(Cam.TransformPoint(p), Cam.rotation * r);
        }

        private void Sway(float dt)
        {
            if (dt <= 0f) return;
            _phase += controller.CurrentSpeed * dt / (controller.IsCrouching ? controller.crouchStep : controller.walkStep);
            Quaternion turn = Quaternion.Inverse(_lastCamera) * Cam.rotation;
            _lastCamera = Cam.rotation;
            Vector3 e = turn.eulerAngles;
            Vector2 moved = new Vector2(Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.x));
            if (moved.magnitude > 40f) moved = Vector2.zero;
            _lag = Vector2.ClampMagnitude(_lag + moved * 0.0022f, 0.045f);
            _lag = Vector2.Lerp(_lag, Vector2.zero, 1f - Mathf.Exp(-9f * dt));
        }

        // Tangan mencapai barang dahulu, kemudian membawanya ke hadapan kamera.
        private void TakeUp(Pose carry, Quaternion grip)
        {
            Quaternion back = Quaternion.Inverse(grip);
            Pose touch = _itemHome.Then(back * -_item.gripPosition, back);
            if (_taken < ReachSeconds)
            {
                float t = PlacingAnimation.Ease(0f, ReachSeconds, _taken);
                _openGoal = 1f;
                _open = 1f - t * 0.6f;
                _hand = Pose.Mix(Rest(_item.carryPosition, _item.carryRotation, 1f), touch, t);
                Hold(_itemHome);
                return;
            }
            float u = PlacingAnimation.Ease(ReachSeconds, ReachSeconds + BringSeconds, _taken);
            _hand = Pose.Mix(touch, carry, u);
            _hand.p += Vector3.up * (0.05f * Mathf.Sin(u * Mathf.PI));
            Hold(_hand.Then(_item.gripPosition, grip));
        }

        // Pulangkan titik yang perlu didekati oleh kepala pemain.
        private Vector3 Place(Pose carry, Pose carried, Quaternion grip, float t, float dt)
        {
            if (t < PlacingAnimation.OpenFrom) _work.Face(Cam.position, _task.placedVisual.transform);
            if (t < PlacingAnimation.OpenTo) _work.Swivel(Cam.position, dt);
            _work.Show(t);
            Pose above = new Pose(_work.above.position, _work.above.rotation), inside = new Pose(_work.inside.position, _work.inside.rotation);
            Pose item = t < PlacingAnimation.SlideFrom ? Pose.Mix(carried, above, PlacingAnimation.Ease(0f, PlacingAnimation.ReachTo, t))
                : Pose.Mix(above, inside, PlacingAnimation.Ease(PlacingAnimation.SlideFrom, PlacingAnimation.SlideTo, t));
            Hold(item);

            Quaternion back = Quaternion.Inverse(grip);
            Pose holding = item.Then(back * -_item.gripPosition, back);
            // Titik cubitan ialah asal tangan, jadi tangan boleh dicondongkan tanpa melepaskan barang.
            if (_work.dropIn) holding.r *= Quaternion.Euler(ArmTilt(holding) * PlacingAnimation.Ease(0f, PlacingAnimation.ReachTo, t), 0f, 0f);
            if (t <= PlacingAnimation.SlideTo) { _hand = holding; return _work.inside.position; }

            // Lepaskan, kemudian tolak pintu atau tekan butang dengan satu jari.
            _openGoal = 1f;
            Pose next = Rest(_item.carryPosition + new Vector3(0.03f, -0.05f, 0.02f), _item.carryRotation, 0f);
            if (_work.push != null)
            {
                _pointGoal = t > PlacingAnimation.SlideTo + 0.02f ? 1f : 0f;
                Quaternion reach = Quaternion.LookRotation(_work.push.position - Shoulder, Vector3.up) * Quaternion.Euler(0f, 0f, 20f);
                next = new Pose(_work.push.position - reach * FingerTip, reach);
                if (_work.key != null && t > PlacingAnimation.CloseTo)
                {
                    Quaternion press = Quaternion.LookRotation(Vector3.Lerp(reach * Vector3.forward, Vector3.down, 0.32f), Vector3.up) * Quaternion.Euler(0f, 0f, 20f);
                    Pose onKey = new Pose(_work.key.position + _work.key.up * 0.012f - press * FingerTip, press);
                    next = Pose.Mix(next, onKey, PlacingAnimation.Ease(PlacingAnimation.CloseTo, PlacingAnimation.KeyFrom + 0.01f, t));
                }
            }
            _hand = Pose.Mix(holding, next, PlacingAnimation.Ease(PlacingAnimation.SlideTo, PlacingAnimation.LeaveTo, t));
            return _work.inside.position;
        }

        // Berapa banyak tangan perlu dicondongkan supaya lengannya datang dari bahu dan tidak melintang di hadapan mata.
        // Beg di atas meja memerlukan lebih banyak kecondongan daripada beg di atas bangku rendah.
        private float ArmTilt(Pose hand)
        {
            Vector3 axis = hand.r * Vector3.right, back = Vector3.ProjectOnPlane(-(hand.r * Vector3.forward), axis), to = Vector3.ProjectOnPlane(Shoulder - hand.p, axis);
            return Mathf.Clamp(Vector3.SignedAngle(back, to, axis) - 18f, 0f, 96f);
        }

        // Hujung telunjuk semasa menunjuk, diukur dari hujung jari yang mencubit.
        private static readonly Vector3 FingerTip = new Vector3(0.012f, -0.004f, 0.044f);

        // Lengan baju direntang dari pergelangan ke bahu, jadi ia tidak pernah kelihatan terputus.
        private void DrawArm()
        {
            Vector3 w = pinch.TransformPoint(wrist), to = Shoulder - w;
            Vector3 d = Vector3.RotateTowards(-(pinch.rotation * Vector3.forward), to.normalized, wristBend * Mathf.Deg2Rad, 0f);
            _arm = _arm == Vector3.zero ? d : Vector3.Slerp(_arm, d, 1f - Mathf.Exp(-22f * Time.deltaTime));
            Quaternion r = Quaternion.LookRotation(_arm, Cam.up);
            cuff.SetPositionAndRotation(w, r);
            sleeve.SetPositionAndRotation(w + _arm.normalized * 0.05f, r);
            sleeve.localScale = new Vector3(1f, 1f, Mathf.Max(0.45f, to.magnitude));
        }
    }
}
