using UnityEngine;

namespace TwoHearts
{
    // Kesan skrin ringan pada kamera: cahaya lembut, warna lebih hangat dan tepi gelap.
    [RequireComponent(typeof(Camera))]
    public class ScreenGlow : MonoBehaviour
    {
        public Shader shader;
        [Range(0f, 2f)] public float glow = 0.32f;
        [Range(0f, 1f)] public float contrast = 0.10f;
        [Range(0f, 2f)] public float saturation = 1.10f;
        [Range(0f, 1f)] public float edges = 0.26f;
        public Color tint = new Color(1f, 0.97f, 0.945f, 0.6f);
        [Header("Bayang sudut")]
        [Range(0f, 1f)] public float corners = 0.85f;
        public float cornerRadius = 0.45f;
        public Color cornerColor = new Color(0.44f, 0.33f, 0.43f);
        [Tooltip("Diisi hanya semasa bermain, untuk menjadikan warna pudar apabila syak tinggi.")]
        public SuspicionSystem suspicionSystem;

        private Material _material;
        private float _danger;
        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (shader == null || !shader.isSupported) { enabled = false; return; }
            _material = new Material(shader);
        }

        private void OnDestroy() { if (_material != null) Destroy(_material); }

        private void Update()
        {
            float target = suspicionSystem != null ? Mathf.InverseLerp(60f, 100f, suspicionSystem.Highest) : 0f;
            _danger = Mathf.Lerp(_danger, target, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            RenderTextureFormat format = RenderTextureFormat.ARGBHalf;
            RenderTexture shade = Corners(source);
            int w = Mathf.Max(1, source.width / 4), h = Mathf.Max(1, source.height / 4);
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, format), b = RenderTexture.GetTemporary(w, h, 0, format);
            Graphics.Blit(source, a, _material, 0);
            for (int i = 1; i <= 2; i++)
            {
                _material.SetVector("_Step", new Vector4((float)i / w, 0f, 0f, 0f));
                Graphics.Blit(a, b, _material, 1);
                _material.SetVector("_Step", new Vector4(0f, (float)i / h, 0f, 0f));
                Graphics.Blit(b, a, _material, 1);
            }
            _material.SetTexture("_GlowTex", a);
            _material.SetVector("_Grade", new Vector4(glow, contrast, Mathf.Lerp(saturation, 0.55f, _danger), Mathf.Lerp(edges, 0.6f, _danger)));
            _material.SetColor("_Tint", tint);
            Graphics.Blit(source, destination, _material, 2);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
            if (shade != null) RenderTexture.ReleaseTemporary(shade);
        }

        // Bayang lembut di sudut bilik dan di bawah perabot. Dimatikan pada kualiti rendah.
        private RenderTexture Corners(RenderTexture source)
        {
            bool on = corners > 0f && GameSettings.Quality > 0;
            _camera.depthTextureMode = on ? DepthTextureMode.Depth : DepthTextureMode.None;
            float tan = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            _material.SetVector("_AoProj", new Vector4(tan * _camera.aspect, tan, cornerRadius, on ? corners : 0f));
            if (!on) return null;
            int w = Mathf.Max(1, source.width / 2), h = Mathf.Max(1, source.height / 2);
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.R8), b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.R8);
            Graphics.Blit(source, a, _material, 3);
            _material.SetVector("_Step", new Vector4(1.2f / w, 0f, 0f, 0f));
            Graphics.Blit(a, b, _material, 4);
            _material.SetVector("_Step", new Vector4(0f, 1.2f / h, 0f, 0f));
            Graphics.Blit(b, a, _material, 4);
            RenderTexture.ReleaseTemporary(b);
            _material.SetTexture("_AoTex", a);
            _material.SetColor("_AoColor", cornerColor);
            return a;
        }
    }
}
