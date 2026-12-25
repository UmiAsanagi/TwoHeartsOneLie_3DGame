using UnityEngine;

namespace TwoHearts
{
    // Penglihatan Karuko. Arah pandangan mengikut kepala, bukan badan.
    public class LineOfSightDetector : MonoBehaviour
    {
        public CharacterId ownerId = CharacterId.Karuko;
        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public PlayerInteraction playerInteraction;
        public Transform playerCamera;
        public Transform head;

        [Header("Penglihatan")]
        public float viewDistance = 9f;
        [Range(10, 140)] public float fieldOfViewAngle = 80f;

        [Header("Kadar Syak Sesaat")]
        public float placingRate = 34f;
        public float carryingRate = 9f;

        [Tooltip("Sejauh mana dia masih nampak dengan jelas pada jarak 8 meter (1 bermakna sama seperti dekat).")]
        [Range(0f, 1f)] public float farClarity = 0.4f;

        [Header("Masa Sebelum Bertindak Balas")]
        public float graceDelay = 0.5f;

        [HideInInspector] public bool blind;
        // 1: penuh perhatian. Lebih rendah: tangannya sedang sibuk, jadi dia lambat perasan.
        [HideInInspector] public float attention = 1f;

        public bool CanSeePlayer { get; private set; }
        public bool IsAlarmed { get; private set; }
        // 0 hingga 1: sejauh mana dia sudah perasan perbuatan pemain.
        public float Awareness { get { return Mathf.Clamp01(_seenTimer / graceDelay); } }

        private float _seenTimer;
        private float _suppressUntil;

        private void Update()
        {
            CanSeePlayer = false;
            IsAlarmed = false;
            if (gameManager.State != GameState.Playing) return;

            CanSeePlayer = !blind && !playerInteraction.IsHidden && CheckSight();

            float rate = 0f;
            EvidenceObject item = playerInteraction.HeldItem;
            if (item != null && item.hasOwner && item.owner == ownerId) rate = 0f;
            else if (playerInteraction.IsPlacing) rate = placingRate;
            else if (playerInteraction.HasItem) rate = carryingRate;

            if (!CanSeePlayer || rate <= 0f || Time.time < _suppressUntil)
            {
                // Turun perlahan, tidak terus sifar, supaya menekan E berulang kali tetap berisiko.
                _seenTimer = Mathf.Max(0f, _seenTimer - Time.deltaTime * 0.5f);
                return;
            }

            // Dari jauh, barang kecil di tangan sukar dilihat. Dari dekat, dia terus perasan.
            float clear = Mathf.Lerp(1f, farClarity, Mathf.InverseLerp(2.5f, 8f, Vector3.Distance(head.position, playerCamera.position)));
            _seenTimer = Mathf.Min(graceDelay, _seenTimer + Time.deltaTime * attention * clear);
            if (_seenTimer < graceDelay) return;

            IsAlarmed = true;
            suspicionSystem.AddSuspicion(ownerId, rate * clear * Time.deltaTime);
        }

        public void Suppress(float seconds)
        {
            _seenTimer = 0f;
            _suppressUntil = Time.time + seconds;
        }

        public void ReportSuspiciousAct(float amount)
        {
            if (Time.time >= _suppressUntil) suspicionSystem.AddSuspicion(ownerId, amount);
        }

        private bool CheckSight()
        {
            // Semak mata dan dada pemain supaya separuh badan terlindung masih boleh dilihat.
            Vector3 eye = playerCamera.position;
            Vector3 feet = playerInteraction.transform.position;
            Vector3 chest = new Vector3(eye.x, Mathf.Lerp(feet.y, eye.y, 0.65f), eye.z);
            return CanSeePoint(eye) || CanSeePoint(chest);
        }

        private bool CanSeePoint(Vector3 point)
        {
            Vector3 toPoint = point - head.position;
            if (toPoint.magnitude > viewDistance) return false;

            // Sudut dikira secara mendatar supaya pemain yang mencangkung dekat tetap dikesan.
            Vector3 flat = new Vector3(toPoint.x, 0f, toPoint.z);
            Vector3 forward = new Vector3(head.forward.x, 0f, head.forward.z);
            if (Vector3.Angle(forward, flat) > fieldOfViewAngle * 0.5f) return false;

            return !Physics.Linecast(head.position, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
