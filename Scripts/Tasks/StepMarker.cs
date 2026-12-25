using UnityEngine;

namespace TwoHearts
{
    // Cahaya lembut dan kilauan kecil pada barang atau tempat yang perlu dituju sekarang.
    public class StepMarker : MonoBehaviour
    {
        [Tooltip("Benar untuk tempat letak: hanya bercahaya apabila barang sudah di tangan.")]
        public bool wantsItem;
        public Renderer[] renderers = new Renderer[0];
        public ParticleSystem sparkle;

        private PlayerInteraction _player;
        private Collider _zone;
        private MaterialPropertyBlock _block;
        private float _level;
        private static readonly int Lift = Shader.PropertyToID("_Lift");

        private void Start()
        {
            _player = FindObjectOfType<PlayerInteraction>();
            _zone = GetComponent<Collider>();
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            bool on = _player.gameManager.State == GameState.Playing && _player.HasItem == wantsItem && _zone.enabled && !_player.IsPlacing;
            _level = Mathf.MoveTowards(_level, on ? 1f : 0f, Time.deltaTime * 2.5f);
            if (sparkle != null)
            {
                ParticleSystem.EmissionModule e = sparkle.emission;
                e.enabled = on;
            }
            // Berdenyut perlahan supaya mudah dilihat tanpa mengganggu.
            float pulse = _level * (0.16f + 0.14f * Mathf.Sin(Time.time * 3.4f));
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(Lift, pulse);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
