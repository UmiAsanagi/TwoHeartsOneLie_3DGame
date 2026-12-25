using System;
using UnityEngine;

namespace TwoHearts
{
    // Tetapan pemain yang disimpan antara sesi.
    public static class GameSettings
    {
        public static event Action Changed;

        public static float Music { get { return PlayerPrefs.GetFloat("THOL_Music", 0.7f); } set { Set("THOL_Music", value); } }
        public static float Sfx { get { return PlayerPrefs.GetFloat("THOL_Sfx", 0.85f); } set { Set("THOL_Sfx", value); } }
        public static float Voice { get { return PlayerPrefs.GetFloat("THOL_Voice", 1f); } set { Set("THOL_Voice", value); } }
        // 0 hingga 1, dengan 0.5 bersamaan kelajuan asal.
        public static float Sensitivity { get { return PlayerPrefs.GetFloat("THOL_Sens", 0.5f); } set { Set("THOL_Sens", value); } }
        public static float SensitivityScale { get { return Mathf.Lerp(0.3f, 1.7f, Sensitivity); } }

        // Kepala berayun sedikit semasa berjalan. Boleh dimatikan oleh pemain yang mudah pening.
        public static bool Sway { get { return PlayerPrefs.GetInt("THOL_Sway", 1) == 1; } set { Set("THOL_Sway", value ? 1 : 0); } }

        // Mudah: syak naik lebih perlahan, turun lebih laju, dan masa lebih panjang.
        public static bool Easy { get { return PlayerPrefs.GetInt("THOL_Easy", 0) == 1; } set { Set("THOL_Easy", value ? 1 : 0); } }
        public static float GainScale { get { return Easy ? 0.55f : 1f; } }
        public static float DecayScale { get { return Easy ? 1.6f : 1f; } }
        public static float TimeScale { get { return Easy ? 1.4f : 1f; } }
        public static float AnswerExtra { get { return Easy ? 5f : 0f; } }

        // 0 rendah, 1 sederhana, 2 tinggi.
        public static int Quality { get { return Mathf.Clamp(PlayerPrefs.GetInt("THOL_Quality", 2), 0, 2); } set { Set("THOL_Quality", value); ApplyQuality(); } }

        // Skrin penuh menggunakan resolusi asal monitor. Tetingkap menggunakan 80% daripadanya.
        public static void SetFullScreen(bool full)
        {
            Resolution r = Screen.currentResolution;
            if (full) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.RoundToInt(r.width * 0.8f), Mathf.RoundToInt(r.height * 0.8f), FullScreenMode.Windowed);
        }

        // Bayang dan kelicinan tepi mengikut kualiti pilihan pemain. Dipanggil sekali semasa permainan dibuka.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ApplyQuality()
        {
            int q = Quality;
            QualitySettings.antiAliasing = q == 0 ? 0 : q == 1 ? 2 : 4;
            QualitySettings.shadows = q == 0 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = q == 0 ? ShadowResolution.Low : q == 1 ? ShadowResolution.Medium : ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.realtimeReflectionProbes = q > 0;
            // Rumah besar mempunyai banyak lampu. Nilai asal Unity (4) membuatkan sesetengah bilik gelap.
            QualitySettings.pixelLightCount = 8;
            QualitySettings.vSyncCount = 1;
        }

        private static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            if (Changed != null) Changed();
        }

        private static void Set(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            if (Changed != null) Changed();
        }
    }
}
