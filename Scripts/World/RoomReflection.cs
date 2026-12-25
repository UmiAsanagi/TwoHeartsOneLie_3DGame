using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    // Pantulan lembut bilik pada lantai. Ia dirakam sekali sahaja semasa scene dibuka, tanpa watak, kemudian tidak menggunakan masa lagi.
    public class RoomReflection : MonoBehaviour
    {
        public ReflectionProbe[] probes = new ReflectionProbe[0];

        private IEnumerator Start()
        {
            bool on = GameSettings.Quality > 0;
            foreach (ReflectionProbe p in probes) p.enabled = on;
            if (!on) yield break;

            // Tunggu lampu dan warna hari siap ditetapkan.
            yield return null;
            List<Renderer> hidden = new List<Renderer>();
            foreach (SkinnedMeshRenderer r in FindObjectsOfType<SkinnedMeshRenderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
            foreach (ReflectionProbe p in probes) p.RenderProbe();
            yield return new WaitForEndOfFrame();
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
        }
    }
}
