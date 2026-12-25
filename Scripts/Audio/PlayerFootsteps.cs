using UnityEngine;

namespace TwoHearts
{
    // Tapak kaki pemain. Mencangkung hampir tidak berbunyi, sama seperti pendengaran watak.
    public class PlayerFootsteps : MonoBehaviour
    {
        public FirstPersonController controller;

        private AudioSource _source;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        private void OnEnable() { controller.OnStep += Step; }
        private void OnDisable() { controller.OnStep -= Step; }

        private void Step()
        {
            AudioClip clip = controller.IsCrouching ? GameAudio.Clip("step_soft") : GameAudio.StepClip(transform.position);
            if (clip == null) return;
            _source.pitch = Random.Range(0.93f, 1.07f);
            _source.PlayOneShot(clip, (controller.IsCrouching ? 0.25f : 0.5f) * GameSettings.Sfx);
        }
    }
}
