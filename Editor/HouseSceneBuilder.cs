using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TwoHearts.EditorTools
{
    // Membina semua scene: rumah, bilik darjah, kafe, prolog, Special Mode dan pengakhiran. Berjalan sekali secara automatik jika scene belum wujud.
    // Menu: Two Hearts > Bina Semula Semua Scene (akan menggantikan scene sedia ada).
    [InitializeOnLoad]
    public static partial class HouseSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/DayScene_House.unity";
        private const string EndingPath = Root + "/Scenes/Ending_Marriage.unity";
        private const int IgnoreRaycastLayer = 2;

        private static Font _font;

        static HouseSceneBuilder()
        {
            EditorApplication.delayCall += AutoBuild;
        }

        private static void AutoBuild()
        {
            if (File.Exists(SchoolPath) || Application.isBatchMode) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoBuild;
                return;
            }
            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("[Pembina] Scene semasa belum disimpan. Simpan dahulu, kemudian guna menu Two Hearts > Bina Semula Semua Scene.");
                return;
            }
            Build();
        }

        [MenuItem("Two Hearts/Bina Semula Semua Scene")]
        private static void RebuildFromMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Pembina] Hentikan Play Mode dahulu."); return; }
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Two Hearts",
                "DayScene_House, DayScene_School, DayScene_Cafe, Ending_Marriage, Prologue dan Special_Date akan dibina semula. Semua perubahan manual dalam scene itu akan hilang.", "Bina semula", "Batal")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        private static void Build()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();

            LoadFonts();
            _propSource = null;
            BuildEndingScene();
            BuildPrologueScene();
            BuildSpecialScene();
            BuildPlayScene(PlayPlace.Cafe);
            BuildPlayScene(PlayPlace.School);
            BuildPlayScene(PlayPlace.House);
            OrderBuildSettings(ScenePath, SchoolPath, CafePath, EndingPath, ProloguePath, SpecialPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Pembina] Semua scene siap. Tekan Play untuk bermain.");
        }

        // Rumah (Hari 1 hingga 5), bilik darjah (separuh pertama Hari 5) dan kafe (Hari 6) berkongsi pemain, sistem dan antara muka yang sama.
        private static void BuildPlayScene(PlayPlace place)
        {
            bool cafe = place == PlayPlace.Cafe, school = place == PlayPlace.School, home = place == PlayPlace.House;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Light mainLamp;
            DaySetup[] days;
            Dictionary<string, Waypoint> points = null;
            if (cafe)
            {
                mainLamp = BuildCafeRoom();
                days = BuildCafeDay();
            }
            else if (school)
            {
                Transform lights;
                mainLamp = BuildSchoolRoom(out lights);
                points = BuildSchoolWaypoints();
                days = BuildSchoolDay(points);
            }
            else
            {
                Transform house = new GameObject("House").transform;
                BuildShell(house);
                mainLamp = BuildLights();
                BuildCloset(house);
                BuildFurniture(house);
                DressHouse(house);
                BuildEastWing();
                points = BuildWaypoints();
                days = BuildDays(points);
            }

            GameObject systems = new GameObject("GameSystems");
            SuspicionSystem suspicion = systems.AddComponent<SuspicionSystem>();
            DayCycleManager day = systems.AddComponent<DayCycleManager>();
            GameManager game = systems.AddComponent<GameManager>();
            AlibiSystem alibi = systems.AddComponent<AlibiSystem>();
            systems.AddComponent<AudioSource>().playOnAwake = false;
            HeartbeatAudio heart = systems.AddComponent<HeartbeatAudio>();

            // Pemain
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.layer = IgnoreRaycastLayer;
            player.transform.position = cafe ? new Vector3(5.1f, 0.05f, -2.6f) : school ? new Vector3(-5.6f, 0.05f, -1.15f) : new Vector3(-3.7f, 0.05f, -3.2f);
            if (!home) player.transform.rotation = Quaternion.Euler(0f, cafe ? -62f : 78f, 0f);
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.2f;
            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            PlayerInteraction interaction = player.AddComponent<PlayerInteraction>();

            GameObject camObject = new GameObject("PlayerCamera");
            camObject.tag = "MainCamera";
            camObject.transform.SetParent(player.transform, false);
            camObject.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            Camera cam = camObject.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
            camObject.AddComponent<AudioListener>();

            PartnerStealthAI karuko = HasModel("Karuko") ? BuildFromModel("Karuko", CharacterId.Karuko, KarukoMaterials) : BuildKaruko();
            PartnerStealthAI ruka = HasModel("Ruka") ? BuildFromModel("Ruka", CharacterId.Ruka, RukaMaterials) : BuildRuka();
            SetRukaPersonality(ruka);
            PartnerStealthAI[] partners = { karuko, ruka };

            day.days = days;
            day.partners = partners;
            day.mainLamp = mainLamp;
            // Jumlah ganjaran hari-hari sebelumnya yang dimainkan di rumah.
            day.bondFromOtherScenes = cafe ? 85f : school ? 70f : 0f;
            suspicion.dayCycle = day;

            game.suspicionSystem = suspicion;
            game.dayCycle = day;
            game.alibiSystem = alibi;

            alibi.gameManager = game;
            alibi.suspicionSystem = suspicion;
            alibi.dayCycle = day;
            alibi.playerInteraction = interaction;
            alibi.fallbackQuestions = DayContent.Fallback();
            alibi.finaleQuestions = DayContent.Finale();

            GameAudio audio = BuildAudio(systems);
            audio.gameManager = game;
            audio.suspicionSystem = suspicion;
            audio.dayCycle = day;
            audio.alibiSystem = alibi;
            if (school) audio.tileAreas = new[] { new Rect(-7f, -2.4f, 14f, 2.4f) };
            if (home)
            {
                audio.tileAreas = new[] { new Rect(0f, 2f, 5f, 4f) };
                audio.grassAreas = new[] { new Rect(7f, -5.5f, 7f, 7f) };
            }
            player.AddComponent<PlayerFootsteps>().controller = fpc;

            heart.gameManager = game;
            heart.suspicionSystem = suspicion;

            fpc.gameManager = game;
            fpc.playerCamera = camObject.transform;

            interaction.gameManager = game;
            interaction.controller = fpc;
            interaction.playerCamera = cam;
            interaction.dayCycle = day;
            BuildHand(camObject.transform, fpc, interaction, game);

            foreach (PartnerStealthAI ai in partners)
            {
                ai.gameManager = game;
                ai.suspicionSystem = suspicion;
                ai.player = fpc;
                if (!cafe) ai.bedroomPoint = points[school ? "MyDesk" : "Desk"];
                ai.detector.gameManager = game;
                ai.detector.suspicionSystem = suspicion;
                ai.detector.playerInteraction = interaction;
                ai.detector.playerCamera = camObject.transform;
                CharacterVisual visual = ai.GetComponentInChildren<CharacterVisual>();
                if (visual != null)
                {
                    visual.suspicionSystem = suspicion;
                    visual.alibiSystem = alibi;
                    visual.gameManager = game;
                }
                ai.gameObject.SetActive(false);
            }

            if (!cafe) foreach (PartnerStealthAI ai in partners) AddActivities(ai, school);
            if (home) BuildLivingDetails(day);
            if (school) BuildSchoolDetails(day);
            if (cafe) BuildCafeDirector(game, suspicion, interaction, fpc, karuko, ruka);
            AddGlow(cam).suspicionSystem = suspicion;
            BuildPortraits();
            if (!cafe)
            {
                ReactionShot shot = systems.AddComponent<ReactionShot>();
                shot.gameManager = game;
                shot.dayCycle = day;
                shot.cam = cam;
            }
            BuildHud(game, suspicion, day, alibi, interaction, cam, cafe ? new Rect(-6.6f, -5.1f, 13.2f, 11.2f) : school ? new Rect(-7.2f, -2.7f, 14.4f, 10.0f) : new Rect(-5.4f, -5.7f, 19f, 12.1f));

            MergeShadows(place.ToString(), "HouseModel", "HouseEastModel", "HouseYardModel", "CafeModel", "ClassroomModel", "LivingDetails");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, cafe ? CafePath : school ? SchoolPath : ScenePath);
        }

        // DayScene_House mengandungi menu utama, jadi ia mesti berada paling atas dalam Build Settings.
        // Scene lain yang ditambah sendiri oleh pengguna dikekalkan di bawah.
        private static void OrderBuildSettings(params string[] paths)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (string p in paths) scenes.Add(new EditorBuildSettingsScene(p, true));
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) if (System.Array.IndexOf(paths, s.path) < 0) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- Rumah ----------

        private static void BuildShell(Transform p)
        {
            Material wall = Mat("Wall", 0.86f, 0.80f, 0.72f);
            Material floor = Mat("Floor", 0.50f, 0.35f, 0.24f);
            Material tile = Mat("KitchenFloor", 0.62f, 0.64f, 0.66f);
            Material trim = Mat("Trim", 0.36f, 0.24f, 0.17f);
            Material glass = Mat("WindowGlow", 0.75f, 0.88f, 1f, 0.9f);

            Box(p, "Floor_Living", floor, 0f, -0.05f, -1f, 10f, 0.1f, 6f);
            Box(p, "Floor_Bedroom", floor, -2.5f, -0.05f, 4f, 5f, 0.1f, 4f);
            Box(p, "Floor_Kitchen", tile, 2.5f, -0.05f, 4f, 5f, 0.1f, 4f);
            Box(p, "Ceiling", wall, 0f, 2.85f, 1f, 10.2f, 0.1f, 10.2f);

            Box(p, "Wall_South", wall, 0f, 1.4f, -4.05f, 10.2f, 2.8f, 0.1f);
            Box(p, "Wall_North", wall, 0f, 1.4f, 6.05f, 10.2f, 2.8f, 0.1f);
            Box(p, "Wall_West", wall, -5.05f, 1.4f, 1f, 0.1f, 2.8f, 10f);
            // Dinding timur berada dalam EastWing kerana ia mempunyai dua pintu ke lorong.

            // Dinding tengah: pintu bilik tidur (x -3.1 hingga -1.9), laluan dapur (x 1.5 hingga 3.5).
            Box(p, "Wall_Mid_A", wall, -4.05f, 1.4f, 2f, 1.9f, 2.8f, 0.1f);
            Box(p, "Wall_Mid_B", wall, -0.2f, 1.4f, 2f, 3.4f, 2.8f, 0.1f);
            Box(p, "Wall_Mid_C", wall, 4.25f, 1.4f, 2f, 1.5f, 2.8f, 0.1f);
            Box(p, "DoorTop_Bedroom", trim, -2.5f, 2.45f, 2f, 1.2f, 0.7f, 0.12f);
            Box(p, "DoorTop_Kitchen", trim, 2.5f, 2.55f, 2f, 2f, 0.5f, 0.12f);

            // Dinding antara bilik tidur dan dapur, pintu pada z 4.4 hingga 5.4.
            Box(p, "Wall_Divider_A", wall, 0f, 1.4f, 3.2f, 0.1f, 2.8f, 2.4f);
            Box(p, "Wall_Divider_B", wall, 0f, 1.4f, 5.7f, 0.1f, 2.8f, 0.6f);
            Box(p, "DoorTop_Divider", trim, 0f, 2.45f, 4.9f, 0.12f, 0.7f, 1f);

            Box(p, "Window_Living", glass, -4.98f, 1.5f, 0f, 0.04f, 1.2f, 1.6f);
            Box(p, "Window_Kitchen", glass, 3f, 1.7f, 5.98f, 1.4f, 0.9f, 0.04f);
            Box(p, "FrontDoor", trim, -3.7f, 1.05f, -3.98f, 1f, 2.1f, 0.06f);
        }

        private static Light BuildLights()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.66f, 0.60f, 0.60f);

            Transform p = new GameObject("Lights").transform;
            Light main = PointLight(p, "Light_Living", 0f, 2.4f, -1f, new Color(1f, 0.82f, 0.64f), 1.6f, 10f);
            PointLight(p, "Light_Bedroom", -2.5f, 2.4f, 4f, new Color(1f, 0.72f, 0.70f), 1.45f, 7.5f);
            PointLight(p, "Light_Kitchen", 2.5f, 2.4f, 4f, new Color(0.88f, 0.94f, 1f), 1.4f, 7.5f);
            return main;
        }

        private static Light PointLight(Transform p, string name, float x, float y, float z, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = new Vector3(x, y, z);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.Soft;
            return l;
        }

        private static void BuildCloset(Transform p)
        {
            Transform c = Group(p, "Closet");
            Material wood = Mat("ClosetWood", 0.42f, 0.28f, 0.20f);
            Material trim = Mat("Trim", 0.36f, 0.24f, 0.17f);
            Box(c, "Body", wood, -0.45f, 1.1f, 2.75f, 0.75f, 2.2f, 1.1f);
            Box(c, "Split", trim, -0.835f, 1.1f, 2.75f, 0.02f, 2.1f, 0.03f);
            Box(c, "HandleA", trim, -0.85f, 1.1f, 2.65f, 0.05f, 0.25f, 0.03f);
            Box(c, "HandleB", trim, -0.85f, 1.1f, 2.85f, 0.05f, 0.25f, 0.03f);

            HidingSpot spot = c.gameObject.AddComponent<HidingSpot>();
            spot.prompt = "[E] Hide in the closet";
            // Betul-betul di sebalik pintu, supaya pemain nampak bilik melalui celah pintu.
            spot.hideAnchor = Marker(c, "HideAnchor", -0.92f, 0.02f, 2.75f, -90f);
            spot.exitAnchor = Marker(c, "ExitAnchor", -1.3f, 0.05f, 2.75f, -90f);
        }

        private static void BuildFurniture(Transform p)
        {
            Material wood = Mat("Wood", 0.55f, 0.38f, 0.26f);
            Material dark = Mat("DarkWood", 0.30f, 0.21f, 0.17f);
            Material sofaMat = Mat("Sofa", 0.45f, 0.20f, 0.25f);
            Material white = Mat("White", 0.90f, 0.90f, 0.88f);
            Material rug = Mat("Rug", 0.62f, 0.45f, 0.42f);
            Material plant = Mat("Plant", 0.25f, 0.45f, 0.26f);

            // Ruang tamu
            Box(p, "Rug", rug, 0f, 0.006f, -1f, 3.4f, 0.012f, 2.4f, false);
            Transform table = Group(p, "CoffeeTable");
            Box(table, "Top", wood, 0f, 0.42f, -1f, 1.4f, 0.06f, 0.8f);
            Box(table, "Base", dark, 0f, 0.2f, -1f, 1.1f, 0.4f, 0.5f);
            Transform sofa = Group(p, "Sofa_BlindSpot");
            Box(sofa, "Seat", sofaMat, 0f, 0.22f, -2.3f, 2.4f, 0.44f, 0.8f);
            Box(sofa, "Back", sofaMat, 0f, 0.55f, -2.8f, 2.4f, 1.1f, 0.25f);
            Box(sofa, "ArmL", sofaMat, -1.3f, 0.33f, -2.4f, 0.22f, 0.66f, 1.05f);
            Box(sofa, "ArmR", sofaMat, 1.3f, 0.33f, -2.4f, 0.22f, 0.66f, 1.05f);

            Box(p, "ShoeRack_Tall", dark, -2.2f, 0.95f, -3.4f, 0.4f, 1.9f, 1.1f);
            Box(p, "Bookshelf", dark, 4.78f, 1f, -1f, 0.4f, 2f, 1.5f);
            Box(p, "PlantPot", white, 4.55f, 0.2f, -3.6f, 0.4f, 0.4f, 0.4f);
            Box(p, "PlantLeaves", plant, 4.55f, 0.75f, -3.6f, 0.5f, 0.7f, 0.5f);

            // Dapur
            Box(p, "KitchenCounter", white, 2.95f, 0.45f, 5.7f, 3.9f, 0.9f, 0.6f);
            Box(p, "Sink", Mat("Metal", 0.55f, 0.58f, 0.62f), 3.8f, 0.91f, 5.7f, 0.7f, 0.04f, 0.4f, false);
            Box(p, "Fridge", white, 4.6f, 1f, 3.1f, 0.7f, 2f, 0.7f);

            // Bilik tidur
            Box(p, "Bed", white, -4.2f, 0.28f, 4.9f, 1.4f, 0.56f, 2f);
            Box(p, "Pillow", rug, -4.2f, 0.62f, 5.6f, 0.9f, 0.14f, 0.4f, false);
            Box(p, "StudyDesk", wood, -2.2f, 0.375f, 5.68f, 1.4f, 0.75f, 0.6f);
            Box(p, "Books", sofaMat, -2.65f, 0.86f, 5.75f, 0.3f, 0.22f, 0.25f);

            // Bangku di pintu masuk. Beg gadis yang datang hari itu diletakkan oleh BuildDays.
            Box(p, "Bench", wood, -4.72f, 0.2f, -2.5f, 0.45f, 0.4f, 1.5f);
            Box(p, "ShelfLedge", wood, 4.5f, 1.1f, -1f, 0.18f, 0.04f, 0.6f);
        }

        private static Dictionary<string, Waypoint> BuildWaypoints()
        {
            Transform p = new GameObject("Waypoints").transform;
            Dictionary<string, Waypoint> w = new Dictionary<string, Waypoint>();

            // nama, x, z, arah semasa berhenti, tempoh berhenti
            Point(p, w, "Window", -4.5f, 0f, -90f, 7f);
            Point(p, w, "LivingWest", -2.5f, 0.8f, 180f, 0f);
            Point(p, w, "Table", 0f, 0.02f, 180f, 5f);
            Point(p, w, "LivingEast", 2.5f, 0.8f, 180f, 0f);
            Point(p, w, "East", 3.6f, -1f, 180f, 0f);
            Point(p, w, "Shelf", 3.6f, -3.1f, -90f, 6f);
            Point(p, w, "Kitchen", 2.5f, 3.2f, 0f, 0f);
            Point(p, w, "Sink", 3.8f, 5.19f, 0f, 9f);
            Point(p, w, "KitchenDoor", 1f, 4.9f, -90f, 0f);
            Point(p, w, "BedroomEast", -1f, 4.9f, -90f, 0f);
            Point(p, w, "Desk", -2.2f, 4.98f, 0f, 5f);
            Point(p, w, "BedroomDoor", -2.5f, 3f, 180f, 0f);

            Point(p, w, "TableSide", -1.3f, -0.55f, 110f, 4.5f);
            Point(p, w, "Entry", -3.6f, -1.2f, 215f, 4f);
            Point(p, w, "Radio", 1.65f, 5.02f, 0f, 4.5f);

            Link(w, "Window", "LivingWest");
            Link(w, "Window", "Entry");
            Link(w, "LivingWest", "Entry");
            Link(w, "LivingWest", "TableSide");
            Link(w, "Kitchen", "Radio");
            Link(w, "Radio", "Sink");
            Link(w, "Radio", "KitchenDoor");
            Link(w, "LivingWest", "Table");
            Link(w, "Table", "LivingEast");
            Link(w, "LivingEast", "East");
            Link(w, "East", "Shelf");
            Link(w, "LivingEast", "Kitchen");
            Link(w, "Kitchen", "Sink");
            Link(w, "Kitchen", "KitchenDoor");
            Link(w, "KitchenDoor", "BedroomEast");
            Link(w, "BedroomEast", "Desk");
            Link(w, "Desk", "BedroomDoor");
            Link(w, "BedroomDoor", "LivingWest");
            AddEastWaypoints(p, w);
            return w;
        }

        private static void Point(Transform p, Dictionary<string, Waypoint> all, string name, float x, float z, float yaw, float pause)
        {
            Waypoint w = Marker(p, name, x, 0f, z, yaw).gameObject.AddComponent<Waypoint>();
            w.faceYaw = yaw;
            w.pauseSeconds = pause;
            all[name] = w;
        }

        private static void Link(Dictionary<string, Waypoint> all, string a, string b)
        {
            ArrayUtility.Add(ref all[a].neighbours, all[b]);
            ArrayUtility.Add(ref all[b].neighbours, all[a]);
        }

        // ---------- Blok UI asas ----------

        private static RectTransform Rect(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform r, Vector2 anchor, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.sizeDelta = size;
            r.anchoredPosition = position;
        }

        private static Image Panel(RectTransform parent, string name, Color color)
        {
            Image img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // ---------- Pembantu ----------

        private static Transform Group(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Transform Marker(Transform parent, string name, float x, float y, float z, float yaw)
        {
            Transform t = Group(parent, name);
            t.position = new Vector3(x, y, z);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        private static void Box(Transform parent, string name, Material mat, float x, float y, float z, float sx, float sy, float sz, bool solid = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(sx, sy, sz);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static Renderer LocalPart(Transform parent, PrimitiveType type, string name, Material mat, Vector3 pos, Vector3 scale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return r;
        }

        private static Material Mat(string name, float r, float g, float b, float glow = 0f)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;

            m = new Material(Shader.Find("Standard"));
            m.color = new Color(r, g, b);
            m.SetFloat("_Glossiness", 0.15f);
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(r, g, b) * glow);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
