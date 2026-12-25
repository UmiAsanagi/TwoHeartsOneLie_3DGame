using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Bahagian kedua pembina: watak, barang, enam hari dan scene pengakhiran.
    public static partial class HouseSceneBuilder
    {
        private enum Item { Bookmark, Cassette, Note, Receipt, CardRed, CardBlue, Cup }

        // ---------- Watak (model sementara, akan diganti dengan VRM) ----------

        private static PartnerStealthAI BuildKaruko()
        {
            Transform head;
            Renderer[] eyes;
            GameObject root = BuildGirl("Karuko", false, false, out head, out eyes);
            PartnerStealthAI ai = AddBrain(root, head, eyes, CharacterId.Karuko);
            return ai;
        }

        private static PartnerStealthAI BuildRuka()
        {
            Transform head;
            Renderer[] eyes;
            GameObject root = BuildGirl("Ruka", true, false, out head, out eyes);
            return AddBrain(root, head, eyes, CharacterId.Ruka);
        }

        private static void SetRukaPersonality(PartnerStealthAI ai)
        {
            ai.moveSpeed = 1.95f;
            ai.pauseScale = 0.8f;
            ai.investigateSeconds = 1.5f;
            ai.hearLine = "Huh? W-was that you?";
            ai.waryLine = "Why do you keep looking at me like that?";
            ai.dangerLine = "Okay, now you're REALLY acting weird!";
            ai.blockedLine = "Hey! You're blocking the way!";
            ai.calmEyes = new Color(0.62f, 0.34f, 0.10f);
            ai.waryEyes = new Color(0.85f, 0.45f, 0.05f);
            ai.dangerEyes = new Color(0.15f, 0.45f, 1f);
        }

        private static PartnerStealthAI AddBrain(GameObject root, Transform head, Renderer[] eyes, CharacterId id)
        {
            root.layer = IgnoreRaycastLayer;
            CapsuleCollider body = root.AddComponent<CapsuleCollider>();
            body.height = 1.6f;
            body.radius = 0.25f;
            body.center = new Vector3(0f, 0.8f, 0f);
            LineOfSightDetector detector = root.AddComponent<LineOfSightDetector>();
            detector.ownerId = id;
            detector.head = head;
            PartnerStealthAI ai = root.AddComponent<PartnerStealthAI>();
            ai.detector = detector;
            ai.headPivot = head;
            ai.eyeRenderers = eyes;
            return ai;
        }

        private static GameObject BuildGirl(string name, bool ruka, bool wedding, out Transform head, out Renderer[] eyes)
        {
            GameObject root = new GameObject(name);
            Material hair = ruka ? Mat("RukaHair", 0.26f, 0.15f, 0.10f) : Mat("KarukoHair", 0.07f, 0.06f, 0.08f);
            Material skin = Mat("Skin", 0.96f, 0.80f, 0.72f);
            Material accent = ruka ? Mat("RukaBlue", 0.17f, 0.37f, 0.54f) : Mat("KarukoRed", 0.70f, 0.08f, 0.14f);
            Material dress = Mat("WeddingWhite", 0.97f, 0.96f, 0.94f);
            Material top = wedding ? dress : ruka ? Mat("RukaJacket", 0.14f, 0.20f, 0.36f) : Mat("KarukoCardigan", 0.16f, 0.15f, 0.18f);
            Material skirt = wedding ? dress : ruka ? Mat("RukaSkirt", 0.16f, 0.21f, 0.35f) : Mat("KarukoSkirt", 0.13f, 0.15f, 0.24f);
            Material eye = ruka ? Mat("RukaEye", 0.62f, 0.34f, 0.10f) : Mat("KarukoEye", 0.12f, 0.08f, 0.10f);

            Transform m = Group(root.transform, "PlaceholderModel");
            if (wedding)
            {
                LocalPart(m, PrimitiveType.Cylinder, "DressLow", dress, new Vector3(0f, 0.2f, 0f), new Vector3(0.78f, 0.2f, 0.74f));
                LocalPart(m, PrimitiveType.Cylinder, "DressMid", dress, new Vector3(0f, 0.58f, 0f), new Vector3(0.56f, 0.2f, 0.52f));
                LocalPart(m, PrimitiveType.Sphere, "Bouquet", accent, new Vector3(0f, 0.92f, 0.24f), new Vector3(0.24f, 0.2f, 0.2f));
            }
            else
            {
                Material legs = ruka ? skin : hair;
                LocalPart(m, PrimitiveType.Cylinder, "LegL", legs, new Vector3(-0.09f, 0.35f, 0f), new Vector3(0.11f, 0.35f, 0.11f));
                LocalPart(m, PrimitiveType.Cylinder, "LegR", legs, new Vector3(0.09f, 0.35f, 0f), new Vector3(0.11f, 0.35f, 0.11f));
            }
            LocalPart(m, PrimitiveType.Cylinder, "Skirt", skirt, new Vector3(0f, 0.72f, 0f), new Vector3(0.42f, 0.14f, 0.38f));
            LocalPart(m, PrimitiveType.Capsule, "Top", top, new Vector3(0f, 1.03f, 0f), new Vector3(0.38f, 0.32f, 0.28f));
            LocalPart(m, PrimitiveType.Capsule, "ArmL", top, new Vector3(-0.23f, 0.98f, 0f), new Vector3(0.11f, 0.28f, 0.11f));
            LocalPart(m, PrimitiveType.Capsule, "ArmR", top, new Vector3(0.23f, 0.98f, 0f), new Vector3(0.11f, 0.28f, 0.11f));
            LocalPart(m, PrimitiveType.Cube, "RibbonL", accent, new Vector3(-0.06f, 1.2f, 0.14f), new Vector3(0.1f, 0.07f, 0.04f));
            LocalPart(m, PrimitiveType.Cube, "RibbonR", accent, new Vector3(0.06f, 1.2f, 0.14f), new Vector3(0.1f, 0.07f, 0.04f));

            head = Group(root.transform, "HeadPivot");
            head.localPosition = new Vector3(0f, 1.46f, 0f);
            LocalPart(head, PrimitiveType.Sphere, "Face", skin, Vector3.zero, new Vector3(0.26f, 0.30f, 0.26f));
            LocalPart(head, PrimitiveType.Sphere, "HairBack", hair, new Vector3(0f, 0.03f, -0.045f), new Vector3(0.33f, 0.36f, 0.30f));
            LocalPart(head, PrimitiveType.Cube, "Fringe", hair, new Vector3(0f, 0.085f, 0.105f), new Vector3(0.22f, 0.05f, 0.05f));
            if (ruka)
            {
                LocalPart(head, PrimitiveType.Sphere, "Scrunchie", accent, new Vector3(0f, 0.17f, -0.14f), new Vector3(0.12f, 0.1f, 0.12f));
                Renderer tail = LocalPart(head, PrimitiveType.Capsule, "Ponytail", hair, new Vector3(0f, -0.03f, -0.25f), new Vector3(0.12f, 0.24f, 0.12f));
                tail.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            }
            if (wedding) LocalPart(head, PrimitiveType.Cube, "Veil", dress, new Vector3(0f, -0.12f, -0.22f), new Vector3(0.34f, 0.6f, 0.02f));

            Renderer eyeL = LocalPart(head, PrimitiveType.Sphere, "EyeL", eye, new Vector3(-0.055f, 0.005f, 0.115f), new Vector3(0.045f, 0.06f, 0.03f));
            Renderer eyeR = LocalPart(head, PrimitiveType.Sphere, "EyeR", eye, new Vector3(0.055f, 0.005f, 0.115f), new Vector3(0.045f, 0.06f, 0.03f));
            eyes = new[] { eyeL, eyeR };
            return root;
        }

        // ---------- Hari ----------

        private static readonly Vector3 TableZone = new Vector3(0f, 0.24f, -1f);
        private static readonly Vector3 TableSize = new Vector3(1.44f, 0.46f, 0.84f);
        // Bangku di pintu depan: hanya beg gadis yang datang hari itu diletakkan di sini.
        private static readonly Vector3 Bench = new Vector3(-4.72f, 0.4178f, -2.5f);

        private static DaySetup[] BuildDays(Dictionary<string, Waypoint> w)
        {
            Transform root = new GameObject("Days").transform;
            Vector3 desk = new Vector3(-2.1f, 0.754f, 5.6f), radioAt = new Vector3(1.6f, 1.0395f, 5.75f);
            Color warm = new Color(1f, 0.82f, 0.64f), crisp = new Color(1f, 0.95f, 0.86f);
            Color warmAmbient = new Color(0.66f, 0.60f, 0.60f), crispAmbient = new Color(0.54f, 0.56f, 0.60f);

            DaySetup d1 = Day(root, 1, "The Bookmark", 15f, 200f, 1f, warmAmbient, warm,
                "Karuko is visiting today. Ruka left her favourite bookmark here.\nIf Karuko finds it by herself, she might like it before she knows whose it is.\n\nTake the bookmark from the bedroom desk and slip it onto the coffee table.\nDon't let Karuko see you with it.",
                "Karuko keeps the bookmark. She has no idea it's Ruka's favourite.");
            Bag(d1.transform, false, Bench, -90f);
            Radio(d1.transform, radioAt);
            d1.plans = new[] { Plan(CharacterId.Karuko, w["Sink"], false, w["Table"],
                "Oh? This bookmark... it's so pretty. Whoever picked this has lovely taste.", w["Window"], w["Table"], w["StudyShelf"], w["Sink"], w["Shelf"], w["GardenTable"]) };
            d1.steps = new[] { Step(d1, Item.Bookmark, desk, Surface(d1.transform, TableZone, TableSize, new Vector3(0.2f, 0.4482f, -0.85f)), "Take Ruka's bookmark",
                "Slip the bookmark onto the table", "Take Ruka's bookmark from the bedroom desk", "Slip the bookmark onto the coffee table while Karuko isn't looking") };

            DaySetup d2 = Day(root, 2, "Her Favourite Song", 15f, 210f, 1f, crispAmbient, crisp,
                "Ruka's turn. She moves fast and gets loud, but she calms down quickly too.\nKaruko's favourite song is on an old cassette in the study, down the hallway.\n\nPut it in the kitchen radio and press play while Ruka is out of the kitchen.",
                "Ruka hums the song all evening. She'd be furious if she knew whose favourite it is.");
            Bag(d2.transform, true, Bench, -90f);
            d2.plans = new[] { Plan(CharacterId.Ruka, w["Table"], false, w["Radio"],
                "This song... i-it's not bad. Don't look at me like that!", w["Sink"], w["StudyDesk"], w["GardenFlowers"], w["Table"], w["Sink"], w["HallMirror"]) };
            d2.steps = new[] { Step(d2, Item.Cassette, new Vector3(8.92f, 1.262f, 5.58f), Radio(d2.transform, radioAt), "Take Karuko's cassette",
                "Put the cassette in the radio", "Take Karuko's cassette from the big bookshelf in the study", "Put the cassette in the kitchen radio while Ruka isn't looking") };

            DaySetup d3 = Day(root, 3, "A Note From Nobody", 20f, 220f, 1.05f, warmAmbient, warm,
                "You wrote a note, signed by the school fashion club, praising Ruka's style.\nKaruko trusts strangers more than she trusts you with that name.\n\nTake the note from the study desk and slip it into Karuko's red bag by the front door.\nShe checks her bag often.",
                "Karuko reads the note twice. \"Maybe her jacket is a little cute,\" she admits.");
            Radio(d3.transform, radioAt);
            d3.plans = new[] { Plan(CharacterId.Karuko, w["Window"], false, w["Entry"],
                "A note? \"Ruka from class B has the best style in school.\" ...I suppose she does.", w["Entry"], w["StudyDesk"], w["Table"], w["Entry"], w["GardenTable"], w["Sink"]) };
            d3.steps = new[] { Step(d3, Item.Note, new Vector3(10.48f, 0.7605f, 3.86f), Bag(d3.transform, false, Bench, -90f), "Take the note",
                "Slip the note into Karuko's bag", "Take the note from the study desk, by the computer", "Slip the note into Karuko's red bag by the front door") };

            DaySetup d4 = Day(root, 4, "Two Boxes of Cake", 20f, 210f, 1.1f, crispAmbient, crisp,
                "Ruka can't resist a good bakery. Karuko's favourite cake comes from one.\nThe receipt is on the kitchen counter, right where Ruka likes to stand.\n\nLeave it on the garden table so she finds the bakery \"by accident\".",
                "Ruka buys two boxes. \"One extra. For... whoever. Shut up.\"");
            Bag(d4.transform, true, Bench, -90f);
            Radio(d4.transform, radioAt);
            d4.plans = new[] { Plan(CharacterId.Ruka, w["Sink"], false, w["GardenTable"],
                "A bakery receipt? This place looks amazing... I'm buying two boxes. TWO!", w["GardenTree"], w["Sink"], w["GardenTable"], w["Radio"], w["StudyShelf"], w["Sink"], w["Window"]) };
            d4.steps = new[] { Step(d4, Item.Receipt, new Vector3(2.6f, 0.8985f, 5.6f),
                Surface(d4.transform, new Vector3(9.35f, 0.62f, -1.95f), new Vector3(0.96f, 0.36f, 0.96f), new Vector3(9.42f, 0.7425f, -2.02f)), "Take the bakery receipt",
                "Leave the receipt on the garden table", "Take the bakery receipt from the kitchen counter", "Leave the receipt on the garden table while Ruka isn't looking") };

            // Separuh kedua Hari 5. Separuh pertama berlaku di sekolah (lihat HouseSceneBuilder.School.cs).
            DaySetup d5 = Day(root, 5, "Same Time, Same Place", 8f, 200f, 1.15f, new Color(0.58f, 0.50f, 0.53f), new Color(1f, 0.70f, 0.52f),
                "One card left, and Karuko is already waiting at home.\nShe is starting to connect things, and she no longer walks the same route.\n\nTake the red invitation from the bedroom desk and hide it in Karuko's red bag by the front door.",
                "Two girls read two cards in two different rooms, and both of them smile.");
            d5.part = 1;
            d5.bondBefore = 7f;
            Radio(d5.transform, radioAt);
            d5.plans = new[] { Plan(CharacterId.Karuko, w["Sink"], true, w["Entry"],
                "An invitation... for tomorrow? Darling, you're going to make me cry.", w["Window"], w["Table"], w["Sink"], w["StudyDesk"], w["Entry"], w["Desk"], w["GardenTable"]) };
            d5.steps = new[] { Step(d5, Item.CardRed, desk, Bag(d5.transform, false, Bench, -90f), "Take the red invitation", "Hide the card in Karuko's bag",
                "Take the red invitation from the bedroom desk", "Hide the red card in Karuko's red bag by the front door") };

            DaySetup[] days = { d1, d2, d3, d4, d5 };
            foreach (DaySetup d in days)
            {
                d.questions = DayContent.ForDay(d.dayNumber, d.part);
                d.gameObject.SetActive(false);
            }
            return days;
        }

        private static DaySetup Day(Transform root, int number, string title, float bond, float seconds, float scale,
            Color ambient, Color lamp, string intro, string complete)
        {
            DaySetup d = Group(root, "Day" + number).gameObject.AddComponent<DaySetup>();
            d.dayNumber = number;
            d.title = title;
            d.bondReward = bond;
            d.durationSeconds = seconds;
            d.suspicionScale = scale;
            d.ambient = ambient;
            d.lamp = lamp;
            d.intro = intro;
            d.completeText = complete;
            return d;
        }

        private static PartnerPlan Plan(CharacterId id, Waypoint start, bool random, Waypoint discover, string line, params Waypoint[] stops)
        {
            PartnerPlan p = new PartnerPlan();
            p.id = id;
            p.start = start;
            p.randomOrder = random;
            p.discoverPoint = discover;
            p.discoverLine = line;
            p.stops = stops;
            return p;
        }

        private static DayStep Step(DaySetup day, Item item, Vector3 from, Spot to,
            string takeText, string placeText, string findObjective, string placeObjective)
        {
            Transform pickup = Group(day.transform, "Pickup_" + item);
            pickup.position = from;
            pickup.rotation = Quaternion.Euler(0f, -20f, 0f);
            BoxCollider col = pickup.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.34f, 0.2f, 0.34f);
            col.center = new Vector3(0f, 0.07f, 0f);
            Transform visual = Group(pickup, "Visual");
            BuildItem(visual, item);
            EvidenceObject evidence = pickup.gameObject.AddComponent<EvidenceObject>();
            evidence.prompt = "[E] " + takeText;
            evidence.visual = visual.gameObject;
            SetGrip(evidence, item);
            Marked(pickup, false, visual, from + Vector3.up * 0.09f, new Vector3(0.20f, 0.06f, 0.20f));

            if (to.mouth > 0f)
            {
                float half = HalfLength(item);
                to.inside.localPosition = new Vector3(-0.03f, to.mouth - half - 0.018f, -0.035f);
                to.above.localPosition = new Vector3(-0.03f, to.mouth + half + 0.045f, -0.050f);
            }

            Transform zone = Group(day.transform, "Place_" + item);
            zone.position = to.zone;
            BoxCollider zoneCol = zone.gameObject.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = to.size;

            // Barang di tempat akhirnya. Dalam beg atau radio ia mengikut pintu, di atas meja ia berdiri sendiri.
            Transform placed = Group(to.flat ? zone : to.inside, "Placed");
            placed.SetPositionAndRotation(to.inside.position, to.inside.rotation);
            BuildItem(placed, item);
            if (to.song) AddSong(placed.gameObject, 1f, 0.5f);
            foreach (Transform reel in to.reels) reel.gameObject.AddComponent<Spinner>().whileActive = placed.gameObject;
            placed.gameObject.SetActive(false);

            SneakyTask task = zone.gameObject.AddComponent<SneakyTask>();
            task.prompt = "[Hold E] " + placeText;
            task.requiredHoldTime = to.hold;
            task.placedVisual = placed.gameObject;
            PlacingAnimation move = zone.gameObject.AddComponent<PlacingAnimation>();
            move.above = to.above;
            move.inside = to.inside;
            move.facePlayer = to.flat;
            move.dropIn = to.mouth > 0f;
            move.swivel = to.swivel;
            move.opener = to.opener;
            move.openEuler = to.openEuler;
            move.push = to.push;
            move.key = to.key;
            move.keyTravel = to.keyTravel;
            move.openSound = to.openSound;
            move.slideSound = to.slideSound;
            move.closeSound = to.closeSound;
            move.keySound = to.keySound;
            Vector3 top = to.flat ? to.inside.position + Vector3.up * 0.10f : to.zone + Vector3.up * 0.20f;
            Marked(zone, true, to.glow.Length > 0 ? to.glow[0] : null, top, to.flat ? new Vector3(0.24f, 0.08f, 0.24f) : new Vector3(to.size.x * 0.6f, 0.12f, to.size.z * 0.6f));

            DayStep step = new DayStep();
            step.item = evidence;
            step.task = task;
            step.findObjective = findObjective;
            step.placeObjective = placeObjective;
            return step;
        }

        private static void Marked(Transform target, bool wantsItem, Transform glow, Vector3 center, Vector3 size)
        {
            StepMarker m = target.gameObject.AddComponent<StepMarker>();
            m.wantsItem = wantsItem;
            if (glow != null) m.renderers = glow.GetComponentsInChildren<Renderer>(true);
            m.sparkle = Sparkle(target, center, size);
        }

        private static void AddSong(GameObject target, float spatial, float volume)
        {
            AudioSource source = target.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial;
            source.minDistance = 2f;
            source.maxDistance = 14f;
            target.AddComponent<SongPlayer>().volume = volume;
        }
    }
}
