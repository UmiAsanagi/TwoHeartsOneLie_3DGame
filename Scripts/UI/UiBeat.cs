using UnityEngine;

namespace TwoHearts
{
    // Berdegup dua kali seperti jantung, kemudian berehat.
    public class UiBeat : MonoBehaviour
    {
        public float period = 1.5f;
        public float amount = 0.14f;

        private void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime, period);
            transform.localScale = Vector3.one * (1f + amount * (Bump(t, 0.10f) + 0.6f * Bump(t, 0.36f)));
        }

        private static float Bump(float t, float at) { float d = (t - at) / 0.08f; return Mathf.Exp(-d * d); }
    }
}
