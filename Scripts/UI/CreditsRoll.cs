using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Kredit yang bergerak ke atas seperti di hujung filem. Kandungannya dibaca daripada UI/credits.txt.
    public class CreditsRoll : MonoBehaviour
    {
        public TextAsset script;
        public RectTransform viewport;
        public RectTransform content;
        public Font display, bold, normal;
        public Color title = new Color(1f, 0.97f, 0.94f);
        public Color heading = new Color(1f, 0.64f, 0.70f);
        public Color note = new Color(1f, 0.90f, 0.88f, 0.75f);
        public float speed = 62f;

        // Benar apabila baris terakhir sudah berada di tengah skrin.
        [NonSerialized] public bool finished;

        private class Row { public Text text; public float y; public Color color; public CharacterId? greet; public bool both, seen; }
        private readonly List<Row> _rows = new List<Row>();
        private float _scroll, _end, _wait;

        private void OnEnable()
        {
            if (_rows.Count == 0) Build();
            _scroll = 0f;
            _wait = 1.6f;
            finished = false;
            foreach (Row r in _rows) r.seen = false;
            Place();
        }

        private void Build()
        {
            float y = 0f;
            foreach (string raw in script.text.Replace("\r", "").Split('\n'))
            {
                string line = Fill(raw.Trim());
                if (line.StartsWith("//")) continue;
                if (line == "") { y += 40f; continue; }
                char mark = line[0];
                string text = mark == '!' || mark == '#' || mark == '-' ? line.Substring(1).Trim() : line;
                if (text == "") continue;
                if (mark == '!') { y += 24f; y = Add(text, display, 66, title, 86f, y); }
                else if (mark == '#') y = Add(text, display, 38, heading, 58f, y);
                else if (mark == '-') y = Add(text, normal, 26, note, 42f, y);
                else y = Add(text, bold, 38, title, 52f, y);
                Row row = _rows[_rows.Count - 1];
                if (text == "Karuko") row.greet = CharacterId.Karuko;
                else if (text == "Ruka") row.greet = CharacterId.Ruka;
                row.both = mark == '!' && _rows.Count > 1;
            }
            _end = _rows.Count > 1 ? _rows[_rows.Count - 2].y : y;
        }

        private float Add(string text, Font font, int size, Color color, float height, float y)
        {
            GameObject go = new GameObject("Line", typeof(RectTransform));
            RectTransform r = (RectTransform)go.transform;
            r.SetParent(content, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            // Teks panjang dibalut kepada lebih daripada satu baris.
            float width = content.rect.width > 1f ? content.rect.width : 800f;
            r.sizeDelta = new Vector2(width, height);
            float real = Mathf.Max(height, t.preferredHeight + 8f);
            r.sizeDelta = new Vector2(width, real);
            r.anchoredPosition = new Vector2(0f, -y);
            _rows.Add(new Row { text = t, y = y + real * 0.5f, color = color });
            return y + real;
        }

        // Nama suara diambil daripada rakaman sebenar, supaya kredit tidak ketinggalan jika suara ditukar.
        private static string Fill(string line)
        {
            return line.Replace("{voice_karuko}", GameAudio.VoiceOf(CharacterId.Karuko)).Replace("{voice_ruka}", GameAudio.VoiceOf(CharacterId.Ruka));
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float push = Input.mouseScrollDelta.y * -90f;
            if (Keys.Held(KeyCode.DownArrow)) push += 700f * dt;
            if (Keys.Held(KeyCode.UpArrow)) push -= 700f * dt;
            if (push != 0f) { _scroll += push; _wait = 1.2f; }
            else if (_wait > 0f) _wait -= dt;
            else _scroll += speed * (Keys.Held(KeyCode.Space) ? 6f : 1f) * dt;
            _scroll = Mathf.Clamp(_scroll, 0f, _end);
            finished = _scroll >= _end - 0.5f;
            Place();
        }

        // Baris pertama bermula di tengah. Teks pudar berhampiran tepi atas dan bawah.
        private void Place()
        {
            float half = viewport.rect.height * 0.5f;
            if (half < 1f) return;
            float first = _rows.Count > 0 ? _rows[0].y : 0f;
            content.anchoredPosition = new Vector2(0f, _scroll - half + first);
            foreach (Row r in _rows)
            {
                float away = r.y - first - _scroll;
                Color c = r.color;
                c.a *= Mathf.Clamp01((half - 30f - Mathf.Abs(away)) / 150f);
                r.text.color = c;
                if (r.seen || away > half * 0.35f) continue;
                r.seen = true;
                if (r.greet != null) Greet(r.greet.Value);
                if (r.both) { Greet(CharacterId.Karuko); Greet(CharacterId.Ruka); }
            }
        }

        // Gadis melambai apabila namanya lalu.
        private static void Greet(CharacterId id)
        {
            PortraitStage stage = PortraitStage.Get(id);
            if (stage == null) return;
            bool karuko = id == CharacterId.Karuko;
            stage.Act(karuko ? BodyPose.Wave : BodyPose.WaveLeft, karuko ? Expression.Happy : Expression.Smile, 2.6f, Emote.Heart);
        }
    }
}
