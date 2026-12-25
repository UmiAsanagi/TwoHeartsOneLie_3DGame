using UnityEngine;

namespace TwoHearts
{
    public enum Emote { None, Exclaim, Question, Heart, Dots, Vein, Sweat, Gloom, Sparkle, Note }

    // Ikon komik di tepi kepala: muncul dengan lantunan, terapung, kemudian hilang.
    public class EmoteBubble : MonoBehaviour
    {
        [Tooltip("Susunan sama dengan enum Emote, tanpa None.")]
        public Sprite[] sprites;
        public SpriteRenderer icon;
        public float size = 0.17f;

        [System.NonSerialized] public Transform head;
        // Kosong bermakna kamera utama.
        [System.NonSerialized] public Camera viewer;

        private Emote _emote;
        private float _age, _duration;

        private void Awake() { icon.enabled = false; }

        public void Show(Emote emote, float seconds = 1.8f)
        {
            if (emote == Emote.None) { _duration = 0f; return; }
            _emote = emote;
            _duration = seconds;
            _age = 0f;
            icon.sprite = sprites[(int)emote - 1];
        }

        public void Animate(float dt)
        {
            _age += dt;
            Camera cam = viewer != null ? viewer : Camera.main;
            bool on = _age < _duration && cam != null && head != null;
            icon.enabled = on;
            if (!on) return;

            float pop = _age < 0.32f ? 1f - Mathf.Pow(1f - _age / 0.32f, 3f) * Mathf.Cos(_age * 26f) : 1f;
            float fade = Mathf.Clamp01((_duration - _age) / 0.25f);
            float beat = _emote == Emote.Heart ? 1f + 0.10f * Mathf.Abs(Mathf.Sin(_age * 6f)) : _emote == Emote.Vein ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(_age * 11f)) : 1f;
            float drift = _emote == Emote.Heart || _emote == Emote.Note || _emote == Emote.Sparkle ? 0.035f * _age : 0f;

            Transform t = icon.transform;
            Vector3 right = cam.transform.right;
            // Titisan peluh dan urat melekat dekat kepala, ikon lain terapung di atas.
            bool close = _emote == Emote.Sweat || _emote == Emote.Vein;
            // Dalam potret, ikon berada di sisi kepala supaya tidak terpotong oleh bingkai.
            float height = viewer != null ? 0.17f : 0.30f;
            Vector3 offset = close ? right * 0.115f + Vector3.up * 0.20f : right * (viewer != null ? 0.185f : 0.13f) + Vector3.up * (height + 0.006f * Mathf.Sin(_age * 3f) + drift * (viewer != null ? 0.4f : 1f));
            t.position = head.position + offset - cam.transform.forward * 0.10f;
            t.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, _emote == Emote.Exclaim ? 0f : Mathf.Sin(_age * 2.4f) * 6f);
            // Kekal boleh dibaca dari jauh.
            float distance = Vector3.Distance(cam.transform.position, t.position) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float scale = size * pop * beat * Mathf.Clamp(distance * 0.55f, 0.75f, 2.2f) * (close ? 0.7f : 1f);
            t.localScale = Vector3.one * Mathf.Max(0.001f, scale);
            icon.color = new Color(1f, 1f, 1f, fade);
        }
    }
}
