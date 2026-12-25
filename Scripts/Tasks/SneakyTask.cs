using UnityEngine;

namespace TwoHearts
{
    // Tugasan rahsia: tahan E sehingga siap.
    public class SneakyTask : MonoBehaviour
    {
        public string prompt = "[Hold E] Place it";
        public string missingPrompt = "You don't have it yet";
        public float requiredHoldTime = 3f;
        public float progressLossPerSec = 1.5f;
        public GameObject placedVisual;

        public bool IsCompleted { get; private set; }
        public float Progress01 { get { return _progress / requiredHoldTime; } }

        private float _progress;
        private int _lastProgressFrame = -1;

        private void Awake()
        {
            placedVisual.SetActive(false);
        }

        // Pulangkan true pada saat tugasan siap.
        public bool AddProgress(float deltaTime)
        {
            if (IsCompleted) return false;
            _lastProgressFrame = Time.frameCount;
            _progress += deltaTime;
            if (_progress < requiredHoldTime) return false;

            IsCompleted = true;
            placedVisual.SetActive(true);
            return true;
        }

        private void LateUpdate()
        {
            // Kemajuan menurun jika E dilepaskan, supaya menekan berulang kali tidak berkesan.
            if (IsCompleted || _lastProgressFrame == Time.frameCount) return;
            _progress = Mathf.Max(0f, _progress - progressLossPerSec * Time.deltaTime);
        }
    }
}
