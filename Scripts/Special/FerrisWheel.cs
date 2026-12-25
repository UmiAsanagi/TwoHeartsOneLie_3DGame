using UnityEngine;

namespace TwoHearts
{
    // Roda berputar perlahan pada paksinya. Kabin mengikut pusingan tetapi sentiasa tegak.
    // Skrip ini berada pada induk kosong, supaya putaran asal model (paksi FBX) tidak ditimpa.
    public class FerrisWheel : MonoBehaviour
    {
        [Tooltip("Kosongkan elemen 0 jika tempat itu diambil oleh kabin penumpang.")]
        public Transform[] cabins;
        public float radius = 13f;
        public float degreesPerSecond = 2.4f;

        [Header("Kabin penumpang (pilihan)")]
        public Transform rider;
        [Tooltip("Jarak dari paksi gantungan ke lantai kabin penumpang.")]
        public float riderDrop = 2.75f;

        [Tooltip("Sudut kabin pertama. -90 ialah bawah, 90 ialah puncak.")]
        public float angle;

        // Arah asal roda diambil daripada induk, jadi hasilnya sama di dalam editor dan semasa bermain.
        private Quaternion Home { get { return transform.parent != null ? transform.parent.rotation : Quaternion.identity; } }

        private void Awake() { SetAngle(angle); }

        private void Update()
        {
            if (degreesPerSecond != 0f) SetAngle(angle + degreesPerSecond * Time.deltaTime);
        }

        public void SetAngle(float value)
        {
            angle = value;
            transform.rotation = Home * Quaternion.Euler(0f, 0f, angle);
            for (int i = 0; i < cabins.Length; i++) if (cabins[i] != null) cabins[i].position = Seat(i);
            if (rider != null) rider.position = Seat(0) + Vector3.down * riderDrop;
        }

        private Vector3 Seat(int i)
        {
            float a = (angle + i * 360f / cabins.Length) * Mathf.Deg2Rad;
            return transform.position + Home * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
        }
    }
}
