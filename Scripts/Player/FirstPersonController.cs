using System;
using UnityEngine;

namespace TwoHearts
{
    // Pergerakan, pandangan tetikus, mencangkung dan ayunan kepala semasa berjalan.
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public GameManager gameManager;
        public Transform playerCamera;

        [Header("Pergerakan")]
        public float walkSpeed = 3.6f;
        public float crouchSpeed = 1.7f;
        public float gravity = -15f;
        [Tooltip("Meter sesaat, setiap saat. Lebih rendah bermakna lebih lambat mencapai kelajuan penuh.")]
        public float acceleration = 24f;
        public float braking = 30f;

        [Header("Ketinggian")]
        public float standHeight = 1.75f;
        public float crouchHeight = 1.0f;
        public float standEye = 1.55f;
        public float crouchEye = 0.75f;

        [Header("Langkah")]
        public float walkStep = 1.35f;
        public float crouchStep = 1.0f;
        public float bobHeight = 0.016f;
        public float bobSide = 0.010f;

        [Header("Tetikus")]
        public float mouseSensitivity = 2f;

        [HideInInspector] public float speedScale = 1f;

        public bool IsCrouching { get; private set; }
        public bool IsHidden { get; private set; }
        // Kelajuan sebenar selepas berlanggar dengan perabot, bukan kelajuan yang diminta.
        public float CurrentSpeed { get; private set; }
        public event Action OnStep;

        private CharacterController _controller;
        private Vector3 _velocity;
        private float _verticalVelocity;
        private float _pitch;
        private float _eye, _eyeSpeed;
        private float _stride, _bob;

        // Peralihan lancar semasa masuk dan keluar dari tempat sembunyi.
        private float _glide = 1f;
        private Vector3 _glideFrom;
        private Quaternion _glideTurn;
        private const float HideGlide = 0.32f;
        private float _glideSeconds = HideGlide;

        // Kepala mendekat sedikit kepada apa yang sedang dikerjakan oleh tangan.
        private Vector3 _lean;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _eye = standEye;
        }

        private void Update()
        {
            CurrentSpeed = 0f;
            bool canMove = gameManager.State == GameState.Playing || gameManager.State == GameState.Discovery;
            if (!canMove || gameManager.Cinema) { _velocity = Vector3.zero; return; }

            Look();
            if (IsHidden) { _bob = Mathf.MoveTowards(_bob, 0f, Time.deltaTime * 6f); PlaceCamera(); return; }
            UpdateCrouch();
            Move();
            PlaceCamera();
        }

        private void Look()
        {
            Vector2 look = Keys.Look * (mouseSensitivity * GameSettings.SensitivityScale);
            _pitch = Mathf.Clamp(_pitch - look.y, -80f, 80f);
            transform.Rotate(Vector3.up * look.x);
        }

        private void UpdateCrouch()
        {
            bool wants = Keys.Held(KeyCode.LeftControl) || Keys.Held(KeyCode.RightControl) || Keys.Held(KeyCode.C);
            // Jangan berdiri jika ada sesuatu di atas kepala, contohnya meja.
            IsCrouching = wants || (IsCrouching && Blocked());

            // Pusat collider mesti ikut ketinggian, kalau tidak pemain akan terapung.
            float height = Mathf.MoveTowards(_controller.height, IsCrouching ? crouchHeight : standHeight, Time.deltaTime * 5f);
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);
            _eye = Mathf.SmoothDamp(_eye, IsCrouching ? crouchEye : standEye, ref _eyeSpeed, 0.09f);
        }

        private bool Blocked()
        {
            float r = _controller.radius * 0.9f;
            return Physics.SphereCast(transform.position + Vector3.up * (r + 0.1f), r, Vector3.up, out _, standHeight - r * 2f - 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void Move()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector2 keys = Keys.Move;
            Vector3 wanted = (transform.right * keys.x + transform.forward * keys.y) * ((IsCrouching ? crouchSpeed : walkSpeed) * speedScale);
            _velocity = Vector3.MoveTowards(_velocity, wanted, (wanted.sqrMagnitude > 0.01f ? acceleration : braking) * dt);

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * dt;
            _controller.Move((_velocity + Vector3.up * _verticalVelocity) * dt);

            Vector3 real = _controller.velocity;
            real.y = 0f;
            CurrentSpeed = Mathf.Min(real.magnitude, _velocity.magnitude);

            // Kepala paling rendah tepat semasa kaki mencecah lantai, dan bunyi langkah keluar pada saat yang sama.
            float before = _stride;
            if (CurrentSpeed > 0.1f) _stride += CurrentSpeed * dt / (IsCrouching ? crouchStep : walkStep);
            // Selepas benar-benar berhenti, langkah pertama seterusnya mencecah lantai lebih awal.
            else if (_bob <= 0.01f) _stride = Mathf.Floor(_stride) + 0.65f;
            _bob = Mathf.MoveTowards(_bob, Mathf.Clamp01(CurrentSpeed / walkSpeed) * (GameSettings.Sway ? 1f : 0f), dt * 5f);
            if (Mathf.Floor(_stride) > Mathf.Floor(before) && CurrentSpeed > 0.1f && OnStep != null) OnStep();
        }

        private void PlaceCamera()
        {
            float up = -Mathf.Cos(_stride * Mathf.PI * 2f) * bobHeight * _bob, side = Mathf.Sin(_stride * Mathf.PI) * bobSide * _bob;
            playerCamera.localPosition = new Vector3(side, _eye + up, 0f);
            playerCamera.localRotation = Quaternion.Euler(_pitch, 0f, -side * 22f);
            playerCamera.position += _lean;
            if (_glide >= 1f) return;
            _glide = Mathf.Min(1f, _glide + Time.deltaTime / _glideSeconds);
            float t = 1f - _glide * _glide * (3f - 2f * _glide);
            playerCamera.position = Vector3.Lerp(playerCamera.position, _glideFrom, t);
            playerCamera.rotation = Quaternion.Slerp(playerCamera.rotation, _glideTurn, t);
        }

        // target: titik kerja tangan dalam dunia, atau sifar untuk berdiri biasa.
        public void Lean(Vector3 target, float dt)
        {
            Vector3 wanted = Vector3.zero;
            if (target != Vector3.zero)
            {
                Vector3 to = target - (transform.position + Vector3.up * _eye);
                float excess = Mathf.Clamp(to.magnitude - 0.62f, 0f, 0.5f);
                wanted = to.normalized * excess;
                // Jangan biarkan kepala menembusi dinding atau perabot.
                RaycastHit hit;
                if (excess > 0f && Physics.SphereCast(transform.position + Vector3.up * _eye, 0.12f, to.normalized, out hit, excess, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) wanted = to.normalized * Mathf.Max(0f, hit.distance - 0.03f);
            }
            _lean = Vector3.Lerp(_lean, wanted, 1f - Mathf.Exp(-7f * dt));
        }

        public void EnterHide(Transform anchor)
        {
            IsHidden = true;
            _controller.enabled = false;
            Teleport(anchor);
            _eye = standEye;
        }

        public void ExitHide(Transform anchor)
        {
            Teleport(anchor);
            _controller.enabled = true;
            IsHidden = false;
        }

        private void Teleport(Transform anchor) { Glide(anchor.position, anchor.eulerAngles.y, 0f, HideGlide); }

        // Bawa pemain ke tempat baharu dengan lancar, contohnya ke hadapan meja semasa kejutan di kafe.
        public void GlideTo(Vector3 feet, float yaw, float pitch, float seconds)
        {
            _controller.enabled = false;
            Glide(feet, yaw, pitch, seconds);
            _controller.enabled = true;
        }

        private void Glide(Vector3 feet, float yaw, float pitch, float seconds)
        {
            _glide = 0f;
            _glideSeconds = seconds;
            _glideFrom = playerCamera.position;
            _glideTurn = playerCamera.rotation;
            _velocity = Vector3.zero;
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            _pitch = pitch;
            PlaceCamera();
        }
    }
}
