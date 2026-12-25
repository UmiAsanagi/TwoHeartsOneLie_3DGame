using UnityEngine;

namespace TwoHearts
{
    // Lagu kotak muzik asli yang dijana melalui kod. Bermain apabila objek diaktifkan.
    [RequireComponent(typeof(AudioSource))]
    public class SongPlayer : MonoBehaviour
    {
        public float beatSeconds = 0.36f;
        [Range(0f, 1f)] public float volume = 0.45f;

        // Nombor nada MIDI, 0 ialah senyap.
        private static readonly int[] Melody =
        {
            72, 0, 76, 79, 77, 76, 72, 0, 69, 0, 72, 76, 74, 0, 0, 0,
            71, 0, 74, 77, 76, 74, 71, 0, 72, 0, 67, 69, 72, 0, 0, 0
        };

        // Muzik latar mengalah apabila lagu ini dimainkan.
        public static int PlayingCount { get; private set; }

        private void OnDisable() { PlayingCount = Mathf.Max(0, PlayingCount - 1); }

        private void OnEnable()
        {
            PlayingCount++;
            AudioSource source = GetComponent<AudioSource>();
            if (source.clip == null) source.clip = Build();
            source.loop = true;
            source.volume = volume * GameSettings.Sfx;
            source.Play();
        }

        private AudioClip Build()
        {
            const int rate = 22050;
            int beat = (int)(beatSeconds * rate);
            float[] data = new float[beat * Melody.Length];
            for (int n = 0; n < Melody.Length; n++)
            {
                if (Melody[n] == 0) continue;
                AddNote(data, rate, n * beat, Melody[n], 0.35f);
                if (n % 8 == 0) AddNote(data, rate, n * beat, Melody[n] - 24, 0.25f);
            }
            AudioClip clip = AudioClip.Create("Song", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void AddNote(float[] data, int rate, int start, int midi, float gain)
        {
            float freq = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            for (int i = 0; i < rate * 3 / 2; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t * 150f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t);
                // Ekor nada disambung ke awal klip supaya gelung kedengaran lancar.
                data[(start + i) % data.Length] += wave * env * gain * 0.6f;
            }
        }
    }
}
