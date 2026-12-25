using UnityEditor;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Perkara yang membuatkan bilik terasa hidup: cahaya tingkap, habuk, air, dan barang yang dipegang oleh gadis.
    public static partial class HouseSceneBuilder
    {
        // Lapisan TransparentFX: sinar dan habuk tidak muncul pada peta buku nota.
        private const int FxLayer = 1;

        private static Material SoftMaterial(string name)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Sprites/Default"));
            m.mainTexture = Spr("soft").texture;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------- Cahaya tingkap ----------

        private static Vector3 Aim(float pitch, float yaw) { return Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward; }

        // corner: sudut bawah tingkap. across dan up: tepi tingkap. along: arah dan panjang sinar.
        private static SunBeam Beam(Transform parent, DayCycleManager day, Vector3 corner, Vector3 across, Vector3 up, Vector3 along, Vector4 bars, float strength, int motes)
        {
            GameObject go = new GameObject("SunBeam");
            go.transform.SetParent(parent, false);
            go.layer = FxLayer;

            Mesh mesh = new Mesh { name = "SunBeam" };
            Vector3[] v = new Vector3[8];
            for (int i = 0; i < 8; i++) v[i] = corner + ((i & 1) != 0 ? across : Vector3.zero) + ((i & 2) != 0 ? up : Vector3.zero) + ((i & 4) != 0 ? along : Vector3.zero);
            int[] t = { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
            // Kotak ini boleh menjadi cermin, jadi pastikan mukanya sentiasa menghadap ke luar.
            Vector3 face = Vector3.Cross(v[2] - v[0], v[1] - v[0]);
            if (Vector3.Dot(face, along) > 0f) System.Array.Reverse(t);
            mesh.vertices = v;
            mesh.triangles = t;
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            string path = Root + "/Materials/SunBeam.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("TwoHearts/SunBeam"));
                AssetDatabase.CreateAsset(m, path);
            }
            m = new Material(m) { name = "SunBeam" };
            m.SetVector("_Bars", bars);
            m.SetFloat("_Strength", strength);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            SunBeam b = go.AddComponent<SunBeam>();
            b.dayCycle = day;
            b.volume = r;
            b.corner = corner;
            b.across = across;
            b.up = up;
            b.along = along;
            if (motes > 0) b.dust = Dust(go.transform, corner + (across + up + along) * 0.5f, across, up, along, motes);
            return b;
        }

        // Lampu yang bersinar dari luar tingkap. Topengnya (cookie) mengikut bentuk tingkap, lihat house/cookie.py.
        private static Light WindowSpot(Transform parent, string cookie, Vector3 center, float back, float pitch, float yaw, float angle, float intensity)
        {
            Light l = new GameObject("WindowLight").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = center - Aim(pitch, yaw) * back;
            l.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            l.type = LightType.Spot;
            l.spotAngle = angle;
            l.range = 13f;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.9f;
            l.shadowNearPlane = Mathf.Min(10f, back * 0.84f);
            l.cookie = Cookie(cookie);
            l.cullingMask = ~((1 << YardLayer) | (1 << FxLayer));
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        private static Texture2D Cookie(string name)
        {
            string path = HouseFolder + "/" + name + ".png";
            TextureImporter i = (TextureImporter)AssetImporter.GetAtPath(path);
            if (i == null) { Debug.LogError("[Pembina] Topeng cahaya tiada: " + path); return null; }
            if (i.textureType != TextureImporterType.Default || i.wrapMode != TextureWrapMode.Clamp || !i.borderMipmap)
            {
                i.textureType = TextureImporterType.Default;
                i.alphaSource = TextureImporterAlphaSource.FromInput;
                i.wrapMode = TextureWrapMode.Clamp;
                i.borderMipmap = true;
                i.mipmapEnabled = true;
                i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static ParticleSystem Dust(Transform parent, Vector3 center, Vector3 across, Vector3 up, Vector3 along, int count)
        {
            ParticleSystem p = Particles(parent, "Dust", SoftMaterial("Dust"));
            p.transform.position = center;
            p.transform.rotation = Quaternion.LookRotation(along, up);
            ParticleSystem.MainModule main = p.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.015f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.82f, 0.75f), new Color(1f, 0.90f, 0.70f, 0.35f));
            main.maxParticles = count * 2;
            main.prewarm = true;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = count / 8.5f;
            ParticleSystem.ShapeModule s = p.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(across.magnitude * 0.9f, up.magnitude * 0.62f, along.magnitude * 0.92f);
            ParticleSystem.NoiseModule n = p.noise;
            n.enabled = true;
            n.strength = 0.035f;
            n.frequency = 0.6f;
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
            p.gameObject.layer = FxLayer;
            return p;
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = p.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return p;
        }

        // Air yang mengalir: titisan rapat yang diregangkan mengikut arah jatuh.
        private static ParticleSystem Pour(Transform parent, string name, Vector3 local, Vector3 direction, float speed, float life, float size, float spread)
        {
            ParticleSystem p = Particles(parent, name, SoftMaterial("Water"));
            p.transform.localPosition = local;
            p.transform.localRotation = Quaternion.LookRotation(direction);
            ParticleSystem.MainModule main = p.main;
            main.playOnAwake = false;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.92f, speed * 1.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size * 1.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.91f, 1f, 0.75f), new Color(0.93f, 0.98f, 1f, 0.9f));
            main.gravityModifier = 1f;
            main.maxParticles = 160;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = 95f;
            ParticleSystem.ShapeModule s = p.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = spread;
            s.radius = size * 0.5f;
            ParticleSystemRenderer r = p.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2.4f;
            r.velocityScale = 0.02f;
            return p;
        }

        // ---------- Rumah ----------

        private static void BuildDaylight(Transform parent, DayCycleManager day)
        {
            // Ruang tamu: tingkap barat.
            Vector3 d = Aim(36f, 68f);
            SunBeam living = Beam(parent, day, new Vector3(-4.95f, 0.92f, -0.80f), new Vector3(0f, 0f, 1.60f), new Vector3(0f, 1.16f, 0f), d * 3.6f, new Vector4(0.5f, 0.60f, 0.022f, 0.045f), 0.20f, 34);
            living.spot = WindowSpot(living.transform, "c_living", new Vector3(-4.98f, 1.50f, 0f), 4f, 36f, 68f, 30f, 3.4f);

            // Bilik belajar: pintu taman dan tingkap di sebelahnya. Satu lampu untuk kedua-duanya.
            d = Aim(40f, 20f);
            SunBeam door = Beam(parent, day, new Vector3(7.67f, 0.02f, 1.60f), new Vector3(1.06f, 0f, 0f), new Vector3(0f, 2.06f, 0f), d * 3.3f, new Vector4(-1f, -1f, 0.03f, 0.03f), 0.15f, 26);
            door.spot = WindowSpot(door.transform, "c_study", new Vector3(8.95f, 1.10f, 1.55f), 4.5f, 40f, 20f, 44f, 2.7f);
            Beam(parent, day, new Vector3(9.28f, 0.93f, 1.60f), new Vector3(0.94f, 0f, 0f), new Vector3(0f, 1.15f, 0f), d * 3.3f, new Vector4(0.5f, -1f, 0.05f, 0.03f), 0.17f, 18);
        }

        private static void BuildSchoolDaylight(Transform parent, DayCycleManager day)
        {
            BuildReflections(new Vector3(0f, 1.45f, 3.5f), new Vector3(9.4f, 3f, 7.1f), new Vector3(0f, 1.45f, -1.2f), new Vector3(14f, 3f, 2.4f));
            Vector3 d = Aim(25f, 196f);
            foreach (float x in new[] { -3.05f, 0f, 3.05f })
                Beam(parent, day, new Vector3(x - 1.22f, 0.98f, 6.98f), new Vector3(2.44f, 0f, 0f), new Vector3(0f, 1.55f, 0f), d * 6.0f, new Vector4(0.5f, 0.66f, 0.02f, 0.035f), 0.13f, 26);
        }

        // ---------- Pantulan lantai ----------

        // rooms: pusat dan saiz setiap bilik, berselang-seli.
        private static void BuildReflections(params Vector3[] rooms)
        {
            GameObject root = new GameObject("Reflections");
            RoomReflection all = root.AddComponent<RoomReflection>();
            all.probes = new ReflectionProbe[rooms.Length / 2];
            for (int i = 0; i < all.probes.Length; i++)
            {
                GameObject go = new GameObject("Room" + i);
                go.transform.SetParent(root.transform, false);
                go.transform.position = rooms[i * 2];
                ReflectionProbe p = go.AddComponent<ReflectionProbe>();
                p.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                p.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
                p.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                p.size = rooms[i * 2 + 1];
                p.boxProjection = true;
                p.resolution = 256;
                p.hdr = true;
                p.nearClipPlane = 0.05f;
                p.farClipPlane = 24f;
                p.shadowDistance = 20f;
                p.cullingMask = ~(1 << FxLayer);
                p.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
                p.backgroundColor = new Color(0.72f, 0.82f, 0.92f);
                all.probes[i] = p;
            }
        }

        // Paip di sinki dapur, dan burung di taman.
        private static void BuildWaterAndBirds(Transform parent)
        {
            Transform tap = Group(parent, "Faucet");
            tap.position = new Vector3(3.8f, 1.115f, 5.74f);
            Faucet f = tap.gameObject.AddComponent<Faucet>();
            f.stream = Pour(tap, "Stream", Vector3.zero, Vector3.down, 0.9f, 0.16f, 0.020f, 1.5f);
            BuildReflections(
                new Vector3(0f, 1.35f, -1f), new Vector3(10f, 2.8f, 6f),
                new Vector3(-2.5f, 1.35f, 4f), new Vector3(5f, 2.8f, 4f),
                new Vector3(2.5f, 1.35f, 4f), new Vector3(5f, 2.8f, 4f),
                new Vector3(6f, 1.35f, 1f), new Vector3(1.9f, 2.8f, 10f),
                new Vector3(9f, 1.35f, 3.8f), new Vector3(4.1f, 2.8f, 4.5f));
            LoopSound(parent, "birds", new Vector3(11.4f, 2.4f, -1.8f), 0.45f, 2.5f, 13f);
        }

        // ---------- Barang yang dipegang oleh gadis ----------

        private static void AddActivities(PartnerStealthAI ai, bool school)
        {
            CharacterVisual visual = ai.GetComponentInChildren<CharacterVisual>(true);
            if (visual == null) return;
            Transform root = Group(ai.transform, "Activities");
            ActivityProps a = root.gameObject.AddComponent<ActivityProps>();
            a.book = Held(root, "Book");
            if (school)
            {
                a.eraser = Held(root, "Eraser");
                a.broom = Held(root, "Broom");
            }
            else
            {
                a.mug = Held(root, "Mug");
                a.can = Held(root, "WateringCan");
                a.sponge = Held(root, "Sponge");
                a.plate = Held(root, "Plate");
                a.pour = Pour(a.can, "Pour", new Vector3(0f, -0.012f, 0.262f), new Vector3(0f, -0.12f, 1f), 0.75f, 0.62f, 0.011f, 7f);
            }
            visual.props = a;
        }
    }
}
