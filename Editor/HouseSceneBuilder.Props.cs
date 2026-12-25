using System.IO;
using UnityEditor;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Barang sebenar (Props.fbx): kaset, radio, beg, surat, tangan pemain dan perkara kecil yang menghidupkan rumah.
    public static partial class HouseSceneBuilder
    {
        private const string PropFolder = Root + "/Environment/Props";
        private static GameObject _propSource;

        // Salin satu barang daripada Props.fbx. Asalnya ialah titik putar barang itu.
        private static GameObject Prop(Transform parent, string name, Vector3 position = default(Vector3), Vector3 euler = default(Vector3))
        {
            if (_propSource == null)
            {
                Object.DestroyImmediate(PlaceModel(PropFolder, "Props", PropFolder, "Props"));
                _propSource = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "/Props.fbx");
            }
            Transform found = _propSource.transform.Find(name);
            if (found == null) { Debug.LogError("[Pembina] Barang tidak dijumpai dalam Props.fbx: " + name); return new GameObject(name); }
            GameObject go = Object.Instantiate(found.gameObject, parent, false);
            go.name = name;
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler) * found.localRotation;
            return go;
        }

        // Barang yang digerakkan oleh skrip. Pemegangnya mengikut paksi Unity (y atas, z depan), manakala modelnya mempunyai putaran sendiri daripada fail FBX.
        private static Transform Held(Transform parent, string name, Vector3 position = default(Vector3))
        {
            Transform holder = Group(parent, name + "Holder");
            holder.localPosition = position;
            Prop(holder, name);
            return holder;
        }

        private static void NoShadow(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static BoxCollider Solid(GameObject go, Vector3 center, Vector3 size)
        {
            BoxCollider c = go.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        // ---------- Barang rahsia ----------

        private static void BuildItem(Transform p, Item item) { Prop(p, item.ToString()); }

        // Cara barang dipegang: kad ditegakkan di hadapan pemain, kaset dipegang dari tepi kanan.
        private static void SetGrip(EvidenceObject e, Item item)
        {
            if (item == Item.Cassette)
            {
                Quaternion side = Quaternion.Euler(0f, 90f, 0f);
                e.gripPosition = new Vector3(0f, -0.0085f, 0.050f);
                e.gripRotation = side.eulerAngles;
                e.carryPosition = new Vector3(0.175f, -0.110f, 0.42f);
                e.carryRotation = (Quaternion.Euler(-66f, 6f, 0f) * Quaternion.Inverse(side)).eulerAngles;
                return;
            }
            e.gripPosition = new Vector3(0f, -0.003f, HalfLength(item) - 0.017f);
        }

        private static float HalfLength(Item item) { return item == Item.Bookmark ? 0.0855f : item == Item.Note ? 0.095f : item == Item.Receipt ? 0.1075f : 0.0625f; }

        // Tempat letak: kotak pencetus, kedudukan akhir barang, dan gerakan memasukkannya.
        private class Spot
        {
            public Vector3 zone, size;
            public Transform above, inside, opener, push, key;
            public Vector3 openEuler, keyTravel;
            public Transform[] glow = new Transform[0];
            public string openSound = "", slideSound = "paper_slide", closeSound = "", keySound = "";
            public bool flat, song;
            public Transform[] reels = new Transform[0];
            public float hold = 3f;
            // Tinggi mulut beg. Barang mesti tenggelam sedikit di bawahnya supaya penutup boleh ditutup.
            public float mouth;
            // Diisi jika beg berdiri di tengah bilik dan boleh didekati dari mana-mana arah.
            public Transform swivel;
        }

        // Permukaan rata seperti meja.
        private static Spot Surface(Transform day, Vector3 zone, Vector3 size, Vector3 placed)
        {
            Transform at = Group(day, "PlacePoint");
            at.position = placed;
            Spot s = new Spot { zone = zone, size = size, flat = true };
            s.inside = Group(at, "Inside");
            s.above = Group(at, "Above");
            s.above.localPosition = new Vector3(0f, 0.11f, 0f);
            return s;
        }

        // Beg sekolah dengan penutup berengsel. yaw 0: hadapan beg menghadap -z.
        private static Spot Bag(Transform parent, bool ruka, Vector3 position, float yaw)
        {
            string who = ruka ? "R" : "K";
            float height = ruka ? 0.27f : 0.29f, depth = ruka ? 0.17f : 0.15f;
            Transform bag = Group(parent, ruka ? "RukaBag" : "KarukoBag");
            bag.position = position;
            bag.rotation = Quaternion.Euler(0f, yaw, 0f);
            Prop(bag, "Bag" + who);
            Transform hinge = Group(bag, "Hinge");
            hinge.localPosition = new Vector3(0f, height, depth * 0.5f);
            Prop(hinge, "Flap" + who);
            Solid(bag.gameObject, new Vector3(0f, height * 0.55f, 0f), new Vector3(ruka ? 0.43f : 0.40f, height * 1.1f, depth + 0.06f));

            // Surat masuk dari atas, mukanya menghadap hadapan beg.
            Quaternion down = Quaternion.LookRotation(Vector3.down, Vector3.back);
            Spot s = new Spot { opener = hinge, openEuler = new Vector3(104f, 0f, 0f), openSound = "bag_open", closeSound = "bag_close", glow = new[] { bag }, mouth = height };
            s.above = Group(bag, "Above");
            s.above.localPosition = new Vector3(-0.03f, height + 0.15f, -0.035f);
            s.above.localRotation = down;
            s.inside = Group(bag, "Inside");
            s.inside.localPosition = new Vector3(-0.03f, height - 0.055f, -0.035f);
            s.inside.localRotation = down;
            s.push = Group(hinge, "Push");
            s.push.localPosition = new Vector3(0.02f, 0.02f, -depth - 0.012f);
            s.zone = bag.TransformPoint(new Vector3(0f, height * 0.6f, 0f));
            s.size = bag.rotation * new Vector3(0.52f, 0.46f, 0.36f);
            s.size = new Vector3(Mathf.Abs(s.size.x), s.size.y, Mathf.Abs(s.size.z));
            return s;
        }

        // Radio kaset. Pintunya condong ke hadapan, kaset turun ke dalam pintu, kemudian pintu ditutup dan butang ditekan.
        private static Spot Radio(Transform parent, Vector3 position)
        {
            Transform radio = Group(parent, "Radio");
            radio.position = position;
            Prop(radio, "RadioBody");
            Solid(radio.gameObject, Vector3.zero, new Vector3(0.56f, 0.28f, 0.17f));
            Transform hinge = Group(radio, "Deck");
            hinge.localPosition = new Vector3(0f, -0.0745f, -0.0775f);
            Prop(hinge, "RadioDoor");
            Transform key = Group(radio, "PlayKey");
            key.localPosition = new Vector3(0f, 0.135f, -0.050f);
            Prop(key, "RadioKey");

            Quaternion upright = Quaternion.Euler(-90f, 0f, 0f);
            Spot s = new Spot { opener = hinge, openEuler = new Vector3(-36f, 0f, 0f), key = key, keyTravel = new Vector3(0f, -0.008f, 0f), song = true, hold = 3.4f, glow = new[] { radio } };
            s.openSound = "deck_open"; s.slideSound = "tape_slide"; s.closeSound = "deck_close"; s.keySound = "key_press";
            s.inside = Group(hinge, "Inside");
            s.inside.localPosition = new Vector3(0f, 0.0630f, 0.0255f);
            s.inside.localRotation = upright;
            s.above = Group(hinge, "Above");
            s.above.localPosition = new Vector3(0f, 0.182f, 0.0235f);
            s.above.localRotation = upright;
            s.push = Group(hinge, "Push");
            s.push.localPosition = new Vector3(0.03f, 0.098f, -0.012f);
            s.reels = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                s.reels[i] = Group(radio, "Reel" + i);
                s.reels[i].localPosition = new Vector3(i == 0 ? -0.027f : 0.027f, -0.003f, -0.0735f);
                Prop(s.reels[i], "RadioReel");
            }
            s.zone = position + new Vector3(0f, 0.02f, -0.06f);
            s.size = new Vector3(0.62f, 0.40f, 0.34f);
            return s;
        }

        // ---------- Tangan pemain ----------

        private static Transform BuildHand(Transform cam, FirstPersonController controller, PlayerInteraction interaction, GameManager game)
        {
            Transform root = Group(cam, "PlayerHand");
            Transform pinch = Group(root, "HoldPoint");
            GameObject hand = Prop(pinch, "Hand");
            Transform cuff = Held(root, "Cuff"), sleeve = Held(root, "Sleeve");
            NoShadow(root.gameObject);
            PlayerHand h = root.gameObject.AddComponent<PlayerHand>();
            h.gameManager = game;
            h.interaction = interaction;
            h.controller = controller;
            h.pinch = pinch;
            h.mesh = Skinned(hand);
            h.mesh.updateWhenOffscreen = true;
            h.cuff = cuff;
            h.sleeve = sleeve;
            h.renderers = new Renderer[] { h.mesh, cuff.GetComponentInChildren<Renderer>(), sleeve.GetComponentInChildren<Renderer>() };
            interaction.hand = h;
            interaction.holdPoint = pinch;
            return pinch;
        }

        // Tangan mempunyai dua bentuk (terbuka, menunjuk), jadi ia memerlukan SkinnedMeshRenderer walaupun tiada tulang.
        private static SkinnedMeshRenderer Skinned(GameObject go, int shapes = 2)
        {
            SkinnedMeshRenderer s = go.GetComponent<SkinnedMeshRenderer>();
            if (s != null) return s;
            MeshRenderer old = go.GetComponent<MeshRenderer>();
            MeshFilter filter = go.GetComponent<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            Material[] materials = old.sharedMaterials;
            Object.DestroyImmediate(old);
            Object.DestroyImmediate(filter);
            s = go.AddComponent<SkinnedMeshRenderer>();
            s.sharedMesh = mesh;
            s.sharedMaterials = materials;
            s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mesh.blendShapeCount < shapes) Debug.LogError("[Pembina] Bentuk tangan tidak diimport: " + mesh.blendShapeCount);
            return s;
        }

        // ---------- Rumah yang hidup ----------

        private static void BuildLivingDetails(DayCycleManager day)
        {
            Transform p = new GameObject("LivingDetails").transform;

            Transform tv = Group(p, "Tv");
            tv.position = new Vector3(0.15f, 0f, 1.74f);
            Prop(tv, "TvSet");
            TvScreen show = tv.gameObject.AddComponent<TvScreen>();
            show.screen = Prop(tv, "TvScreen").GetComponent<Renderer>();
            show.glow = PointLight(tv, "TvGlow", 0.08f, 0.75f, 1.22f, new Color(0.62f, 0.70f, 1f), 0.42f, 2.4f);
            show.glow.shadows = LightShadows.None;
            Solid(tv.gameObject, new Vector3(0f, 0.5f, 0f), new Vector3(1.38f, 1.0f, 0.40f));
            LoopSound(tv, "tv_show", new Vector3(0f, 0.8f, -0.2f), 0.30f, 0.8f, 5.5f);

            Transform bowl = Group(tv, "FishBowl");
            bowl.localPosition = new Vector3(0.53f, 0.43f, -0.01f);
            Prop(bowl, "BowlInside");
            NoShadow(Prop(bowl, "BowlGlass"));
            Transform fish = Held(bowl, "Fish", new Vector3(0f, 0.072f, 0f));
            NoShadow(fish.gameObject);
            fish.gameObject.AddComponent<FishSwim>();

            Transform clock = Clock(p, day, new Vector3(2.6f, 1.95f, -3.965f), 180f, 16f);
            clock.name = "LivingClock";

            Transform dining = Group(p, "Dining");
            dining.position = new Vector3(0.42f, 0f, 3.15f);
            Prop(dining, "DiningSet");
            Solid(dining.gameObject, new Vector3(0f, 0.375f, 0f), new Vector3(0.68f, 0.75f, 1.14f));
            for (int i = -1; i <= 1; i += 2) Solid(dining.gameObject, new Vector3(0.52f, 0.235f, 0.30f * i), new Vector3(0.32f, 0.47f, 0.32f));
            Prop(p, "KitchenShelf", new Vector3(0.05f, 1.42f, 2.98f));
            Prop(p, "PendantLamp", new Vector3(0.46f, 2.8f, 3.15f));

            Prop(p, "TableDecor", new Vector3(-0.44f, 0.4478f, -1.10f), new Vector3(0f, 14f, 0f));
            BuildWaterAndBirds(p);
            BuildDaylight(p, day);
        }

        private static Transform Clock(Transform parent, DayCycleManager day, Vector3 position, float yaw, float hour)
        {
            Transform c = Marker(parent, "Clock", position.x, position.y, position.z, yaw);
            Prop(c, "ClockBody");
            WallClock w = c.gameObject.AddComponent<WallClock>();
            w.dayCycle = day;
            w.startHour = hour;
            string[] hands = { "ClockHour", "ClockMinute", "ClockSecond" };
            Transform[] turn = new Transform[3];
            for (int i = 0; i < 3; i++) { turn[i] = Group(c, hands[i] + "Pivot"); NoShadow(Prop(turn[i], hands[i])); }
            w.hourHand = turn[0]; w.minuteHand = turn[1]; w.secondHand = turn[2];
            return c;
        }

        // Bunyi suasana yang datang dari satu tempat dalam bilik.
        private static void LoopSound(Transform parent, string clip, Vector3 localPosition, float volume, float near, float far)
        {
            Transform t = Group(parent, "Sound_" + clip);
            t.localPosition = localPosition;
            AudioSource s = t.gameObject.AddComponent<AudioSource>();
            s.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Sfx/" + clip + ".wav");
            s.loop = true;
            s.playOnAwake = true;
            s.spatialBlend = 1f;
            s.dopplerLevel = 0f;
            s.minDistance = near;
            s.maxDistance = far;
            s.rolloffMode = AudioRolloffMode.Linear;
            t.gameObject.AddComponent<PlaceSound>().volume = volume;
        }

        // Kilauan kecil di atas barang yang perlu dituju.
        private static ParticleSystem Sparkle(Transform parent, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject("Sparkle");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.identity;
            ParticleSystem p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = p.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            main.startColor = new Color(1f, 0.93f, 0.62f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;
            ParticleSystem.EmissionModule emission = p.emission;
            emission.rateOverTime = 4.5f;
            ParticleSystem.ShapeModule shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            ParticleSystem.VelocityOverLifetimeModule rise = p.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.x = rise.z = new ParticleSystem.MinMaxCurve(0f);
            rise.y = new ParticleSystem.MinMaxCurve(0.07f);
            ParticleSystem.SizeOverLifetimeModule grow = p.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

            string path = Root + "/Materials/Sparkle.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Sprites/Default"));
                m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/UI/emote_sparkle.png");
                AssetDatabase.CreateAsset(m, path);
            }
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }
    }
}
