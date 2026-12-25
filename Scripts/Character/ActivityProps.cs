using System;
using UnityEngine;

namespace TwoHearts
{
    // Barang yang dipegang gadis semasa melakukan sesuatu: buku, cawan, penyiram bunga, span, pemadam dan penyapu.
    // Barang muncul apabila gayanya sudah hampir siap, dan mengikut tangan setiap frame.
    public class ActivityProps : MonoBehaviour
    {
        public Transform book, mug, can, sponge, plate, eraser, broom;
        public ParticleSystem pour;

        private BodyPose _shown = BodyPose.None;
        private float _size;
        private AudioSource _sound;
        private AudioLowPassFilter _muffle;
        private float _check, _wall = 1f;
        private float _nextPage;

        public bool Holding { get { return _shown != BodyPose.None; } }

        // Kejutan yang baru dijumpainya. Ia diangkat dari tempatnya apabila dia mula membacanya.
        [NonSerialized] public Transform gift;
        private bool _lifted;
        private float _half;
        private Vector3 _giftAt;
        private Quaternion _giftTurn;

        private Transform[] All { get { return new[] { book, mug, can, sponge, plate, eraser, broom }; } }

        private void Awake()
        {
            foreach (Transform t in All) if (t != null) t.gameObject.SetActive(false);
            _sound = gameObject.AddComponent<AudioSource>();
            _sound.playOnAwake = false;
            _sound.loop = true;
            _sound.spatialBlend = 1f;
            _sound.minDistance = 1.2f;
            _sound.maxDistance = 9f;
            _sound.rolloffMode = AudioRolloffMode.Linear;
            _sound.volume = 0f;
        }

        private static string LoopOf(BodyPose pose)
        {
            switch (pose)
            {
                case BodyPose.Water: return "water_pour";
                case BodyPose.Wash: return "sink";
                case BodyPose.Sweep: return "broom";
                case BodyPose.Wipe: return "eraser_wipe";
                default: return "";
            }
        }

        private static bool Uses(BodyPose pose)
        {
            return pose == BodyPose.Read || pose == BodyPose.Drink || pose == BodyPose.Water || pose == BodyPose.Wash || pose == BodyPose.Wipe || pose == BodyPose.Sweep;
        }

        // Dipanggil selepas badan dianimasikan.
        public void Follow(BodyRig body, Transform root, float dt)
        {
            BodyPose want = gift == null && Uses(body.Pose) && body.Settled > 0.55f ? body.Pose : BodyPose.None;
            if (gift != null) Present(body, root, dt);
            if (want != _shown)
            {
                // Kecilkan barang lama dahulu, kemudian tukar.
                _size = Mathf.MoveTowards(_size, 0f, dt * 9f);
                if (_size <= 0f) { _shown = want; Toggle(); }
            }
            else _size = Mathf.MoveTowards(_size, _shown == BodyPose.None ? 0f : 1f, dt * 7f);
            Sound(dt);
            if (_shown == BodyPose.None) return;

            Vector3 left = body.LeftPalm, right = body.RightPalm;
            Quaternion facing = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            float t = Time.time;
            switch (_shown)
            {
                case BodyPose.Read:
                    Vector3 at = (left + right) * 0.5f + facing * new Vector3(0f, 0.030f, 0.020f);
                    Vector3 normal = (body.Head.position + Vector3.up * 0.10f - at).normalized;
                    at += normal * 0.012f;
                    Put(book, at, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing * Vector3.forward + Vector3.up * 0.2f, normal), normal));
                    if (t > _nextPage) { _nextPage = t + 5.2f; if (_size >= 1f) OneShot("page_turn", 0.5f); }
                    break;
                case BodyPose.Drink:
                    Put(mug, right + facing * new Vector3(-0.052f, 0.004f, 0.012f), facing * Quaternion.Euler(body.Sip * -38f, 65f, 0f));
                    break;
                case BodyPose.Water:
                    Put(can, right + Vector3.down * 0.012f, facing * Quaternion.Euler(24f + Mathf.Sin(t * 1.7f) * 4f, 0f, 0f));
                    break;
                case BodyPose.Wash:
                    Put(plate, left + facing * new Vector3(0.050f, 0.026f, 0.022f), facing * Quaternion.Euler(-14f, 0f, -8f));
                    Put(sponge, right + facing * new Vector3(-0.012f, -0.028f, 0.012f), facing * Quaternion.Euler(-10f, 20f, 0f));
                    break;
                case BodyPose.Wipe:
                    Put(eraser, right + facing * new Vector3(0f, 0.012f, 0.040f), Quaternion.LookRotation(Vector3.up, facing * Vector3.back));
                    break;
                case BodyPose.Sweep:
                    // Batang melalui kedua-dua tangan, dan bulunya sentiasa menyentuh lantai.
                    Vector3 axis = (right - left).normalized;
                    if (axis.y < 0.35f) axis = Vector3.up;
                    float floor = root.position.y + 0.012f;
                    Vector3 grip = right - axis * ((right.y - (floor + 0.935f * axis.y)) / axis.y);
                    Put(broom, grip, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing * Vector3.forward, axis), axis));
                    break;
            }
        }

        // Muka barang ialah paksi +y dan bahagian atas tulisannya ialah paksi +z.
        private void Present(BodyRig body, Transform root, float dt)
        {
            if (!_lifted)
            {
                if (body.Pose != BodyPose.Letter || body.Settled < 0.3f) return;
                _lifted = true;
                _half = HalfLength(gift);
                _giftAt = gift.position;
                _giftTurn = gift.rotation;
                gift.gameObject.SetActive(true);
                OneShot("page_turn", 0.5f);
            }
            Quaternion facing = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
            Vector3 left = body.LeftPalm, right = body.RightPalm, at;
            Quaternion turn;
            float t = Time.time;
            if (body.Pose == BodyPose.Clasp)
            {
                // Didakap ke dada, tulisannya menghadap ke luar.
                at = (left + right) * 0.5f + facing * new Vector3(0f, 0.020f, -0.030f);
                turn = Quaternion.LookRotation(facing * new Vector3(-0.10f, 1f, 0f), facing * new Vector3(0f, 0.12f, 1f));
            }
            else if (body.Pose == BodyPose.Cheer)
            {
                // Diangkat tinggi dengan tangan kanan dan dilambai sedikit.
                turn = Quaternion.LookRotation(facing * new Vector3(0.22f + 0.13f * Mathf.Sin(t * 8f), 1f, 0f), facing * Vector3.forward);
                at = right + turn * new Vector3(0f, 0.004f, _half * 0.82f);
            }
            else
            {
                at = (left + right) * 0.5f + facing * new Vector3(0f, 0.034f, 0.026f);
                Vector3 normal = (body.Head.position + Vector3.up * 0.10f - at).normalized;
                turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(facing * Vector3.forward + Vector3.up * 0.2f, normal), normal);
            }
            float k = 1f - Mathf.Exp(-13f * dt);
            _giftAt = Vector3.Lerp(_giftAt, at, k);
            _giftTurn = Quaternion.Slerp(_giftTurn, turn, k);
            gift.SetPositionAndRotation(_giftAt, _giftTurn);
        }

        private static float HalfLength(Transform item)
        {
            float low = 0f, high = 0f;
            foreach (MeshFilter m in item.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds b = m.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    float z = item.InverseTransformPoint(m.transform.TransformPoint(corner)).z;
                    low = Mathf.Min(low, z);
                    high = Mathf.Max(high, z);
                }
            }
            return (high - low) * 0.5f;
        }

        private void Put(Transform prop, Vector3 position, Quaternion rotation)
        {
            if (prop == null) return;
            prop.SetPositionAndRotation(position, rotation);
            prop.localScale = Vector3.one * Mathf.Max(0.001f, _size);
        }

        private void Toggle()
        {
            Show(book, _shown == BodyPose.Read);
            Show(mug, _shown == BodyPose.Drink);
            Show(can, _shown == BodyPose.Water);
            Show(plate, _shown == BodyPose.Wash);
            Show(sponge, _shown == BodyPose.Wash);
            Show(eraser, _shown == BodyPose.Wipe);
            Show(broom, _shown == BodyPose.Sweep);
            _nextPage = Time.time + 2.5f;
            if (pour != null) { if (_shown == BodyPose.Water) pour.Play(); else pour.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            string loop = LoopOf(_shown);
            _sound.clip = loop != "" ? GameAudio.Clip(loop) : null;
            if (_sound.clip != null) _sound.Play();
            if (_shown == BodyPose.Read) OneShot("page_turn", 0.4f);
            Faucet.Run(_shown == BodyPose.Wash, transform.position);
        }

        private static void Show(Transform t, bool on) { if (t != null) t.gameObject.SetActive(on); }

        private void OneShot(string sound, float volume)
        {
            AudioClip c = GameAudio.Clip(sound);
            if (c != null) AudioSource.PlayClipAtPoint(c, transform.position + Vector3.up, volume * _wall * GameSettings.Sfx);
        }

        // Bunyi kerja membantu pemain mengagak di mana dia berada, walaupun di bilik lain.
        private void Sound(float dt)
        {
            _check -= dt;
            Camera ears = Camera.main;
            if (_check <= 0f && ears != null)
            {
                _check = 0.3f;
                _wall = Physics.Linecast(transform.position + Vector3.up * 1.2f, ears.transform.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? 0.4f : 1f;
            }
            float goal = _sound.clip != null && _size > 0.5f ? 0.75f * _wall * GameSettings.Sfx : 0f;
            _sound.volume = Mathf.MoveTowards(_sound.volume, goal, dt * 2f);
        }
    }
}
