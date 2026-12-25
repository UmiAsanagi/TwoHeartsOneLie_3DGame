using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Merakam semua dialog dalam voice_script.txt melalui VOICEVOX yang sedang terbuka di komputer ini.
    // VOICEVOX membuka pelayan tempatan pada port 50021. Tiada data dihantar ke internet.
    public static class VoiceRecorder
    {
        public const string Folder = "Assets/_Project/Audio/Voice";
        public const string BankPath = Folder + "/VoiceBank.asset";
        private const string ScriptPath = Folder + "/voice_script.txt";
        private const string Server = "http://127.0.0.1:50021";

        public static bool Busy { get { return _job != null; } }
        public static string LastResult { get; private set; }

        private static IEnumerator _job;

        private class Row
        {
            public CharacterId id;
            public string file, style, text, spoken, hash;
            public float speed, pitch, intonation, pause;
            public int styleId;
            public List<Cut> cuts;
        }

        // Lakonan: satu perasaan dengan gaya, kelajuan dan tekanan sendiri. Ditulis pada baris @lakon dalam skrip.
        private class Mood
        {
            public string name, style;
            public float speed, pitch, intonation, stress, ending, volume, gap;
        }

        // Sepotong dialog dengan satu perasaan. Satu baris boleh bertukar perasaan di tengah jalan.
        private class Cut
        {
            public Mood mood;
            public string spoken;
            public int styleId;
        }

        [MenuItem("Two Hearts/Rakam Suara (VOICEVOX)")]
        private static void RecordFromMenu()
        {
            if (Busy) return;
            if (Application.isPlaying) { EditorUtility.DisplayDialog("Rakam Suara", "Hentikan Play mode dahulu.", "OK"); return; }
            Record(true);
        }

        // Satu baris dirakam setiap kemas kini editor, jadi Unity masih bertindak balas.
        public static void Record(bool showDialog)
        {
            _job = Run(showDialog);
            EditorApplication.update += Step;
        }

        private static void Step()
        {
            bool more = false;
            try { more = _job.MoveNext(); }
            catch (Exception e) { LastResult = "Ralat: " + e.Message; Debug.LogError("[Suara] " + e); }
            if (more) return;
            EditorApplication.update -= Step;
            EditorUtility.ClearProgressBar();
            _job = null;
        }

        private static IEnumerator Run(bool showDialog)
        {
            LastResult = "";
            string version = null;
            try { version = Encoding.UTF8.GetString(Request("GET", "/version", null)); } catch (WebException) { }
            if (version == null)
            {
                Finish(showDialog, "VOICEVOX tidak dijumpai. Buka VOICEVOX, tunggu sehingga ia siap, kemudian cuba lagi.");
                yield break;
            }

            Dictionary<CharacterId, string> speakers = new Dictionary<CharacterId, string>();
            List<Row> rows = ReadScript(speakers);
            FindStyles(rows, speakers);

            VoiceBank bank = AssetDatabase.LoadAssetAtPath<VoiceBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<VoiceBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            Dictionary<string, VoiceBank.Line> old = new Dictionary<string, VoiceBank.Line>();
            foreach (VoiceBank.Line l in bank.lines) old[l.file] = l;

            List<VoiceBank.Line> lines = new List<VoiceBank.Line>();
            int recorded = 0;
            bool cancelled = false;
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                VoiceBank.Line line;
                bool same = old.TryGetValue(row.file, out line) && line.hash == row.hash && File.Exists(WavPath(row.file));
                if (!same && !cancelled)
                {
                    cancelled = EditorUtility.DisplayCancelableProgressBar("Rakam Suara", (i + 1) + " / " + rows.Count + "   " + row.spoken, (float)i / rows.Count);
                    if (!cancelled)
                    {
                        line = RecordLine(row);
                        recorded++;
                        yield return null;
                    }
                }
                if (line == null) continue;
                line.id = row.id;
                line.text = row.text;
                lines.Add(line);
            }

            AssetDatabase.Refresh();
            foreach (VoiceBank.Line l in lines) l.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(WavPath(l.file));
            bank.lines = lines.ToArray();
            bank.credit = "Voices: VOICEVOX:" + speakers[CharacterId.Karuko] + ", VOICEVOX:" + speakers[CharacterId.Ruka];
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Finish(showDialog, (cancelled ? "Dibatalkan. " : "") + recorded + " baris dirakam, " + lines.Count + " daripada " + rows.Count + " baris mempunyai suara. VOICEVOX " + version.Trim('"', '\n') + ".");
        }

        private static void Finish(bool showDialog, string message)
        {
            LastResult = message;
            Debug.Log("[Suara] " + message);
            EditorUtility.ClearProgressBar();
            if (showDialog) EditorUtility.DisplayDialog("Rakam Suara", message, "OK");
        }

        private static string WavPath(string file) { return Folder + "/" + file + ".wav"; }

        // ---------- Skrip ----------

        private static List<Row> ReadScript(Dictionary<CharacterId, string> speakers)
        {
            List<Row> rows = new List<Row>();
            Dictionary<string, Mood> moods = new Dictionary<string, Mood>();
            Dictionary<CharacterId, float> pauses = new Dictionary<CharacterId, float>();
            foreach (string raw in File.ReadAllLines(ScriptPath, Encoding.UTF8))
            {
                string line = raw.TrimEnd('\r');
                if (line == "" || line.StartsWith("#")) continue;
                string[] c = line.Split('\t');
                if (c[0] == "@lakon")
                {
                    moods[c[1]] = new Mood
                    {
                        name = c[1], style = c[2], speed = Number(c[3]), pitch = Number(c[4]), intonation = Number(c[5]),
                        stress = Number(c[6]), ending = Number(c[7]), volume = Number(c[8]), gap = Number(c[9])
                    };
                    continue;
                }
                CharacterId id = c[0].TrimStart('@').StartsWith("karuko") ? CharacterId.Karuko : CharacterId.Ruka;
                if (c[0].StartsWith("@")) { speakers[id] = c[1].Trim(); pauses[id] = Number(c[2]); continue; }
                if (c.Length != 7) throw new Exception("Baris skrip tidak lengkap: " + line);
                Row r = new Row { id = id, file = c[0], style = c[1], text = c[5], spoken = c[6], pause = pauses[id] };
                r.speed = Number(c[2]);
                r.pitch = Number(c[3]);
                r.intonation = Number(c[4]);
                if (moods.ContainsKey(r.style)) r.cuts = Split(r, moods);
                rows.Add(r);
            }
            return rows;
        }

        private static float Number(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        // "もう！<lembut>わかった" menjadi dua potong: perasaan asal baris itu, kemudian lembut.
        private static List<Cut> Split(Row row, Dictionary<string, Mood> moods)
        {
            List<Cut> cuts = new List<Cut>();
            string[] parts = Regex.Split(row.spoken, "<([^>]+)>");
            string name = row.style;
            for (int i = 0; i < parts.Length; i++)
            {
                if (i % 2 == 1) { name = parts[i]; continue; }
                if (parts[i] == "") continue;
                Mood mood;
                if (!moods.TryGetValue(name, out mood)) throw new Exception("Lakonan tidak dikenali dalam " + row.file + ": " + name);
                cuts.Add(new Cut { mood = mood, spoken = parts[i] });
            }
            return cuts;
        }

        [Serializable] private class SpeakerList { public Speaker[] items; }
        [Serializable] private class Speaker { public string name; public Style[] styles; }
        [Serializable] private class Style { public string name; public int id; }

        private static void FindStyles(List<Row> rows, Dictionary<CharacterId, string> speakers)
        {
            string json = Encoding.UTF8.GetString(Request("GET", "/speakers", null));
            Speaker[] all = JsonUtility.FromJson<SpeakerList>("{\"items\":" + json + "}").items;
            foreach (Row r in rows)
            {
                Speaker s = Array.Find(all, x => x.name == speakers[r.id]);
                if (s == null) throw new Exception("Suara tidak dijumpai dalam VOICEVOX: " + speakers[r.id]);
                if (r.cuts != null)
                {
                    r.hash = ActingVersion;
                    foreach (Cut cut in r.cuts)
                    {
                        Mood m = cut.mood;
                        cut.styleId = StyleOf(s, m.style);
                        r.hash += cut.styleId + "|" + m.speed * r.speed + "|" + (m.pitch + r.pitch) + "|" + m.intonation * r.intonation + "|" + m.stress + "|" + m.ending + "|" + m.volume + "|" + m.gap + "|" + cut.spoken + "|";
                    }
                    continue;
                }
                r.styleId = StyleOf(s, r.style);
                r.hash = r.styleId + "|" + r.speed + "|" + r.pitch + "|" + r.intonation + "|" + r.pause + "|" + r.spoken;
            }
        }

        private static int StyleOf(Speaker s, string name)
        {
            Style style = Array.Find(s.styles, x => x.name == name);
            if (style == null) { style = s.styles[0]; Debug.LogWarning("[Suara] " + s.name + " tiada gaya " + name + ", guna " + style.name); }
            return style.id;
        }

        // ---------- VOICEVOX ----------

        private static VoiceBank.Line RecordLine(Row row)
        {
            if (row.cuts != null) return RecordActed(row);
            string query = Encoding.UTF8.GetString(Request("POST", "/audio_query?speaker=" + row.styleId + "&text=" + Uri.EscapeDataString(row.spoken), ""));
            query = Set(query, "speedScale", row.speed);
            query = Set(query, "pitchScale", row.pitch);
            query = Set(query, "intonationScale", row.intonation);
            query = Set(query, "pauseLengthScale", row.pause);
            query = Set(query, "prePhonemeLength", 0.05f);
            query = Set(query, "postPhonemeLength", 0.12f);
            byte[] wav = Request("POST", "/synthesis?speaker=" + row.styleId, query);
            Level(wav);
            File.WriteAllBytes(WavPath(row.file), wav);

            VoiceBank.Line line = new VoiceBank.Line { file = row.file, hash = row.hash };
            List<float> times = new List<float>();
            List<byte> shapes = new List<byte>();
            ReadMouth(JsonUtility.FromJson<Query>(query).accent_phrases, row.speed, row.pause, 0f, times, shapes);
            line.mouthTimes = times.ToArray();
            line.mouthShapes = shapes.ToArray();
            return line;
        }

        // ---------- Lakonan ----------

        private const float PreLength = 0.04f, PostLength = 0.08f;

        // Ubah nombor ini jika cara lakonan di bawah berubah, supaya semua baris berlakon dirakam semula.
        private const string ActingVersion = "L4|";

        // Setiap potong dirakam dengan gayanya sendiri, kemudian dicantum menjadi satu fail.
        private static VoiceBank.Line RecordActed(Row row)
        {
            List<float> times = new List<float>();
            List<byte> shapes = new List<byte>();
            MemoryStream sound = new MemoryStream();
            int rate = 24000;
            string reading = "";
            foreach (Cut cut in row.cuts)
            {
                Mood m = cut.mood;
                float speed = m.speed * row.speed;
                // "っ" di hujung ayat mengelirukan VOICEVOX, jadi ia dibuang dahulu dan bunyinya ditambah semula dalam Act.
                string text = Regex.Replace(cut.spoken, "っ(?=[！？。]*$)", "");
                string json = Encoding.UTF8.GetString(Request("POST", "/audio_query?speaker=" + cut.styleId + "&text=" + Uri.EscapeDataString(text), ""));
                Phrase[] phrases = Join(JsonUtility.FromJson<Query>(json).accent_phrases, cut.styleId);
                Act(phrases, cut, speed);
                byte[] wav = Request("POST", "/synthesis?speaker=" + cut.styleId, Write(phrases, speed, m.pitch + row.pitch, m.intonation * row.intonation));
                Level(wav);

                int start = DataStart(wav);
                rate = BitConverter.ToInt32(wav, 24);
                if (sound.Length > 0) { byte[] silence = new byte[(int)(m.gap * rate) * 2]; sound.Write(silence, 0, silence.Length); }
                ReadMouth(phrases, speed, 1f, sound.Length / 2f / rate, times, shapes);
                for (int i = start; i + 1 < wav.Length; i += 2)
                {
                    short v = (short)(BitConverter.ToInt16(wav, i) * m.volume);
                    sound.WriteByte((byte)v);
                    sound.WriteByte((byte)(v >> 8));
                }
                reading += " <" + m.name + "> ";
                foreach (Phrase p in phrases)
                {
                    foreach (Mora mora in p.moras) reading += mora.text;
                    reading += HasPause(p) ? (p.pause_mora.vowel_length / speed).ToString(" (0.00) ", CultureInfo.InvariantCulture) : "/";
                }
            }

            using (BinaryWriter w = new BinaryWriter(File.Create(WavPath(row.file))))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + (int)sound.Length);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write((int)sound.Length);
                w.Write(sound.ToArray());
            }
            // Bacaan sebenar VOICEVOX, untuk mencari perkataan yang salah disebut.
            File.AppendAllText("Temp/bacaan_suara.txt", row.file + reading + "\n");
            return new VoiceBank.Line { file = row.file, hash = row.hash, mouthTimes = times.ToArray(), mouthShapes = shapes.ToArray() };
        }

        // VOICEVOX kerap memotong perkataan di tempat yang salah, contohnya "ユルサナイ/ンダカラネ". Potongan itu dicantum, kemudian nadanya dikira semula.
        private static Phrase[] Join(Phrase[] phrases, int styleId)
        {
            List<Phrase> joined = new List<Phrase>();
            foreach (Phrase p in phrases)
            {
                Phrase before = joined.Count > 0 ? joined[joined.Count - 1] : null;
                string word = "";
                foreach (Mora m in p.moras) word += m.text;
                bool tail = p.moras.Length == 1 || word[0] == 'ン' || word[0] == 'ッ' || word == "ノオ" || word.StartsWith("ノワ") || word.StartsWith("ノヨ") || word.StartsWith("スッテ");
                if (before == null || HasPause(before) || !tail) { joined.Add(p); continue; }
                Mora[] all = new Mora[before.moras.Length + p.moras.Length];
                before.moras.CopyTo(all, 0);
                p.moras.CopyTo(all, before.moras.Length);
                before.moras = all;
                before.pause_mora = p.pause_mora;
                before.is_interrogative = p.is_interrogative;
            }
            if (joined.Count == phrases.Length) return phrases;
            StringBuilder b = new StringBuilder();
            Write(b, joined.ToArray());
            string json = Encoding.UTF8.GetString(Request("POST", "/mora_data?speaker=" + styleId, b.ToString()));
            return JsonUtility.FromJson<Query>("{\"accent_phrases\":" + json + "}").accent_phrases;
        }

        // Ini yang membuang bunyi robot: jeda pendek, gagap yang laju, satu perkataan ditekan, hujung ayat ditarik.
        private static void Act(Phrase[] phrases, Cut cut, float speed)
        {
            MatchCollection marks = Regex.Matches(cut.spoken, "([^、。！？…]*)([、。！？…]+)(?=[^、。！？…])");
            int pauses = 0, strongest = 0;
            float top = 0f;
            for (int i = 0; i < phrases.Length; i++)
            {
                if (HasPause(phrases[i])) pauses++;
                foreach (Mora m in phrases[i].moras) if (m.pitch > top) { top = m.pitch; strongest = i; }
            }

            int mark = 0;
            for (int i = 0; i < phrases.Length; i++)
            {
                Phrase p = phrases[i];
                bool sentenceEnd = i == phrases.Length - 1;
                if (HasPause(p))
                {
                    bool known = pauses == marks.Count;
                    bool comma = known && marks[mark].Groups[2].Value == "、";
                    // Gagap ditulis dengan "っ", contohnya "べっ、べつに".
                    string word = comma ? marks[mark].Groups[1].Value : "";
                    bool stutter = word.EndsWith("っ") && word.Length <= 3 && cut.spoken.Substring(marks[mark].Index + marks[mark].Length).StartsWith(word.TrimEnd('っ'));
                    mark++;
                    p.pause_mora.vowel_length = (stutter ? 0.15f : comma ? 0.13f : known ? 0.24f : 0.18f) * speed;
                    sentenceEnd = !comma;
                    if (stutter)
                    {
                        Stutter(p, phrases[i + 1], speed);
                        strongest = i + 1;
                        continue;
                    }
                }

                int peak = -1;
                for (int k = 0; k < p.moras.Length; k++) if (p.moras[k].pitch > 0f && (peak < 0 || p.moras[k].pitch > p.moras[peak].pitch)) peak = k;
                float stress = cut.mood.stress * (i == strongest ? 1f : 0.35f);
                if (peak >= 0)
                {
                    for (int k = Mathf.Max(0, peak - 1); k <= Mathf.Min(p.moras.Length - 1, peak + 1); k++)
                        if (p.moras[k].pitch > 0f) p.moras[k].pitch = Mathf.Min(6.45f, p.moras[k].pitch + stress * (k == peak ? 1f : 0.5f));
                    p.moras[peak].vowel_length *= 1f + 1.5f * stress;
                }
                Mora last = p.moras[p.moras.Length - 1];
                bool clipped = i == phrases.Length - 1 && Regex.IsMatch(cut.spoken, "っ[！？。]*$");
                if (sentenceEnd && last.vowel != "cl") last.vowel_length *= clipped ? 0.85f : cut.mood.ending;
                if (!clipped) continue;
                Array.Resize(ref p.moras, p.moras.Length + 1);
                p.moras[p.moras.Length - 1] = new Mora { text = "ッ", vowel = "cl", vowel_length = 0.07f };
            }
        }

        // Orang yang gugup menahan bunyi pertama, nadanya naik, tersekat, kemudian mengulang perkataan itu dengan lebih kuat.
        private static void Stutter(Phrase p, Phrase next, float speed)
        {
            float onset = 5.8f;
            foreach (Mora m in next.moras) if (m.pitch > 0f) { onset = m.pitch; break; }
            Mora first = p.moras[0];
            first.vowel = first.vowel.ToLowerInvariant();
            first.vowel_length = 0.09f * speed;
            first.pitch = onset - 0.12f;
            Mora rise = new Mora { text = "アイウエオ".Substring("aiueo".IndexOf(first.vowel), 1), vowel = first.vowel, vowel_length = 0.06f * speed, pitch = onset + 0.03f };
            Mora stop = new Mora { text = "ッ", vowel = "cl", vowel_length = 0.05f * speed };
            p.moras = new[] { first, rise, stop };
            p.accent = 1;
        }

        private static bool HasPause(Phrase p) { return p.pause_mora != null && p.pause_mora.vowel_length > 0f; }

        private static string Write(Phrase[] phrases, float speed, float pitch, float intonation)
        {
            StringBuilder b = new StringBuilder("{\"accent_phrases\":");
            Write(b, phrases);
            b.Append(",\"speedScale\":").Append(Text(speed)).Append(",\"pitchScale\":").Append(Text(pitch)).Append(",\"intonationScale\":").Append(Text(intonation));
            b.Append(",\"volumeScale\":1,\"prePhonemeLength\":").Append(Text(PreLength * speed)).Append(",\"postPhonemeLength\":").Append(Text(PostLength * speed));
            b.Append(",\"pauseLength\":null,\"pauseLengthScale\":1,\"outputSamplingRate\":24000,\"outputStereo\":false,\"kana\":\"\"}");
            return b.ToString();
        }

        private static void Write(StringBuilder b, Phrase[] phrases)
        {
            b.Append('[');
            for (int i = 0; i < phrases.Length; i++)
            {
                Phrase p = phrases[i];
                b.Append(i > 0 ? ",{\"moras\":[" : "{\"moras\":[");
                for (int k = 0; k < p.moras.Length; k++) { if (k > 0) b.Append(','); Write(b, p.moras[k]); }
                b.Append("],\"accent\":").Append(p.accent).Append(",\"pause_mora\":");
                if (HasPause(p)) Write(b, p.pause_mora); else b.Append("null");
                b.Append(",\"is_interrogative\":").Append(p.is_interrogative ? "true}" : "false}");
            }
            b.Append(']');
        }

        private static void Write(StringBuilder b, Mora m)
        {
            bool consonant = !string.IsNullOrEmpty(m.consonant);
            b.Append("{\"text\":\"").Append(m.text).Append("\",\"consonant\":").Append(consonant ? "\"" + m.consonant + "\"" : "null");
            b.Append(",\"consonant_length\":").Append(consonant ? Text(m.consonant_length) : "null");
            b.Append(",\"vowel\":\"").Append(m.vowel).Append("\",\"vowel_length\":").Append(Text(m.vowel_length)).Append(",\"pitch\":").Append(Text(m.pitch)).Append('}');
        }

        private static string Text(float v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }

        private static string Set(string json, string key, float value)
        {
            return Regex.Replace(json, "\"" + key + "\"\\s*:\\s*[-+0-9.eE]+", "\"" + key + "\":" + value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private static byte[] Request(string method, string path, string body)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Server + path);
            request.Method = method;
            request.Proxy = null;
            request.Timeout = request.ReadWriteTimeout = method == "GET" ? 5000 : 90000;
            if (body != null)
            {
                byte[] data = Encoding.UTF8.GetBytes(body);
                request.ContentType = "application/json";
                request.ContentLength = data.Length;
                using (Stream s = request.GetRequestStream()) s.Write(data, 0, data.Length);
            }
            using (WebResponse response = request.GetResponse())
            using (Stream s = response.GetResponseStream())
            using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        // ---------- Bentuk mulut ----------

        [Serializable] private class Query { public Phrase[] accent_phrases; }
        [Serializable] private class Phrase { public Mora[] moras; public int accent; public Mora pause_mora; public bool is_interrogative; }
        [Serializable] private class Mora { public string text; public string consonant; public float consonant_length; public string vowel; public float vowel_length; public float pitch; }

        // Masa setiap vokal sudah ada dalam jawapan VOICEVOX, jadi bibir boleh sepadan dengan suara.
        private static void ReadMouth(Phrase[] phrases, float speed, float pause, float offset, List<float> times, List<byte> shapes)
        {
            float t = 0.05f;
            foreach (Phrase p in phrases)
            {
                foreach (Mora m in p.moras)
                {
                    // Bibir bertemu untuk bunyi m, b dan p.
                    bool lips = !string.IsNullOrEmpty(m.consonant) && "mbp".IndexOf(m.consonant[0]) >= 0;
                    if (lips) Add(times, shapes, offset + t / speed, 0);
                    t += m.consonant_length;
                    int vowel = string.IsNullOrEmpty(m.vowel) ? -1 : "aiueo".IndexOf(char.ToLowerInvariant(m.vowel[0]));
                    Add(times, shapes, offset + t / speed, m.vowel == "cl" || m.vowel == "N" ? 0 : vowel + 1);
                    t += m.vowel_length;
                }
                // VOICEVOX menambah satu vokal pendek yang menaik pada hujung soalan.
                if (p.is_interrogative) t += 0.15f;
                if (!HasPause(p)) continue;
                Add(times, shapes, offset + t / speed, 0);
                t += p.pause_mora.vowel_length * pause;
            }
            Add(times, shapes, offset + t / speed, 0);
        }

        private static void Add(List<float> times, List<byte> shapes, float time, int shape)
        {
            if (shapes.Count > 0 && shapes[shapes.Count - 1] == shape) return;
            times.Add(time);
            shapes.Add((byte)shape);
        }

        // ---------- Kelantangan ----------

        private static int DataStart(byte[] wav)
        {
            int start = 12;
            while (Encoding.ASCII.GetString(wav, start, 4) != "data") start += 8 + BitConverter.ToInt32(wav, start + 4);
            return start + 8;
        }

        // Gaya berbisik jauh lebih perlahan, jadi semua baris disamakan kelantangannya.
        private static void Level(byte[] wav)
        {
            int start = DataStart(wav);
            int length = wav.Length - start;
            double sum = 0;
            int loud = 0, peak = 1;
            for (int i = start; i + 1 < start + length; i += 2)
            {
                int v = Math.Abs((int)BitConverter.ToInt16(wav, i));
                peak = Math.Max(peak, v);
                if (v < 500) continue;
                sum += (double)v * v;
                loud++;
            }
            if (loud == 0) return;
            double gain = Math.Min(32768 * 0.16 / Math.Sqrt(sum / loud), 32768 * 0.95 / peak);
            for (int i = start; i + 1 < start + length; i += 2)
            {
                short v = (short)(BitConverter.ToInt16(wav, i) * gain);
                wav[i] = (byte)v;
                wav[i + 1] = (byte)(v >> 8);
            }
        }
    }

    // Tetapan import untuk rakaman: dimampatkan dalam memori.
    public class VoiceImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(VoiceRecorder.Folder)) return;
            AudioImporter importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.75f;
            importer.defaultSampleSettings = s;
        }
    }
}
