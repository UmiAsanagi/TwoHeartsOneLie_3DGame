using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Bahagian timur rumah (lorong, bilik belajar, taman) dan kafe Hari 6.
    public static partial class HouseSceneBuilder
    {
        private const string CafePath = Root + "/Scenes/DayScene_Cafe.unity";
        private const string CafeFolder = Root + "/Environment/Cafe";
        private const int YardLayer = 8;

        // Collider dijana bersama model dan disenaraikan dalam fail .boxes.txt: nama|x|y|z|sx|sy|sz
        private static Dictionary<string, Transform> LoadColliders(string file, string groupName)
        {
            Transform group = new GameObject(groupName).transform;
            Dictionary<string, Transform> named = new Dictionary<string, Transform>();
            foreach (string line in File.ReadAllLines(file))
            {
                string[] p = line.Trim().Split('|');
                if (p.Length < 7) continue;
                float[] v = new float[6];
                for (int i = 0; i < 6; i++) v[i] = float.Parse(p[i + 1], CultureInfo.InvariantCulture);
                Transform t = Group(group, p[0]);
                t.position = new Vector3(v[0], v[1], v[2]);
                t.gameObject.AddComponent<BoxCollider>().size = new Vector3(v[3], v[4], v[5]);
                named[p[0]] = t;
            }
            return named;
        }

        // ---------- Rumah: bahagian timur ----------

        private static void BuildEastWing()
        {
            Dictionary<string, Transform> east = LoadColliders(HouseFolder + "/HouseEast.boxes.txt", "EastWing");
            Dictionary<string, Transform> yard = LoadColliders(HouseFolder + "/HouseYard.boxes.txt", "Yard");
            PlaceModel(HouseFolder, "HouseEast", HouseFolder, "HouseEastModel");
            GameObject yardModel = PlaceModel(HouseFolder, "HouseYard", HouseFolder, "HouseYardModel");
            foreach (Transform t in yardModel.GetComponentsInChildren<Transform>()) t.gameObject.layer = YardLayer;

            HidingSpot curtain = east["HideCurtain"].gameObject.AddComponent<HidingSpot>();
            curtain.prompt = "[E] Hide behind the curtain";
            curtain.overlay = 1;
            curtain.hideAnchor = Marker(curtain.transform, "HideAnchor", 10.55f, 0.02f, 2.02f, -20f);
            curtain.exitAnchor = Marker(curtain.transform, "ExitAnchor", 10.45f, 0.05f, 2.45f, -20f);

            HidingSpot bush = yard["HideBush"].gameObject.AddComponent<HidingSpot>();
            bush.prompt = "[E] Hide in the bushes";
            bush.overlay = 2;
            bush.hideAnchor = Marker(bush.transform, "HideAnchor", 11.55f, 0.02f, 0.35f, -125f);
            bush.exitAnchor = Marker(bush.transform, "ExitAnchor", 11.05f, 0.05f, 0.05f, -125f);

            Transform lights = GameObject.Find("Lights").transform;
            PointLight(lights, "Light_HallSouth", 6f, 2.4f, -1.6f, new Color(1f, 0.96f, 0.88f), 1.15f, 6f);
            PointLight(lights, "Light_HallNorth", 6f, 2.4f, 3.2f, new Color(1f, 0.96f, 0.88f), 1.15f, 6f);
            PointLight(lights, "Light_Study", 9f, 2.4f, 3.8f, new Color(1f, 0.96f, 0.90f), 1.5f, 7.5f);
            foreach (Light l in lights.GetComponentsInChildren<Light>()) l.cullingMask = ~(1 << YardLayer);

            // Matahari hanya untuk taman, supaya cahaya tidak bocor ke dalam rumah.
            Light sun = new GameObject("Light_YardSun").AddComponent<Light>();
            sun.transform.SetParent(lights, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
            sun.cullingMask = 1 << YardLayer;
        }

        private static void AddEastWaypoints(Transform p, Dictionary<string, Waypoint> w)
        {
            Point(p, w, "LivingHall", 4.3f, 1f, 90f, 0f);
            Point(p, w, "KitchenHall", 4.4f, 4.4f, 90f, 0f);
            Point(p, w, "HallLiving", 6f, 1f, 90f, 0f);
            Point(p, w, "HallKitchen", 6f, 4.4f, 0f, 3f);
            Point(p, w, "HallStudy", 6f, 3.4f, 90f, 0f);
            Point(p, w, "HallGarden", 6f, -1.4f, 90f, 0f);
            Point(p, w, "HallMirror", 6f, -3.12f, 180f, 5f);
            Point(p, w, "StudyDoor", 7.6f, 3.4f, 90f, 0f);
            Point(p, w, "Study", 8.8f, 3.5f, 90f, 0f);
            Point(p, w, "StudyShelf", 8.8f, 5.14f, 0f, 7f);
            Point(p, w, "StudyDesk", 9.86f, 3.62f, 90f, 6f);
            Point(p, w, "StudyGarden", 8.2f, 2.1f, 180f, 0f);
            Point(p, w, "GardenStudy", 8.2f, 0.8f, 180f, 0f);
            Point(p, w, "GardenTable", 8.6f, -1.1f, 140f, 6f);
            Point(p, w, "GardenDoor", 7.6f, -1.4f, 90f, 0f);
            Point(p, w, "GardenFlowers", 11.3f, -1.6f, 90f, 7f);
            Point(p, w, "GardenTree", 10.9f, -3.3f, 100f, 4f);

            Link(w, "LivingEast", "LivingHall");
            Link(w, "LivingHall", "HallLiving");
            Link(w, "Sink", "KitchenHall");
            Link(w, "Kitchen", "KitchenHall");
            Link(w, "KitchenHall", "HallKitchen");
            Link(w, "HallKitchen", "HallStudy");
            Link(w, "HallStudy", "HallLiving");
            Link(w, "HallLiving", "HallGarden");
            Link(w, "HallGarden", "HallMirror");
            Link(w, "HallStudy", "StudyDoor");
            Link(w, "StudyDoor", "Study");
            Link(w, "Study", "StudyShelf");
            Link(w, "Study", "StudyDesk");
            Link(w, "Study", "StudyGarden");
            Link(w, "StudyDoor", "StudyGarden");
            Link(w, "StudyGarden", "GardenStudy");
            Link(w, "GardenStudy", "GardenTable");
            Link(w, "GardenTable", "GardenDoor");
            Link(w, "GardenDoor", "HallGarden");
            Link(w, "GardenStudy", "GardenFlowers");
            Link(w, "GardenFlowers", "GardenTree");
        }

        // ---------- Kafe ----------

        private static Light BuildCafeRoom()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            LoadColliders(CafeFolder + "/Cafe.boxes.txt", "CafeColliders");
            PlaceModel(CafeFolder, "Cafe", CafeFolder, "CafeModel");
            BuildReflections(new Vector3(0f, 1.5f, 0.5f), new Vector3(12.2f, 3.1f, 10.2f));

            Transform p = new GameObject("Lights").transform;
            Color warm = new Color(1f, 0.90f, 0.80f);
            Light main = PointLight(p, "Light_Karuko", -4f, 2.05f, 0f, warm, 1.15f, 7.5f);
            PointLight(p, "Light_Ruka", 4f, 2.05f, 0f, warm, 1.15f, 7.5f);
            PointLight(p, "Light_Counter", 0f, 2.4f, 2.9f, warm, 1.25f, 8f);
            PointLight(p, "Light_Party", 0f, 2.5f, -1.7f, new Color(1f, 0.84f, 0.80f), 1.0f, 7f);
            return main;
        }

        private static DaySetup[] BuildCafeDay()
        {
            Transform root = new GameObject("Days").transform;
            Transform seats = new GameObject("Seats").transform;
            Waypoint k = Seat(seats, "KarukoSeat", -4.80f, 90f), r = Seat(seats, "RukaSeat", 4.80f, -90f);
            DaySetup d = Day(root, 6, "The Surprise", 15f, 300f, 1f, new Color(0.80f, 0.75f, 0.75f), new Color(1f, 0.90f, 0.80f),
                "The Two Boxes cake café. Karuko is on the left, Ruka is on the right, and each one thinks you invited only her.\n\nServe their cakes, tie a ribbon over their eyes, then lead them one by one to the party table by the window.\nDon't leave either of them alone for too long.",
                "Karuko laughs first. Then Ruka does, louder.\nFor the first time, you don't have to hide anything.");
            d.isFinale = true;
            d.steps = new DayStep[0];
            d.plans = new[] { Plan(CharacterId.Karuko, k, false, k, "", k), Plan(CharacterId.Ruka, r, false, r, "", r) };
            d.questions = DayContent.ForDay(6);
            return new[] { d };
        }

        private static Waypoint Seat(Transform parent, string name, float x, float yaw)
        {
            Waypoint w = Marker(parent, name, x, 0f, 0f, yaw).gameObject.AddComponent<Waypoint>();
            w.faceYaw = yaw;
            w.pauseSeconds = 9999f;
            return w;
        }

        private static void BuildCafeDirector(GameManager game, SuspicionSystem suspicion, PlayerInteraction interaction, FirstPersonController player, PartnerStealthAI karuko, PartnerStealthAI ruka)
        {
            // Syak tidak turun sendiri di sini. Pemain mesti melayan mereka.
            suspicion.passiveDecayPerSec = 0f;

            CafeDirector d = new GameObject("CafeDirector").AddComponent<CafeDirector>();
            d.gameManager = game;
            d.suspicionSystem = suspicion;
            d.interaction = interaction;
            d.player = player;
            d.karuko = BuildGuest(d, player, karuko, "Karuko", -0.52f, -1f);
            d.ruka = BuildGuest(d, player, ruka, "Ruka", 0.52f, 1f);

            Transform items = new GameObject("CafeItems").transform;
            d.cakes = new[]
            {
                CafeItem(items, "CakeStrawberry", CharacterId.Karuko, new Vector3(-0.75f, 0.99f, 3.74f), "[E] Take Karuko's strawberry cake", 0f),
                CafeItem(items, "CakeChocolate", CharacterId.Ruka, new Vector3(0.75f, 0.99f, 3.74f), "[E] Take Ruka's chocolate cake", 0f)
            };
            d.ribbons = new[]
            {
                CafeItem(items, "RibbonRed", CharacterId.Karuko, new Vector3(-0.25f, 0.99f, 3.76f), "[E] Take the red ribbon", -25f),
                CafeItem(items, "RibbonBlue", CharacterId.Ruka, new Vector3(0.25f, 0.99f, 3.76f), "[E] Take the blue ribbon", -25f)
            };
            GameObject servedK = CafeProp(items, "CakeStrawberry"), servedR = CafeProp(items, "CakeChocolate");
            servedK.transform.SetPositionAndRotation(new Vector3(-4.22f, 0.745f, 0f), Quaternion.Euler(0f, 90f, 0f) * servedK.transform.rotation);
            servedR.transform.SetPositionAndRotation(new Vector3(4.22f, 0.745f, 0f), Quaternion.Euler(0f, -90f, 0f) * servedR.transform.rotation);
            d.servedCakes = new[] { servedK, servedR };

            // Meja kejutan
            Transform party = Marker(d.transform, "PartySpot", 0f, 0.95f, -3.1f, 0f);
            BoxCollider box = party.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.0f, 1.3f, 1.2f);
            party.gameObject.AddComponent<CafeSpot>().director = d;

            // Sepanduk dilukis semula dari palang atasnya supaya boleh dibuka.
            GameObject cafe = GameObject.Find("CafeModel");
            PrefabUtility.UnpackPrefabInstance(cafe, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform pivot = Marker(null, "BannerPivot", 0f, 2.73f, -4.43f, 0f);
            foreach (Transform t in cafe.GetComponentsInChildren<Transform>()) if (t.name == "Banner") { t.SetParent(pivot, true); break; }
            pivot.position += Vector3.down * 0.55f; // rendah sedikit supaya tidak terlindung oleh kad Bond
            d.banner = pivot;

            d.confetti = new[] { Confetti(new Vector3(-1.3f, 1.2f, -2.5f), 25f), Confetti(new Vector3(1.3f, 1.2f, -2.5f), -25f) };
            d.partyLight = PointLight(GameObject.Find("Lights").transform, "Light_Surprise", 0f, 2.2f, -2.3f, new Color(1f, 0.80f, 0.86f), 1.3f, 5f);
            d.partyLight.shadows = LightShadows.None;

            d.karukoCalls = new[] { "Darling? Where did you go?", "Your seat is getting cold, darling.", "...I'm still here, you know.", "Darling. Come back and sit with me." };
            d.rukaCalls = new[] { "Hey! Did you forget about me?!", "How long does cake even take?!", "I-I'm not lonely! Just come here!", "Helloooo? Your guest is waiting!" };
            d.karukoTalk = new[] { "I picked this seat so I could watch the door for you.", "Do you like this place? I like it. You're in it.", "You keep looking at the counter. Am I boring you?", "Someone told me about this bakery. A receipt, actually. Funny." };
            d.rukaTalk = new[] { "This is the place from that receipt! I've been here three times already.", "D-don't stare at me while I eat!", "You're running around a lot. Do you work here now?", "I wore my good jacket today. Not for you! It was just clean." };
            d.karukoBlindTalk = new[] { "It's so dark. Say something so I know you're close.", "I can still smell the strawberries." };
            d.rukaBlindTalk = new[] { "If you draw on my face, I will end you.", "I can't see anything! Is it a puppy? Tell me it's a puppy." };
        }

        private static CafeGuest BuildGuest(CafeDirector d, FirstPersonController player, PartnerStealthAI ai, string name, float seatX, float side)
        {
            ai.scripted = true;
            // Tempat duduk ialah titik permulaan, tetapi watak mesti aktif di sini sebelum hari dimuatkan.
            CafeGuest g = ai.gameObject.AddComponent<CafeGuest>();
            CharacterVisual visual = ai.GetComponentInChildren<CharacterVisual>(true);
            g.ai = ai;
            g.visual = visual;
            g.player = player;

            GameObject extras = PlaceModel(CharacterFolder(name), name + "Extras", CharacterFolder(name), name + "Extras");
            PrefabUtility.UnpackPrefabInstance(extras, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            extras.transform.SetParent(visual.transform, false);
            Transform head = null, band = null;
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Head" && t.GetComponent<Renderer>() == null) head = t;
                else if (t.name == "Blindfold") band = t;
                else if (t.name == "LapBlanket") g.lapBlanket = t.gameObject;
            }
            band.SetParent(head, true);
            g.blindfold = band.gameObject;

            Transform talk = Group(ai.transform, "TalkBox");
            talk.localPosition = new Vector3(0f, 0.9f, 0.12f);
            BoxCollider box = talk.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.95f, 1.5f, 0.85f);
            CafeSpot spot = talk.gameObject.AddComponent<CafeSpot>();
            spot.director = d;
            spot.guest = g;
            g.talkBox = box;

            // Masuk dari hujung meja, lalu di belakangnya, kemudian duduk menghadap pemain.
            g.partyPath = new[] { new Vector3(side * 1.38f, 0f, -2.45f), new Vector3(side * 1.38f, 0f, -3.70f), new Vector3(seatX, 0f, -3.80f) };
            g.partyYaw = 0f;
            return g;
        }

        private static EvidenceObject CafeItem(Transform parent, string prop, CharacterId owner, Vector3 position, string prompt, float heldPitch)
        {
            Transform pickup = Group(parent, "Pickup_" + prop);
            pickup.position = position;
            BoxCollider box = pickup.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.30f, 0.26f, 0.34f);
            box.center = new Vector3(0f, 0.08f, 0f);
            Transform visual = Group(pickup, "Visual");
            CafeProp(visual, prop);
            EvidenceObject e = pickup.gameObject.AddComponent<EvidenceObject>();
            e.prompt = prompt;
            e.visual = visual.gameObject;
            // Pinggan dipegang rata pada tepinya, reben dipegang condong.
            bool plate = heldPitch == 0f;
            e.gripPosition = plate ? new Vector3(0f, -0.010f, 0.085f) : new Vector3(0f, -0.012f, 0.040f);
            e.carryPosition = plate ? new Vector3(0.165f, -0.185f, 0.36f) : new Vector3(0.17f, -0.15f, 0.42f);
            e.carryRotation = new Vector3(plate ? -3f : -30f, -16f, 0f);
            e.hasOwner = true;
            e.owner = owner;
            return e;
        }

        // Ambil satu barang daripada CafeProps.fbx.
        private static GameObject CafeProp(Transform parent, string name)
        {
            GameObject all = PlaceModel(CafeFolder, "CafeProps", CafeFolder, "CafeProps");
            PrefabUtility.UnpackPrefabInstance(all, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform found = all.transform.Find(name);
            found.SetParent(parent, false);
            Object.DestroyImmediate(all);
            return found.gameObject;
        }

        private static ParticleSystem Confetti(Vector3 position, float roll)
        {
            GameObject go = new GameObject("Confetti");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, roll, 0f);
            ParticleSystem p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = p.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = 0.32f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Gradient colours = new Gradient();
            colours.mode = GradientMode.Fixed;
            colours.SetKeys(new[]
            {
                new GradientColorKey(new Color(0.85f, 0.24f, 0.33f), 0.2f), new GradientColorKey(new Color(0.28f, 0.52f, 0.86f), 0.4f),
                new GradientColorKey(new Color(1f, 0.80f, 0.36f), 0.6f), new GradientColorKey(new Color(0.97f, 0.70f, 0.74f), 0.8f), new GradientColorKey(new Color(1f, 0.97f, 0.92f), 1f)
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            ParticleSystem.MinMaxGradient random = new ParticleSystem.MinMaxGradient(colours);
            random.mode = ParticleSystemGradientMode.RandomColor;
            main.startColor = random;

            ParticleSystem.EmissionModule emission = p.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 110), new ParticleSystem.Burst(0.35f, 60) });
            ParticleSystem.ShapeModule shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 24f;
            shape.radius = 0.06f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = p.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.dampen = 0.09f;
            drag.limit = 0.55f;
            ParticleSystem.RotationOverLifetimeModule spin = p.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            string path = Root + "/Materials/Confetti.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(m, path); }
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
            return p;
        }
    }
}
