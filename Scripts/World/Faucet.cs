using UnityEngine;

namespace TwoHearts
{
    // Air paip di sinki. Ia mengalir selagi seseorang sedang mencuci pinggan berhampiran.
    public class Faucet : MonoBehaviour
    {
        public ParticleSystem stream;
        private static Faucet _one;

        private void Awake() { _one = this; }
        private void OnDestroy() { if (_one == this) _one = null; }

        public static void Run(bool on, Vector3 near)
        {
            if (_one == null) return;
            if (on && Vector3.Distance(near, _one.transform.position) < 2.5f) _one.stream.Play();
            else _one.stream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
