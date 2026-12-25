using UnityEngine;

namespace TwoHearts
{
    // Raycast dari kamera untuk mengambil, meletak dan bersembunyi.
    public class PlayerInteraction : MonoBehaviour
    {
        public GameManager gameManager;
        public FirstPersonController controller;
        public Camera playerCamera;
        public DayCycleManager dayCycle;
        public Transform holdPoint;
        public PlayerHand hand;
        public float interactDistance = 2.2f;
        [Tooltip("Kelonggaran sasaran di sekeliling titik tengah (meter).")]
        public float aimRadius = 0.15f;

        [Header("Dilihat Semasa Mula Bersembunyi")]
        public float seenHidingPenalty = 12f;

        public bool HasItem { get; private set; }
        public EvidenceObject HeldItem { get; private set; }
        public int HideOverlay { get { return IsHidden && _currentSpot != null ? _currentSpot.overlay : -1; } }
        public bool IsPlacing { get; private set; }
        public bool IsHidden { get { return controller.IsHidden; } }
        public string Prompt { get; private set; }
        public float HoldProgress { get; private set; }

        private HidingSpot _currentSpot;
        private GameObject _heldVisual;

        private void Awake()
        {
            Prompt = "";
        }

        private void Update()
        {
            // Semasa alibi, IsPlacing dikekalkan supaya konteks soalan tidak berubah.
            if (gameManager.State == GameState.Alibi) { Prompt = ""; return; }

            IsPlacing = false;
            Prompt = "";
            HoldProgress = 0f;
            if (gameManager.State != GameState.Playing) return;

            if (IsHidden)
            {
                Prompt = "[E] Come out";
                if (Keys.Down(KeyCode.E)) { controller.ExitHide(_currentSpot.exitAnchor); GameAudio.Sfx(_currentSpot.overlay == 0 ? "closet_out" : "rustle"); }
                return;
            }

            Collider target = Aimed();
            if (target == null) return;

            HidingSpot spot = target.GetComponentInParent<HidingSpot>();
            if (spot != null) { HandleHiding(spot); return; }

            CafeSpot cafe = target.GetComponentInParent<CafeSpot>();
            if (cafe != null) { HandleCafe(cafe); return; }

            EvidenceObject evidence = target.GetComponentInParent<EvidenceObject>();
            if (evidence != null && !HasItem) { HandlePickup(evidence); return; }

            SneakyTask task = target.GetComponentInParent<SneakyTask>();
            if (task != null && !task.IsCompleted) HandleTask(task);
        }

        private readonly RaycastHit[] _near = new RaycastHit[16];

        // Apa yang sedang dipandang. Jika tepat di tengah tiada apa-apa, barang kecil berhampiran turut dikira supaya pemain tidak perlu menyasar dengan tepat.
        private Collider Aimed()
        {
            Transform cam = playerCamera.transform;
            RaycastHit hit;
            if (Physics.Raycast(cam.position, cam.forward, out hit, interactDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                && (Small(hit.collider) || hit.collider.GetComponentInParent<HidingSpot>() != null)) return hit.collider;

            Collider best = null;
            float bestAngle = float.MaxValue;
            int n = Physics.SphereCastNonAlloc(cam.position, aimRadius, cam.forward, _near, interactDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                Collider c = _near[i].collider;
                if (!Small(c)) continue;
                Vector3 to = c.bounds.center - cam.position;
                if (_near[i].distance > 0f) to = _near[i].point - cam.position;
                float angle = Vector3.Angle(cam.forward, to);
                if (angle >= bestAngle || angle > 24f) continue;
                // Tiada dinding atau perabot di antara mata dan barang itu.
                RaycastHit wall;
                if (Physics.Raycast(cam.position, to.normalized, out wall, to.magnitude - 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                best = c;
                bestAngle = angle;
            }
            return best;
        }

        // Barang yang boleh diambil, tempat letak, atau tempat di kafe.
        private bool Small(Collider c)
        {
            if (!HasItem && c.GetComponentInParent<EvidenceObject>() != null) return true;
            SneakyTask task = c.GetComponentInParent<SneakyTask>();
            return (task != null && !task.IsCompleted) || c.GetComponentInParent<CafeSpot>() != null;
        }

        private void HandleHiding(HidingSpot spot)
        {
            Prompt = spot.prompt;
            if (!Keys.Down(KeyCode.E)) return;

            _currentSpot = spot;
            controller.EnterHide(spot.hideAnchor);
            GameAudio.Sfx(spot.overlay == 0 ? "closet_in" : "rustle");
            foreach (PartnerStealthAI p in dayCycle.partners)
                if (p.gameObject.activeSelf && p.detector.CanSeePlayer) p.detector.ReportSuspiciousAct(seenHidingPenalty);
        }

        private void HandlePickup(EvidenceObject evidence)
        {
            Prompt = evidence.prompt;
            if (Keys.Down(KeyCode.E)) TakeItem(evidence);
        }

        public void TakeItem(EvidenceObject evidence)
        {
            _heldVisual = evidence.Take(holdPoint);
            if (hand != null) hand.Grab(evidence, _heldVisual.transform);
            HeldItem = evidence;
            HasItem = true;
            GameAudio.Sfx("pickup", 0.8f);
            Debug.Log("[Pemain] Barang diambil: " + evidence.name);
        }

        private void HandleCafe(CafeSpot spot)
        {
            float progress;
            Prompt = spot.director.Interact(spot, out progress);
            HoldProgress = progress;
            // Menutup mata seorang di hadapan yang seorang lagi memang mencurigakan.
            IsPlacing = HasItem && progress > 0f && Keys.Held(KeyCode.E);
        }

        // Barang di tangan sudah diberikan.
        public void UseHeldItem()
        {
            IsPlacing = false;
            HasItem = false;
            HeldItem = null;
            if (_heldVisual != null) _heldVisual.SetActive(false);
            if (hand != null) hand.Drop();
        }

        private void HandleTask(SneakyTask task)
        {
            if (!HasItem) { Prompt = task.missingPrompt; return; }

            Prompt = task.prompt;
            HoldProgress = task.Progress01;
            if (Keys.Down(KeyCode.E)) GameAudio.Sfx("rustle", 0.6f, 0.05f);
            if (!Keys.Held(KeyCode.E)) return;

            IsPlacing = true;
            if (hand != null) hand.WorkOn(task);
            if (task.AddProgress(Time.deltaTime)) FinishPlacing();
        }

        public void FinishPlacing()
        {
            IsPlacing = false;
            UseHeldItem();
            GameAudio.Sfx("place", 0.9f);
            gameManager.CompleteStep();
        }
    }
}
