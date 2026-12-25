using UnityEngine;

namespace TwoHearts
{
    // Rancangan kartun di TV: lapan bingkai dalam satu tekstur, dengan cahaya yang berkelip lembut ke dalam bilik.
    public class TvScreen : MonoBehaviour
    {
        public Renderer screen;
        public Light glow;
        public Vector2Int grid = new Vector2Int(4, 2);
        public float framesPerSecond = 7f;

        private MaterialPropertyBlock _block;
        private float _base;
        private static readonly int MainTexST = Shader.PropertyToID("_MainTex_ST");

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (glow != null) _base = glow.intensity;
        }

        private void Update()
        {
            int frame = Mathf.FloorToInt(Time.time * framesPerSecond) % (grid.x * grid.y);
            _block.SetVector(MainTexST, new Vector4(1f / grid.x, 1f / grid.y, frame % grid.x / (float)grid.x, 1f - (frame / grid.x + 1f) / grid.y));
            screen.SetPropertyBlock(_block);
            if (glow != null) glow.intensity = _base * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 2.3f, 0.4f));
        }
    }
}
