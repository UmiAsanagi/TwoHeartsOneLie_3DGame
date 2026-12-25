using UnityEngine;

namespace TwoHearts
{
    // Berpegangan tangan dalam Special Mode. Tangannya yang sebenar menghulur ke tapak tangan pemain,
    // kemudian barulah ditukar kepada model genggaman. Genggaman sentiasa dilekatkan pada pergelangannya, jadi ia tidak boleh terputus.
    public class HandClasp : MonoBehaviour
    {
        [Tooltip("Tangan pemain. Bentuk pertama membuka jari.")]
        public SkinnedMeshRenderer mine;
        public GameObject hers;
        [Tooltip("Manset dan hujung lengan bajunya. Paksi z mengikut lengannya yang sebenar.")]
        public Transform cuff;

        // Tempat genggaman dalam ruang badan pemain.
        [System.NonSerialized] public Vector3 home;
        [System.NonSerialized] public Quaternion turn = Quaternion.identity;
        [System.NonSerialized] public float walk;

        public bool IsHeld { get { return _stage == Stage.Held; } }
        public bool IsVisible { get { return _stage != Stage.Away; } }

        private enum Stage { Away, Reaching, Held, Leaving }

        // Pergelangan, arah jari dan tapak tangannya dalam ruang genggaman (lihat clasp2.py).
        private static readonly Vector3 HerWrist = new Vector3(0.0494f, 0.0228f, 0.0820f);
        private static readonly Vector3 HerFingers = new Vector3(-0.401f, -0.446f, -0.800f);
        private static readonly Vector3 HerPalm = new Vector3(-0.743f, 0.669f, 0f);
        private static readonly Vector3 Below = new Vector3(0.05f, -0.62f, -0.15f);

        private Stage _stage;
        private Actor _girl;
        private Vector3 _at;
        private float _clock, _squeeze, _open = 1f;

        public void Bind(Actor girl)
        {
            if (_girl != null) return;
            _girl = girl;
            _girl.BeforePose += Lead;
            _girl.AfterPose += Follow;
            Show();
        }

        private void OnDestroy()
        {
            if (_girl == null) return;
            _girl.BeforePose -= Lead;
            _girl.AfterPose -= Follow;
        }

        // Pemain menghulurkan tangan dan dia menyambutnya.
        public void Reach()
        {
            if (_stage == Stage.Reaching || _stage == Stage.Held) return;
            if (_stage == Stage.Away) _at = home + Below;
            Enter(Stage.Reaching);
        }

        // Sudah berpegangan apabila babak bermula.
        public void HoldNow()
        {
            _at = home;
            _girl.body.GrabNow();
            _open = 0f;
            Enter(Stage.Held);
        }

        public void Release()
        {
            if (_stage != Stage.Reaching && _stage != Stage.Held) return;
            _at = transform.localPosition;
            Enter(Stage.Leaving);
        }

        public void Squeeze() { _squeeze = 1f; }

        private void Enter(Stage next)
        {
            _stage = next;
            _clock = 0f;
            if (next == Stage.Held) _squeeze = 1f;
            Show();
        }

        private void Show()
        {
            bool held = _stage == Stage.Held;
            mine.enabled = _stage != Stage.Away;
            hers.SetActive(held);
            cuff.gameObject.SetActive(held);
            _girl.body.holding = held || _stage == Stage.Reaching;
            // Tepat satu tangan kirinya kelihatan pada bila-bila masa.
            _girl.body.handHidden = held;
        }

        // Selepas dia bergerak, sebelum tulangnya digayakan.
        private void Lead(float dt)
        {
            if (_stage == Stage.Away) return;
            _clock += dt;
            _squeeze = Mathf.MoveTowards(_squeeze, 0f, dt * 2.2f);
            _open = Mathf.MoveTowards(_open, _stage == Stage.Held ? 0f : 1f, dt / 0.18f);
            mine.SetBlendShapeWeight(0, 100f * _open);

            float t = Time.time;
            Vector3 want = home + new Vector3(Mathf.Sin(t * 3.4f) * 0.012f * walk, Mathf.Abs(Mathf.Sin(t * 3.4f)) * 0.014f * walk + Mathf.Sin(t * 1.3f) * 0.004f, Mathf.Sin(t * 1.7f) * 0.030f * walk);
            // Semasa melepaskan, jari dibuka dahulu, kemudian barulah tangan turun.
            if (_stage == Stage.Leaving) want = _clock < 0.16f ? _at : home + Below;
            _at = Vector3.Lerp(_at, want, 1f - Mathf.Exp(-(_stage == Stage.Held ? 14f : 8f) * dt));
            transform.localPosition = _at;
            transform.localRotation = turn;
            transform.localScale = Vector3.one * (1f - 0.09f * Mathf.Sin(_squeeze * Mathf.PI));
            if (_stage == Stage.Leaving)
            {
                if (_clock > 0.9f) Enter(Stage.Away);
                return;
            }

            // Dia menghulur ke tempat genggaman nanti, bukan ke tangan pemain yang masih naik dari bawah.
            Vector3 rise = transform.parent.TransformVector(want - _at);
            BodyRig body = _girl.body;
            body.holdPoint = transform.TransformPoint(HerWrist) + rise;
            body.holdFingers = transform.rotation * HerFingers;
            body.holdPalm = transform.rotation * HerPalm;
        }

        // Tulangnya sudah di tempat akhir untuk frame ini.
        private void Follow(float dt)
        {
            BodyRig body = _girl.body;
            if (_stage == Stage.Reaching)
            {
                bool there = body.Held01 >= 1f && (_at - home).magnitude < 0.05f && Vector3.Distance(body.LeftWrist, body.holdPoint) < 0.05f;
                if (there || _clock > 1.6f) Enter(Stage.Held);
            }
            if (_stage != Stage.Held) return;
            // Jika lengannya tidak sampai, tangan pemain yang mengikut. Jurang antara mereka sentiasa sifar.
            transform.position += body.LeftWrist - transform.TransformPoint(HerWrist);
            cuff.position = body.LeftWrist;
            cuff.rotation = Quaternion.LookRotation(body.LeftElbow - body.LeftWrist, Vector3.up);
        }
    }
}
