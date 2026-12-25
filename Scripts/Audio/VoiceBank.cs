using System;
using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    // Semua rakaman suara. Dijana oleh menu Two Hearts > Rakam Suara (VOICEVOX).
    public class VoiceBank : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public string file;
            public CharacterId id;
            [Tooltip("Teks Inggeris dalam permainan. Mesti sama tepat dengan dialog.")]
            public string text;
            public string hash;
            public AudioClip clip;
            // Bentuk mulut mengikut masa (saat): 0 tutup, 1 a, 2 i, 3 u, 4 e, 5 o.
            public float[] mouthTimes = new float[0];
            public byte[] mouthShapes = new byte[0];

            public int MouthAt(float time)
            {
                int shape = 0;
                for (int i = 0; i < mouthTimes.Length && mouthTimes[i] <= time; i++) shape = mouthShapes[i];
                return shape;
            }
        }

        [Tooltip("Kredit wajib. Mesti dipaparkan dalam permainan dan di halaman muat turun.")]
        public string credit = "";
        public Line[] lines = new Line[0];

        private Dictionary<string, Line> _byText;

        public Line Find(CharacterId id, string text)
        {
            if (_byText == null)
            {
                _byText = new Dictionary<string, Line>();
                foreach (Line l in lines) if (l.clip != null) _byText[(int)l.id + l.text] = l;
            }
            Line found;
            return _byText.TryGetValue((int)id + text, out found) ? found : null;
        }

        private void OnEnable() { _byText = null; }
    }
}
