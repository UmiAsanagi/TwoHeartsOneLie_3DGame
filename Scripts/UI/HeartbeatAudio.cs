using UnityEngine;

namespace TwoHearts
{
    // Degupan jantung yang dijana melalui kod. Semakin tinggi syak, semakin kuat dan laju.
    [RequireComponent(typeof(AudioSource))]
    public class HeartbeatAudio : MonoBehaviour
    {
        public GameManager gameManager;
        public SuspicionSystem suspicionSystem;
        public float startAt = 50f;

        private AudioSource _source;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.clip = BuildClip();
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
            _source.Play();
        }

        private void Update()
        {
            bool active = gameManager.State == GameState.Playing || gameManager.State == GameState.Alibi;
            float t = active ? Mathf.InverseLerp(startAt, 95f, suspicionSystem.Highest) : 0f;
            _source.volume = Mathf.MoveTowards(_source.volume, t * 0.9f * GameSettings.Sfx, Time.unscaledDeltaTime * 1.5f);
            _source.pitch = Mathf.Lerp(1f, 1.6f, t);
        }

        private static AudioClip BuildClip()
        {
            const int rate = 22050;
            float[] data = new float[rate];
            AddThump(data, rate, 0.05f, 1f);
            AddThump(data, rate, 0.30f, 0.7f);
            AudioClip clip = AudioClip.Create("Heartbeat", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void AddThump(float[] data, int rate, float start, float gain)
        {
            int first = (int)(start * rate);
            for (int i = 0; i < rate / 5; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Exp(-t * 22f) * Mathf.Clamp01(t * 200f);
                data[first + i] += Mathf.Sin(2f * Mathf.PI * 62f * t) * envelope * gain * 0.9f;
            }
        }
    }
}
