using UnityEngine;

namespace TwoHearts
{
    // Jam dinding yang benar-benar berjalan. Masa cerita bermula pada waktu tertentu dan bergerak mengikut hari pemain.
    public class WallClock : MonoBehaviour
    {
        public DayCycleManager dayCycle;
        public Transform hourHand, minuteHand, secondHand;
        [Tooltip("Pukul berapa hari bermula, contohnya 16.33 untuk 4:20 petang.")]
        public float startHour = 16f;
        [Tooltip("Berapa minit cerita berlalu apabila masa pemain habis.")]
        public float storyMinutes = 60f;

        private float _second;
        private AudioSource _tick;

        private void Awake()
        {
            _tick = gameObject.AddComponent<AudioSource>();
            _tick.playOnAwake = false;
            _tick.spatialBlend = 1f;
            _tick.minDistance = 0.4f;
            _tick.maxDistance = 4f;
            _tick.rolloffMode = AudioRolloffMode.Linear;
        }

        private void Update()
        {
            float before = _second;
            _second += Time.deltaTime;
            float passed = dayCycle != null && dayCycle.Day != null ? 1f - dayCycle.RemainingTime / Mathf.Max(1f, dayCycle.FullTime) : 0f;
            float hour = startHour + passed * storyMinutes / 60f;
            hourHand.localRotation = Quaternion.Euler(0f, 0f, -30f * (hour % 12f));
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -360f * (hour % 1f));
            // Jarum saat berdetik, bukan meluncur.
            float t = _second % 1f, step = Mathf.Floor(_second) - (1f - Mathf.Clamp01(t * 9f)) + (t < 0.2f ? Mathf.Sin(t * 50f) * 0.12f * (1f - t * 5f) : 0f);
            secondHand.localRotation = Quaternion.Euler(0f, 0f, -6f * step);
            if (Mathf.Floor(_second) <= Mathf.Floor(before)) return;
            AudioClip c = GameAudio.Clip("clock_tick");
            if (c != null) _tick.PlayOneShot(c, 0.5f * GameSettings.Sfx);
        }
    }
}
