using UnityEngine;

namespace TwoHearts
{
    // Berputar tanpa henti selagi objek lain (contohnya kaset yang sudah dimasukkan) aktif.
    public class Spinner : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 0f, -110f);
        public GameObject whileActive;

        private void Update()
        {
            if (whileActive == null || whileActive.activeInHierarchy) transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
