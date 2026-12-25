using System.IO;
using UnityEngine;

namespace TwoHearts
{
    // Gambar yang diambil semasa temu janji disimpan pada komputer pemain, dan mesejnya muncul pada skrin tajuk.
    public static class DateMemory
    {
        private const string NameKey = "THOL_YourName", NoteKey = "THOL_Note", NoteFromKey = "THOL_NoteFrom";

        public static string YourName
        {
            get { return PlayerPrefs.GetString(NameKey, ""); }
            set { PlayerPrefs.SetString(NameKey, value); PlayerPrefs.Save(); }
        }

        public static string Note { get { return PlayerPrefs.GetString(NoteKey, ""); } }
        public static CharacterId NoteFrom { get { return (CharacterId)PlayerPrefs.GetInt(NoteFromKey, 0); } }

        public static void LeaveNote(CharacterId from, string text)
        {
            PlayerPrefs.SetInt(NoteFromKey, (int)from);
            PlayerPrefs.SetString(NoteKey, text);
            PlayerPrefs.Save();
        }

        public static void ClearNote() { PlayerPrefs.DeleteKey(NoteKey); PlayerPrefs.Save(); }

        private static string PathOf(CharacterId id) { return Path.Combine(Application.persistentDataPath, "date_" + id.ToString().ToLowerInvariant() + ".png"); }

        public static void SavePhoto(CharacterId id, Texture2D photo)
        {
            try { File.WriteAllBytes(PathOf(id), photo.EncodeToPNG()); }
            catch (IOException e) { Debug.LogWarning("[Kenangan] Gambar tidak dapat disimpan: " + e.Message); }
        }

        public static Texture2D LoadPhoto(CharacterId id)
        {
            string path = PathOf(id);
            if (!File.Exists(path)) return null;
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGB24, true);
            return t.LoadImage(File.ReadAllBytes(path)) ? t : null;
        }
    }
}
