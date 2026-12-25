using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    // Semua kekunci dan tetikus dibaca di sini sahaja, supaya mudah ditukar dan boleh diuji secara automatik.
    public static class Keys
    {
        // Diisi oleh ujian automatik. Dalam permainan biasa kedua-duanya kosong.
        public static readonly HashSet<KeyCode> TestHeld = new HashSet<KeyCode>();
        public static readonly Dictionary<KeyCode, int> TestDown = new Dictionary<KeyCode, int>();
        public static Vector2 TestMove, TestLook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            TestHeld.Clear();
            TestDown.Clear();
            TestMove = TestLook = Vector2.zero;
        }

        public static bool Down(KeyCode key)
        {
            int frame;
            return Input.GetKeyDown(key) || (TestDown.Count > 0 && TestDown.TryGetValue(key, out frame) && frame == Time.frameCount);
        }

        public static bool Held(KeyCode key) { return Input.GetKey(key) || (TestHeld.Count > 0 && TestHeld.Contains(key)); }

        // Nombor di atas papan kekunci atau di pad nombor. number: 1 hingga 9.
        public static bool Number(int number) { return Down(KeyCode.Alpha0 + number) || Down(KeyCode.Keypad0 + number); }

        public static bool Click { get { return Input.GetMouseButtonDown(0); } }
        public static bool Confirm { get { return Down(KeyCode.Space) || Down(KeyCode.Return) || Down(KeyCode.KeypadEnter); } }

        // Arah WASD atau anak panah, panjang paling banyak 1.
        public static Vector2 Move
        {
            get { return TestMove != Vector2.zero ? TestMove : Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f); }
        }

        // Gerakan tetikus pada frame ini.
        public static Vector2 Look { get { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) + TestLook; } }

        // Ujian automatik: tekan pada frame berikutnya, dan terus ditahan sehingga dilepaskan.
        public static void TestPress(KeyCode key) { TestDown[key] = Time.frameCount + 1; TestHeld.Add(key); }
        public static void TestRelease(KeyCode key) { TestHeld.Remove(key); }
    }
}
