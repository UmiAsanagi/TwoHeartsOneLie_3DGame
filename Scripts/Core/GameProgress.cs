using UnityEngine;

namespace TwoHearts
{
    // Kemajuan pemain yang disimpan antara scene dan antara sesi.
    public static class GameProgress
    {
        public const int TotalDays = 6;
        private const string DayKey = "THOL_Day";
        private const string UnlockedKey = "THOL_Unlocked";
        private const string CluesKey = "THOL_Clues";
        private const string PartKey = "THOL_Part";

        // Skrin tajuk hanya dipaparkan sekali bagi setiap kali permainan dibuka.
        public static bool TitleSeen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { TitleSeen = false; }

        public static int CurrentDay
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(DayKey, 1), 1, TotalDays); }
            set { PlayerPrefs.SetInt(DayKey, Mathf.Clamp(value, 1, TotalDays)); PlayerPrefs.SetInt(PartKey, 0); PlayerPrefs.Save(); }
        }

        // Hari 5 bermula di sekolah dan disambung di rumah. Menukar hari mengembalikan bahagian kepada 0.
        public static int PartsOf(int day) { return day == 5 ? 2 : 1; }

        public static int Part
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(PartKey, 0), 0, PartsOf(CurrentDay) - 1); }
            set { PlayerPrefs.SetInt(PartKey, value); PlayerPrefs.Save(); }
        }

        public static int UnlockedDay
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, TotalDays); }
        }

        // Pulangkan true jika hari itu masih ada bahagian seterusnya.
        public static bool CompletePart(int day, int part)
        {
            if (part + 1 < PartsOf(day)) { CurrentDay = day; Part = part + 1; return true; }
            CompleteDay(day);
            return false;
        }

        private static void CompleteDay(int day)
        {
            if (day + 1 > UnlockedDay) PlayerPrefs.SetInt(UnlockedKey, Mathf.Min(day + 1, TotalDays));
            CurrentDay = day + 1;
        }

        public static bool Started { get { return UnlockedDay > 1 || CurrentDay > 1; } }

        // Story Mode bermula semula dari Hari 1. Hari yang sudah dibuka tidak hilang.
        public static void StartStory()
        {
            PlayerPrefs.DeleteKey(DayKey);
            PlayerPrefs.DeleteKey(CluesKey);
            PlayerPrefs.DeleteKey(PartKey);
            PlayerPrefs.Save();
        }

        // Petunjuk tertinggal apabila pemain pernah disoal pada hari tersebut. Ia menyukarkan Hari 6.
        public static void SetClue(int day, bool left)
        {
            int mask = PlayerPrefs.GetInt(CluesKey, 0);
            int bit = 1 << day;
            PlayerPrefs.SetInt(CluesKey, left ? mask | bit : mask & ~bit);
            PlayerPrefs.Save();
        }

        public static int CountCluesBefore(int day)
        {
            int mask = PlayerPrefs.GetInt(CluesKey, 0);
            int count = 0;
            for (int d = 1; d < day; d++) if ((mask & (1 << d)) != 0) count++;
            return count;
        }
    }
}
