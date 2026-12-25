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
    // Dua scene baharu: Prologue (pembuka Story Mode) dan Special_Date (temu janji musim sejuk).
    public static partial class HouseSceneBuilder
    {
        private const string ProloguePath = Root + "/Scenes/Prologue.unity";
        private const string SpecialPath = Root + "/Scenes/Special_Date.unity";
        private const string SchoolFolder = Root + "/Environment/School";
        private const string TownFolder = Root + "/Environment/Town";
        private static readonly Color Dusk = new Color(0.10f, 0.05f, 0.12f);
        private static readonly Color Pink = new Color(0.93f, 0.42f, 0.55f);

        private static readonly string[][] KarukoWinterMaterials =
        {
            new[] { "Skin", "#FDE3D3", "", "#D9A79C" }, new[] { "Face", "#FFFFFF", "karuko_base", "#EFD3CB" }, new[] { "Hair", "#FFFFFF", "karuko_hair", "#9A94A6" },
            new[] { "Coat", "#A32A40", "", "#94789C" }, new[] { "Lining", "#4A1420", "", "#94789C" }, new[] { "Trim", "#E3BC70", "", "#B08C94" },
            new[] { "Scarf", "#FBF3EA", "winter_knit", "#B9B2CE" }, new[] { "Gloves", "#36313C", "", "#A39DAE" }, new[] { "Boots", "#352B33", "", "#A39DAE" },
            new[] { "Sole", "#17131A", "", "#9C889A" }, new[] { "Legwear", "#343039", "", "#A39DAE" }, new[] { "Earring", "#E8C069", "", "#B08C94" }, new[] { "Beret", "#36313C", "", "#A39DAE" }
        };

        private static readonly string[][] RukaWinterMaterials =
        {
            new[] { "Skin", "#FDE3D3", "", "#D9A79C" }, new[] { "Face", "#FFFFFF", "ruka_base", "#EFD3CB" }, new[] { "Hair", "#FFFFFF", "ruka_hair", "#A08C98" },
            new[] { "Coat", "#D9AA76", "", "#A98CA0" }, new[] { "Lining", "#6E4F34", "", "#A98CA0" }, new[] { "Trim", "#5A3A26", "", "#9C889A" },
            new[] { "Scarf", "#4C84DC", "winter_knit", "#8F90BE" }, new[] { "Gloves", "#F6F6FA", "", "#B3AFCB" }, new[] { "Boots", "#7A4E38", "", "#9C889A" },
            new[] { "Sole", "#33211A", "", "#9C889A" }, new[] { "Legwear", "#3D5180", "", "#9FA0BE" }, new[] { "Earring", "#E8C069", "", "#B08C94" },
            new[] { "Band", "#2A5294", "", "#8F90BE" }, new[] { "Fur", "#FFFCF8", "", "#C3BDD4" }
        };

        // ---------- Dikongsi ----------

        private static Actor BuildActor(string model, CharacterId id, string[][] materials, float scale, string steps)
        {
            GameObject root = new GameObject(id.ToString());
            GameObject body = PlaceGirl(root.transform, model, materials);
            Actor a = root.AddComponent<Actor>();
            a.id = id;
            a.stepSound = steps;
            AddRig(body, id, out a.body, out a.face, out a.emote);
            // Selepas AddRig supaya kedudukan rehat tulang diukur pada saiz sebenar.
            root.transform.localScale = Vector3.one * scale;
            return a;
        }

        private static Camera StoryCamera(string name, Color back, float far)
        {
            GameObject go = new GameObject(name);
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = far;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = back;
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static Light Sun(Color color, float intensity, Vector3 angles)
        {
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = color;
            sun.intensity = intensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.45f;
            sun.transform.rotation = Quaternion.Euler(angles);
            return sun;
        }

        private static CanvasGroup Fading(Component c)
        {
            CanvasGroup g = c.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = g.interactable = false;
            return g;
        }

        private static void BuildEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static StoryHud BuildStoryHud(RectTransform root)
        {
            StoryHud s = root.gameObject.AddComponent<StoryHud>();
            Image top = Panel(root, "BarTop", new Color(0.04f, 0.02f, 0.05f));
            Image bottom = Panel(root, "BarBottom", new Color(0.04f, 0.02f, 0.05f));
            foreach (Image bar in new[] { top, bottom })
            {
                bool up = bar == top;
                RectTransform r = bar.rectTransform;
                r.anchorMin = new Vector2(0f, up ? 1f : 0f);
                r.anchorMax = new Vector2(1f, up ? 1f : 0f);
                r.pivot = new Vector2(0.5f, up ? 1f : 0f);
                r.sizeDelta = new Vector2(0f, 104f);
            }
            s.barTop = top.rectTransform;
            s.barBottom = bottom.rectTransform;

            RectTransform line = Rect(root, "Line");
            Place(line, BC, new Vector2(0f, 60f), new Vector2(1240f, 170f));
            s.lineBox = Fading(line);
            Round(line, "Back", new Color(Dusk.r, Dusk.g, Dusk.b, 0.80f), MC, Vector2.zero, new Vector2(1240f, 156f));
            s.nameBack = Round(line, "NameBack", Crimson, TL, new Vector2(40f, 22f), new Vector2(190f, 54f));
            s.nameText = Txt(s.nameBack.rectTransform, "Name", _bold, 28, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(180f, 44f), "Karuko");
            s.lineText = Txt(line, "Text", _font, 33, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, -8f), new Vector2(1140f, 110f));
            s.hint = Txt(root, "Hint", _bold, 20, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleRight, BR, new Vector2(-36f, 24f), new Vector2(700f, 30f));
            return s;
        }

        // Tajuk dan pudar dibina terakhir supaya berada di atas segala-galanya.
        private static void FinishStoryHud(StoryHud s, RectTransform root)
        {
            s.fade = Panel(root, "Fade", Color.black);
            Stretch(s.fade.rectTransform);
            // Sari kata kekal kelihatan di atas skrin hitam.
            s.lineBox.transform.SetAsLastSibling();
            RectTransform title = Rect(root, "TitleCard");
            Place(title, MC, new Vector2(0f, 60f), new Vector2(1500f, 260f));
            s.titleGroup = Fading(title);
            // Bayang lembut supaya tajuk mudah dibaca di atas lampu dan salji.
            Image titleShade = Img(title, "Shade", Spr("soft"), new Color(0.05f, 0.03f, 0.09f, 0.62f), TC, new Vector2(0f, 130f), new Vector2(1500f, 440f));
            titleShade.preserveAspect = false;
            s.titleBig = Txt(title, "Big", _display, 104, Cream, TextAnchor.MiddleCenter, TC, new Vector2(0f, 0f), new Vector2(1500f, 130f), "Six days");
            s.titleSmall = Txt(title, "Small", _font, 36, new Color(1f, 0.90f, 0.90f), TextAnchor.MiddleCenter, TC, new Vector2(0f, -146f), new Vector2(1500f, 50f), "");
            foreach (Text t in new[] { s.titleBig, s.titleSmall })
            {
                Shadow shadow = t.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.05f, 0.02f, 0.08f, 0.8f);
                shadow.effectDistance = new Vector2(3f, -3f);
            }
        }

        // ---------- Prologue ----------

        private static void BuildPrologueScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.80f, 0.76f, 0.76f);
            Light sun = Sun(new Color(1f, 0.95f, 0.86f), 1.0f, new Vector3(38f, 24f, 0f));
            PlaceModel(SchoolFolder, "School", SchoolFolder, "SchoolModel");

            Camera cam = StoryCamera("StoryCamera", new Color(0.62f, 0.82f, 0.95f), 220f);
            AddGlow(cam).glow = 0.16f;
            Actor karuko = BuildActor("Karuko", CharacterId.Karuko, KarukoMaterials, 1f, "step_tile_");
            Actor ruka = BuildActor("Ruka", CharacterId.Ruka, RukaMaterials, 1f, "step_tile_");
            BuildAudio(new GameObject("Audio")).endingMusic = null;

            RectTransform root = NewCanvas("StoryCanvas");
            StoryHud hud = BuildStoryHud(root);
            RectTransform book = Card(root, "Notebook", MC, new Vector2(0f, 24f), new Vector2(980f, 800f)).rectTransform;
            Txt(book, "Title", _display, 62, Crimson, TextAnchor.MiddleCenter, TC, new Vector2(0f, -56f), new Vector2(860f, 80f), "The plan");
            Img(book, "HeartL", Spr("heart"), Crimson, TC, new Vector2(-230f, -72f), new Vector2(48f, 48f));
            Img(book, "HeartR", Spr("heart"), Steel, TC, new Vector2(230f, -72f), new Vector2(48f, 48f));
            for (int i = 0; i < 8; i++)
            {
                Image rule = Panel(book, "Rule", new Color(0.80f, 0.68f, 0.70f, 0.55f));
                Place(rule.rectTransform, TC, new Vector2(0f, -228f - i * 62f), new Vector2(800f, 2f));
            }
            Text list = Txt(book, "List", _bold, 36, Ink, TextAnchor.UpperLeft, TL, new Vector2(110f, -178f), new Vector2(780f, 540f));
            list.lineSpacing = 1.26f;

            PrologueDirector d = root.gameObject.AddComponent<PrologueDirector>();
            d.notebook = Fading(book);
            d.notebookBody = list;
            FinishStoryHud(hud, root);
            d.hud = hud;
            d.cam = cam;
            d.sun = sun;
            d.karuko = karuko;
            d.ruka = ruka;
            d.schoolMusic = Music("ruka");
            d.roofMusic = Music("wheel");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ProloguePath);
        }

        // ---------- Special Mode ----------

        private static void BuildSpecialScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.58f, 0.76f);

            // Bandar kecil
            GameObject town = new GameObject("Town");
            PlaceModel(TownFolder, "Town", TownFolder, "TownModel").transform.SetParent(town.transform, true);
            Light moon = Sun(new Color(0.62f, 0.68f, 1f), 0.42f, new Vector3(46f, -34f, 0f));
            Transform lights = Group(town.transform, "Lights");
            Color warm = new Color(1f, 0.80f, 0.54f);
            Lamp(lights, "Tree", 0f, 3.2f, 1.2f, warm, 1.5f, 11f);
            Lamp(lights, "PlazaA", -6.5f, 2.6f, -5f, warm, 1.1f, 9f);
            Lamp(lights, "PlazaB", 6.5f, 2.6f, -5f, warm, 1.1f, 9f);
            Lamp(lights, "StreetA", 0f, 3.4f, 12f, warm, 1.3f, 9f);
            Lamp(lights, "StreetB", -1.6f, 2.6f, 18f, warm, 1.4f, 9f);
            Lamp(lights, "StreetC", 1.2f, 2.8f, 25f, new Color(1f, 0.72f, 0.72f), 1.5f, 9f);
            Lamp(lights, "StreetD", -1.6f, 2.6f, 32f, warm, 1.4f, 9f);
            Lamp(lights, "Gate", 0f, 3.2f, 40.5f, new Color(1f, 0.70f, 0.60f), 1.4f, 10f);

            // Kejiranan tempat dia tinggal. Ia mempunyai langitnya sendiri, jadi taman musim sejuk tidak kelihatan dari sini.
            GameObject street = new GameObject("Street");
            PlaceModel(TownFolder, "Street", TownFolder, "StreetModel").transform.SetParent(street.transform, true);
            Transform home = Group(street.transform, "Lights");
            Lamp(home, "Door", 60f, 2.3f, 4.1f, warm, 1.5f, 7f);
            Lamp(home, "Gate", 60.6f, 2.2f, 0.4f, warm, 0.8f, 5f);
            foreach (float x in new[] { -25f, -7.3f, 10.4f, 28f }) Lamp(home, "StreetLamp", 60f + x, 4.5f, -2.5f, new Color(1f, 0.86f, 0.66f), 1.5f, 10f);

            BuildFerrisWheel(town.transform, new Vector3(0f, 16.6f, 59f), 0f, 1f, 2.4f, null);

            // Bandar dari atas, dan kabin tempat duduk
            GameObject city = new GameObject("City");
            city.transform.position = new Vector3(500f, 0f, 0f);
            GameObject cityModel = PlaceModel(TownFolder, "City", TownFolder, "CityModel");
            cityModel.transform.SetParent(city.transform, false);
            Transform cabin = Marker(null, "Cabin", 500f, 2.5f, 0f, 0f);
            cabin.SetParent(city.transform, true);
            GameObject gondola = PlaceModel(TownFolder, "Gondola", TownFolder, "GondolaModel");
            gondola.transform.SetParent(cabin, false);
            Transform cover = null;
            foreach (Transform t in gondola.GetComponentsInChildren<Transform>()) if (t.name == "Blanket") cover = t;
            Transform blanket = Group(cabin, "BlanketPivot");
            // Gerakkan selimut melalui induknya supaya paksi asal model tidak terganggu.
            PrefabUtility.UnpackPrefabInstance(gondola, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            cover.SetParent(blanket, true);
            Lamp(cabin, "CabinLight", 500f, 4.35f, 0.1f, new Color(1f, 0.84f, 0.66f), 1.35f, 4.5f);
            // Roda yang sama dilihat dari dalam: kabin pemain benar-benar bergerak mengikut bulatannya.
            // Diputar supaya kabin naik di sebelah hadapan, jadi pemandangan bandar tidak terlindung.
            FerrisWheel ride = BuildFerrisWheel(city.transform, new Vector3(500f, 21.6f, 0f), -90f, 1.3f, 0f, cabin);

            // Pemain
            GameObject body = new GameObject("DatePlayer");
            Camera cam = StoryCamera("DateCamera", new Color(0.043f, 0.063f, 0.188f), 420f);
            cam.transform.SetParent(body.transform, false);
            AddGlow(cam).glow = 0.42f;
            ScreenGlow grade = cam.GetComponent<ScreenGlow>();
            grade.tint = new Color(1f, 0.96f, 0.96f, 0.5f);
            grade.edges = 0.34f;
            DatePlayer player = body.AddComponent<DatePlayer>();
            player.cam = cam;
            player.areas = new[] { new Rect(-11.6f, -13.6f, 23.2f, 21.6f) };
            player.blockers = new[] { new Vector3(0f, 5f, 3.0f), new Vector3(-5.5f, -6f, 0.4f), new Vector3(5.5f, -6f, 0.4f), new Vector3(-6.5f, 3f, 0.4f), new Vector3(6.5f, 3f, 0.4f), new Vector3(-4.2f, -1.5f, 1.0f), new Vector3(4.2f, -1.5f, 1.0f) };

            HandClasp[] clasps = new HandClasp[2];
            for (int i = 0; i < 2; i++)
            {
                // Model diletakkan di bawah induk kosong supaya paksi asalnya kekal.
                string clasp = i == 0 ? "ClaspKaruko" : "ClaspRuka";
                Transform root2 = Group(body.transform, clasp);
                GameObject parts = PlaceModel(TownFolder, clasp, TownFolder, "Model");
                parts.transform.SetParent(root2, false);
                PrefabUtility.UnpackPrefabInstance(parts, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                HandClasp c = clasps[i] = root2.gameObject.AddComponent<HandClasp>();
                c.mine = Skinned(parts.transform.Find("Mine").gameObject, 1);
                c.mine.updateWhenOffscreen = true;
                c.hers = parts.transform.Find("Hers").gameObject;
                c.cuff = Group(root2, "HerCuffHolder");
                parts.transform.Find("HerCuff").SetParent(c.cuff, false);
            }
            GameObject cup = new GameObject("Cup");
            PlaceModel(TownFolder, "Cup", TownFolder, "Model").transform.SetParent(cup.transform, false);

            Actor karuko = BuildActor("KarukoWinter", CharacterId.Karuko, KarukoWinterMaterials, 1.05f, "step_snow_");
            // Kot Karuko panjang: langkahnya dipendekkan supaya butnya tidak menembusi kain.
            karuko.body.strideLength = 0.86f;
            Actor ruka = BuildActor("RukaWinter", CharacterId.Ruka, RukaWinterMaterials, 1.05f, "step_snow_");
            GameObject snow = BuildSnow(cam.transform);
            BuildAudio(new GameObject("Audio")).endingMusic = null;

            RectTransform root = NewCanvas("DateCanvas");
            StoryHud story = BuildStoryHud(root);
            DateHud hud = BuildDateHud(root);
            FinishStoryHud(story, root);
            UiBurst burst = Rect(root, "Burst").gameObject.AddComponent<UiBurst>();
            Stretch((RectTransform)burst.transform);
            burst.sprite = Spr("heart");
            BuildEventSystem();

            DateDirector d = root.gameObject.AddComponent<DateDirector>();
            d.story = story;
            d.hud = hud;
            d.player = player;
            d.karuko = karuko;
            d.ruka = ruka;
            d.claspKaruko = clasps[0];
            d.claspRuka = clasps[1];
            d.cup = cup;
            d.dateMusic = Music("date");
            d.wheelMusic = Music("wheel");
            d.endMusic = Music("ending");
            d.town = town;
            d.city = city;
            d.street = street;
            d.cabin = cabin;
            d.ride = ride;
            d.blanket = blanket;
            d.snow = snow;
            moon.transform.SetParent(null);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SpecialPath);
        }

        private static FerrisWheel BuildFerrisWheel(Transform parent, Vector3 centre, float yaw, float scale, float speed, Transform rider)
        {
            Transform whole = Group(parent, "FerrisWheel");
            whole.position = centre;
            whole.rotation = Quaternion.Euler(0f, yaw, 0f);
            whole.localScale = Vector3.one * scale;
            PlaceModel(TownFolder, "WheelBase", TownFolder, "Base").transform.SetParent(whole, false);

            Transform pivot = Group(whole, "Turning");
            PlaceModel(TownFolder, "Wheel", TownFolder, "WheelModel").transform.SetParent(pivot, false);
            FerrisWheel turn = pivot.gameObject.AddComponent<FerrisWheel>();
            turn.radius = 13f * scale;
            turn.degreesPerSecond = speed;
            turn.angle = -90f;
            turn.rider = rider;
            turn.cabins = new Transform[12];
            // Satu model setiap warna, kemudian disalin.
            GameObject[] first = new GameObject[2];
            for (int i = rider != null ? 1 : 0; i < turn.cabins.Length; i++)
            {
                Transform hang = Group(whole, "Cabin" + i);
                int kind = i % 2;
                GameObject c = first[kind] == null ? first[kind] = PlaceModel(TownFolder, kind == 0 ? "Cabin" : "CabinBlue", TownFolder, "Model") : Object.Instantiate(first[kind]);
                c.name = "Model";
                c.transform.SetParent(hang, false);
                turn.cabins[i] = hang;
            }
            // Susun kabin supaya roda juga kelihatan betul di dalam editor.
            turn.SetAngle(-90f);
            return turn;
        }

        private static void Lamp(Transform p, string name, float x, float y, float z, Color color, float intensity, float range)
        {
            Light l = PointLight(p, name, x, y, z, color, intensity, range);
            l.shadows = LightShadows.None;
            // Piksel untuk semua, supaya wajah tidak bertukar warna secara tiba-tiba.
            l.renderMode = LightRenderMode.ForcePixel;
        }

        private static GameObject BuildSnow(Transform around)
        {
            string path = Root + "/Materials/Snow.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Sprites/Default"));
                m.mainTexture = Spr("soft").texture;
                AssetDatabase.CreateAsset(m, path);
            }
            GameObject go = new GameObject("Snow");
            go.AddComponent<FollowPoint>().target = around;
            go.GetComponent<FollowPoint>().offset = new Vector3(0f, 6.5f, 0f);
            ParticleSystem p = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = p.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.95f), new Color(0.85f, 0.90f, 1f, 0.7f));
            main.maxParticles = 2600;
            main.prewarm = true;
            main.loop = true;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = 260f;
            ParticleSystem.ShapeModule s = p.shape;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = new Vector3(24f, 1f, 24f);
            ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.15f);
            v.y = new ParticleSystem.MinMaxCurve(-1.05f, -0.65f);
            v.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            ParticleSystem.NoiseModule n = p.noise;
            n.enabled = true;
            n.strength = 0.22f;
            n.frequency = 0.35f;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            // Kepingan yang dekat dengan kamera tidak boleh menjadi bulatan besar.
            r.maxParticleSize = 0.012f;
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ---------- Antara muka Special Mode ----------

        private static DateHud BuildDateHud(RectTransform root)
        {
            DateHud h = root.gameObject.AddComponent<DateHud>();

            // Jantungnya, kiri atas
            RectTransform beat = Rect(root, "Heart");
            Place(beat, TL, new Vector2(36f, -30f), new Vector2(440f, 130f));
            h.heartGroup = Fading(beat);
            Round(beat, "Back", new Color(Dusk.r, Dusk.g, Dusk.b, 0.62f), MC, Vector2.zero, new Vector2(440f, 118f));
            h.heartImage = Img(beat, "Icon", Spr("heart"), Crimson, ML, new Vector2(26f, 0f), new Vector2(72f, 72f));
            h.heart = h.heartImage.rectTransform;
            h.heart.pivot = MC;
            h.heart.anchoredPosition = new Vector2(62f, 0f);
            h.heartLabel = Txt(beat, "Label", _bold, 22, new Color(1f, 0.92f, 0.92f, 0.85f), TextAnchor.MiddleLeft, TL, new Vector2(116f, -20f), new Vector2(300f, 28f), "Karuko's heartbeat");
            h.bpmText = Txt(beat, "Bpm", _display, 32, Cream, TextAnchor.MiddleRight, TR, new Vector2(-28f, -40f), new Vector2(200f, 40f), "72 bpm");
            Image bar = RoundBar(beat, "Bar", Crimson, BL, new Vector2(116f, 24f), new Vector2(296f, 16f));
            h.heartFill = bar.rectTransform;

            // Objektif, kanan atas
            RectTransform goal = Rect(root, "Objective");
            Place(goal, TR, new Vector2(-36f, -36f), new Vector2(620f, 60f));
            h.objectiveGroup = Fading(goal);
            Round(goal, "Back", new Color(Dusk.r, Dusk.g, Dusk.b, 0.62f), MR, Vector2.zero, new Vector2(620f, 58f));
            h.objectiveText = Txt(goal, "Text", _bold, 26, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(590f, 50f));

            // Kekunci
            RectTransform prompt = Rect(root, "Prompt");
            Place(prompt, BC, new Vector2(0f, 262f), new Vector2(760f, 64f));
            h.promptGroup = Fading(prompt);
            Round(prompt, "Back", new Color(Dusk.r, Dusk.g, Dusk.b, 0.62f), MC, Vector2.zero, new Vector2(700f, 66f));
            KeyCap(prompt, "E", ML, new Vector2(52f, 0f), 54f, out h.promptKey);
            h.promptText = Txt(prompt, "Text", _bold, 27, Cream, TextAnchor.MiddleCenter, MC, new Vector2(28f, 1f), new Vector2(580f, 50f));

            // Cincin di tengah skrin
            RectTransform ring = Rect(root, "Ring");
            Place(ring, MC, Vector2.zero, new Vector2(300f, 300f));
            h.ringGroup = Fading(ring);
            h.ringTrack = Img(ring, "Track", Spr("ring"), new Color(1f, 1f, 1f, 0.22f), MC, Vector2.zero, new Vector2(170f, 170f));
            h.ringFill = Img(ring, "Fill", Spr("ring"), Crimson, MC, Vector2.zero, new Vector2(170f, 170f));
            h.ringFill.type = Image.Type.Filled;
            h.ringFill.fillMethod = Image.FillMethod.Radial360;
            h.ringFill.fillOrigin = (int)Image.Origin360.Top;
            h.ringPulse = Img(ring, "Pulse", Spr("ring"), new Color(1f, 1f, 1f, 0.9f), MC, Vector2.zero, new Vector2(170f, 170f)).rectTransform;
            h.ringPulse.gameObject.SetActive(false);
            h.ringSmall = Spr("ring");
            h.ringLarge = Spr("ring_large");
            h.ringText = Txt(ring, "Text", _bold, 25, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, -134f), new Vector2(760f, 36f));
            h.ringText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);

            // Bingkai kamera
            RectTransform frame = Rect(root, "CameraFrame");
            Stretch(frame);
            h.cameraFrame = Fading(frame);
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                {
                    Place(Panel(frame, "CornerH", Color.white).rectTransform, MC, new Vector2(x * 385f, y * 420f), new Vector2(90f, 6f));
                    Place(Panel(frame, "CornerV", Color.white).rectTransform, MC, new Vector2(x * 427f, y * 378f), new Vector2(6f, 90f));
                }
            Text words = Txt(frame, "Text", _bold, 28, Color.white, TextAnchor.MiddleCenter, BC, new Vector2(0f, 48f), new Vector2(1000f, 40f));
            words.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
            h.cameraText = words;

            // Pilihan
            RectTransform choices = Rect(root, "Choices");
            Place(choices, BC, new Vector2(0f, 60f), new Vector2(900f, 270f));
            h.choiceGroup = choices.gameObject.AddComponent<CanvasGroup>();
            h.choiceButtons = new Button[3];
            h.choiceTexts = new Text[3];
            for (int i = 0; i < 3; i++)
                h.choiceButtons[i] = Btn(choices, "Choice" + (i + 1), "Choice", Crimson, Cream, 30, BC, new Vector2(0f, 176f - i * 86f), new Vector2(860f, 74f), out h.choiceTexts[i], "");

            // Gambar segera
            h.polaroid = Card(root, "Polaroid", BR, new Vector2(-70f, 60f), new Vector2(430f, 520f)).rectTransform;
            h.polaroidPhoto = Photo(h.polaroid, new Vector2(0f, -36f), 356f);
            h.polaroidText = Txt(h.polaroid, "Caption", _display, 28, Ink, TextAnchor.MiddleCenter, BC, new Vector2(0f, 48f), new Vector2(380f, 44f));

            BuildSelect(root, h);
            BuildMemory(root, h);

            RectTransform pause = DimScreen(root, "Pause", out h.pauseScreen);
            RectTransform letter = Letter(pause, "letter_date", MC, Vector2.zero, new Vector2(620f, 680f), 1.4f);
            Text small, big;
            Stamp(letter, "stamp_night", 0.76f, out small, out big);
            small.gameObject.SetActive(false);
            big.gameObject.SetActive(false);
            Txt(letter, "Title", _display, 78, Pink, TextAnchor.MiddleLeft, TL, new Vector2(64f, -56f), new Vector2(360f, 100f), "Paused");
            Txt(letter, "Sub", _font, 26, InkSoft, TextAnchor.MiddleLeft, TL, new Vector2(67f, -160f), new Vector2(380f, 38f), "The night is still young.");
            Image thread = Thread(letter, "Thread", "date_thread", new Vector2(30f, -218f), new Vector2(556f, 230f));
            h.resumeButton = BigChoice(letter, "Resume", "Back to her", Pink, new Vector2(82f, -270f), new Vector2(480f, 88f));
            h.pauseTitle = MenuRow(letter, "ToTitle", "Main menu", 30, new Vector2(82f, -376f), new Vector2(480f, 60f), 330f, Ink, Cream, Pink, "ui_back");
            KeyHint(h.resumeButton, "Esc", 74f, 18f);
            Charm(letter, 48f, thread, h.resumeButton, h.pauseTitle);
            ControlsGrid(letter, -456f, 268f, new[,]
            {
                { "W", "Walk" }, { "Mouse", "Look around" },
                { "E", "Hold her hand" }, { "Space", "Take a picture" },
                { "1 2 3", "Choose a line" }, { "Esc", "Pause" }
            });
            Intro(h.pauseScreen, new Vector2(0f, -50f), letter, h.resumeButton, h.pauseTitle);

            h.flash = Panel(root, "Flash", Color.clear);
            Stretch(h.flash.rectTransform);
            return h;
        }

        private static RawImage Photo(RectTransform parent, Vector2 pos, float size)
        {
            RawImage r = Rect(parent, "Photo").gameObject.AddComponent<RawImage>();
            r.raycastTarget = false;
            Place(r.rectTransform, TC, pos, Vector2.one * size);
            return r;
        }

        private static void BuildSelect(RectTransform root, DateHud h)
        {
            Text t;
            RectTransform screen = Rect(root, "Select");
            Stretch(screen);
            h.selectScreen = screen.gameObject;
            // Jalur gelap supaya tulisan jelas di hadapan lampu pokok.
            Round(screen, "Shade", new Color(Dusk.r, Dusk.g, Dusk.b, 0.80f), TC, new Vector2(0f, -132f), new Vector2(1010f, 56f));
            Text title = Txt(screen, "Title", _display, 84, Cream, TextAnchor.MiddleCenter, TC, new Vector2(0f, -34f), new Vector2(1200f, 104f), "Special Mode");
            Text sub = Txt(screen, "Sub", _font, 30, new Color(1f, 0.92f, 0.94f), TextAnchor.MiddleCenter, TC, new Vector2(0f, -138f), new Vector2(1200f, 44f), "Seven years later, on a winter night. This time, you chose only one.");
            foreach (Text x in new[] { title, sub }) x.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
            h.savedPhotos = new RawImage[2];
            for (int i = 0; i < 2; i++)
            {
                bool k = i == 0;
                float side = k ? -1f : 1f;
                CharacterId id = (CharacterId)i;
                Button b = Btn(screen, "Pick" + id, "", new Color(Dusk.r, Dusk.g, Dusk.b, 0.70f), Cream, 30, BC, new Vector2(side * 400f, 56f), new Vector2(620f, 218f), out t);
                RectTransform r = (RectTransform)b.transform;
                Image tab = Round(r, "Tab", k ? Crimson : Steel, TL, new Vector2(34f, 28f), new Vector2(230f, 64f));
                Txt(tab.rectTransform, "Name", _display, 36, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(220f, 54f), id.ToString());
                Txt(r, "About", _font, 27, Cream, TextAnchor.UpperLeft, TL, new Vector2(40f, -52f), new Vector2(540f, 76f), DateScript.Get(id).about);
                Txt(r, "Go", _bold, 25, k ? new Color(1f, 0.70f, 0.75f) : new Color(0.72f, 0.84f, 1f), TextAnchor.MiddleLeft, BL, new Vector2(40f, 26f), new Vector2(540f, 34f), "Go on a date with " + id);
                if (k) h.pickKaruko = b; else h.pickRuka = b;
                RectTransform mini = Card(screen, "Saved" + id, k ? ML : MR, new Vector2(-side * 60f, 60f), new Vector2(230f, 280f)).rectTransform;
                mini.localRotation = Quaternion.Euler(0f, 0f, -side * 6f);
                h.savedPhotos[i] = Photo(mini, new Vector2(0f, -22f), 184f);
                Txt(mini, "Text", _bold, 18, Ink, TextAnchor.MiddleCenter, BC, new Vector2(0f, 26f), new Vector2(200f, 26f), "Your last date");
            }
            h.selectBack = Btn(screen, "Back", "Main menu", new Color(Dusk.r, Dusk.g, Dusk.b, 0.80f), Cream, 25, TL, new Vector2(36f, -36f), new Vector2(210f, 62f), out t, "ui_back");

            RectTransform dim = DimScreen(screen, "NamePanel", out h.namePanel);
            RectTransform card = Card(dim, "Card", MC, Vector2.zero, new Vector2(860f, 460f)).rectTransform;
            h.nameTitle = Txt(card, "Title", _display, 46, Ink, TextAnchor.MiddleCenter, TC, new Vector2(0f, -56f), new Vector2(780f, 62f), "What should she call you?");
            Image field = Round(card, "Field", new Color(0.96f, 0.88f, 0.87f), TC, new Vector2(0f, -156f), new Vector2(560f, 86f));
            field.raycastTarget = true;
            InputField input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Txt(field.rectTransform, "Text", _bold, 38, Ink, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(520f, 60f));
            input.placeholder = Txt(field.rectTransform, "Placeholder", _bold, 38, new Color(Ink.r, Ink.g, Ink.b, 0.35f), TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(520f, 60f), "Darling");
            input.textComponent.supportRichText = false;
            input.characterLimit = 14;
            input.targetGraphic = field;
            h.nameInput = input;
            h.nameStart = Btn(card, "Start", "Go to her", Pink, Cream, 31, BC, new Vector2(110f, 60f), new Vector2(330f, 80f), out t, "");
            h.nameBack = Btn(card, "Back", "Back", new Color(0.95f, 0.86f, 0.83f), Ink, 27, BC, new Vector2(-180f, 60f), new Vector2(200f, 80f), out t, "ui_back");
        }

        private static void BuildMemory(RectTransform root, DateHud h)
        {
            Text t;
            Image back = Panel(root, "Memory", new Color(0.99f, 0.90f, 0.91f));
            Stretch(back.rectTransform);
            back.raycastTarget = true;
            h.memoryScreen = back.gameObject;
            RectTransform m = back.rectTransform;
            RectTransform petals = Rect(m, "Petals");
            Stretch(petals);
            UiPetals fall = petals.gameObject.AddComponent<UiPetals>();
            fall.sprite = Spr("heart");
            fall.count = 26;
            fall.colors = new[] { new Color(1f, 0.72f, 0.78f), new Color(1f, 0.82f, 0.86f), Color.white };

            RectTransform photo = Card(m, "Polaroid", ML, new Vector2(120f, 40f), new Vector2(600f, 720f)).rectTransform;
            photo.localRotation = Quaternion.Euler(0f, 0f, 4f);
            h.memoryPhoto = Photo(photo, new Vector2(0f, -48f), 504f);
            RectTransform none = Rect(photo, "NoPhoto");
            Place(none, TC, new Vector2(0f, -48f), new Vector2(504f, 504f));
            Img(none, "Heart", Spr("heart"), new Color(1f, 0.72f, 0.78f), MC, Vector2.zero, new Vector2(200f, 200f));
            h.memoryNoPhoto = none.gameObject;
            h.memoryStats = Txt(photo, "Stats", _bold, 27, Ink, TextAnchor.MiddleCenter, BC, new Vector2(0f, 74f), new Vector2(520f, 40f));

            RectTransform letter = Card(m, "Letter", MR, new Vector2(-90f, 20f), new Vector2(1010f, 940f)).rectTransform;
            Txt(letter, "Small", _bold, 24, new Color(Ink.r, Ink.g, Ink.b, 0.6f), TextAnchor.MiddleLeft, TL, new Vector2(76f, -48f), new Vector2(500f, 32f), "Ending");
            h.memoryEnding = Txt(letter, "Ending", _display, 60, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(74f, -80f), new Vector2(860f, 76f), "Forever, darling");
            h.memoryLetter = Txt(letter, "Body", _font, 25, Ink, TextAnchor.UpperLeft, TL, new Vector2(76f, -172f), new Vector2(860f, 596f));
            // Surat yang panjang mengecil sedikit supaya tidak menindih butang.
            h.memoryLetter.supportRichText = true;
            h.memoryLetter.resizeTextForBestFit = true;
            h.memoryLetter.resizeTextMinSize = 17;
            h.memoryLetter.resizeTextMaxSize = 25;
            h.memoryAgain = Btn(letter, "Again", "Another night", Pink, Cream, 28, BL, new Vector2(74f, 46f), new Vector2(330f, 76f), out t);
            h.memoryTitle = Btn(letter, "ToTitle", "Main menu", new Color(0.95f, 0.86f, 0.83f), Ink, 27, BL, new Vector2(424f, 46f), new Vector2(260f, 76f), out t, "ui_back");
            Intro(h.memoryScreen, new Vector2(0f, -60f), photo, letter);
        }
    }
}
