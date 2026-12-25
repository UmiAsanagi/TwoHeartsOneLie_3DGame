using UnityEngine;

namespace TwoHearts
{
    // Bunyi suasana dari satu tempat. Ia mengikut tetapan bunyi, dan redup apabila ada dinding di antara.
    [RequireComponent(typeof(AudioSource))]
    public class PlaceSound : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.4f;

        private AudioSource _source;
        private AudioLowPassFilter _filter;
        private float _level, _check;
        private bool _blocked;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.volume = 0f;
            _filter = gameObject.AddComponent<AudioLowPassFilter>();
            _filter.cutoffFrequency = 22000f;
            if (_source.clip != null) _source.time = Random.value * _source.clip.length * 0.9f;
        }

        private void Update()
        {
            Camera ears = Camera.main;
            if (ears == null) return;
            _check -= Time.unscaledDeltaTime;
            if (_check <= 0f)
            {
                _check = 0.25f;
                _blocked = Physics.Linecast(transform.position, ears.transform.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            float dt = Time.unscaledDeltaTime;
            _filter.cutoffFrequency = Mathf.Lerp(_filter.cutoffFrequency, _blocked ? 1200f : 22000f, 1f - Mathf.Exp(-6f * dt));
            _level = Mathf.MoveTowards(_level, Time.timeScale == 0f ? 0.25f : _blocked ? 0.55f : 1f, dt * 1.6f);
            _source.volume = _level * volume * GameSettings.Sfx;
        }
    }
}
