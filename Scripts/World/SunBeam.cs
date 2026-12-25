using UnityEngine;

namespace TwoHearts
{
    // Cahaya matahari yang masuk melalui tingkap: sinar di udara, tompok cahaya di lantai dan habuk yang terapung.
    // Warnanya mengikut hari yang sedang dimainkan.
    public class SunBeam : MonoBehaviour
    {
        public DayCycleManager dayCycle;
        [Tooltip("Kosong jika scene sudah mempunyai matahari sebenar.")]
        public Light spot;
        public Renderer volume;
        public ParticleSystem dust;

        [Header("Kotak sinar dalam dunia")]
        public Vector3 corner;
        public Vector3 across, up, along;
        public Color tint = Color.white;

        private static readonly int ToBeam = Shader.PropertyToID("_ToBeam"), ColorId = Shader.PropertyToID("_Color");
        private Color _color;

        private void Start()
        {
            Matrix4x4 box = Matrix4x4.identity;
            box.SetColumn(0, across);
            box.SetColumn(1, up);
            box.SetColumn(2, along);
            box.SetColumn(3, new Vector4(corner.x, corner.y, corner.z, 1f));
            _color = (dayCycle != null ? dayCycle.Day.lamp : Color.white) * tint;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetMatrix(ToBeam, box.inverse);
            block.SetColor(ColorId, _color);
            volume.SetPropertyBlock(block);
            if (spot != null) spot.color = _color;
            Apply();
        }

        private void OnEnable() { GameSettings.Changed += Apply; }
        private void OnDisable() { GameSettings.Changed -= Apply; }

        // Sinar di udara memerlukan tekstur kedalaman kamera, yang dimatikan pada kualiti rendah.
        private void Apply()
        {
            bool on = GameSettings.Quality > 0;
            volume.enabled = on;
            if (dust != null) dust.gameObject.SetActive(on);
            if (spot != null) spot.shadows = GameSettings.Quality > 1 ? LightShadows.Soft : LightShadows.None;
        }
    }
}
