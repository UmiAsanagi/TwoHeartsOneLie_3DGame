using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TwoHearts.EditorTools
{
    // Model rumah dan taman. Kotak greybox kekal sebagai collider, hanya rupanya digantikan.
    public static partial class HouseSceneBuilder
    {
        private const string HouseFolder = Root + "/Environment/House";
        private const string GardenFolder = Root + "/Environment/Garden";
        private const string BrideFolder = Root + "/Characters/Brides";

        private static void DressHouse(Transform greybox)
        {
            if (!File.Exists(HouseFolder + "/House.fbx")) return;
            foreach (Renderer r in greybox.GetComponentsInChildren<Renderer>()) r.enabled = false;
            PlaceModel(HouseFolder, "House", HouseFolder, "HouseModel");
        }

        // Baca senarai bahan (nama|warna|tekstur), bina bahan, kemudian letak model dalam scene.
        private static GameObject PlaceModel(string folder, string file, string textureFolder, string objectName)
        {
            string path = folder + "/" + file + ".fbx";
            Directory.CreateDirectory(folder + "/Materials");
            AssetDatabase.Refresh();

            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> known = importer.GetExternalObjectMap();
            bool changed = !importer.bakeAxisConversion || importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (string line in File.ReadAllLines(folder + "/" + file + ".materials.txt"))
            {
                string[] p = line.Trim().Split('|');
                if (p.Length < 3) continue;
                AssetImporter.SourceAssetIdentifier id = new AssetImporter.SourceAssetIdentifier(typeof(Material), p[0]);
                Material material = WorldMaterial(folder, file, textureFolder, p[0], p[1], p[2]);
                Object before;
                if (known.TryGetValue(id, out before) && before == material) continue;
                importer.AddRemap(id, material);
                changed = true;
            }
            // Import semula hanya jika ada yang berubah, supaya membina semua scene tidak lambat.
            if (changed) importer.SaveAndReimport();

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            go.name = objectName;
            return go;
        }

        private static Material WorldMaterial(string folder, string file, string textureFolder, string name, string hex, string texture)
        {
            string path = folder + "/Materials/" + file + "_" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            // Material sedia ada dikekalkan, tetapi tetapan import teksturnya tetap disemak.
            if (m != null && texture != "") WorldTexture(file, textureFolder, texture);
            if (m != null) { Tune(m, file, name); return m; }

            bool sky = name.StartsWith("Sky");
            if (name.StartsWith("Glass")) return Glass(path, hex);
            bool smooth = name.StartsWith("Floor") || name.StartsWith("Wall") || name == "Ceiling" || name == "Backsplash" || name == "RugTex";
            m = new Material(Shader.Find(sky ? "Unlit/Texture" : smooth ? "Standard" : "TwoHearts/Toon"));
            if (!sky)
            {
                Color c;
                ColorUtility.TryParseHtmlString(hex, out c);
                m.SetColor("_Color", c);
            }
            if (texture != "") m.SetTexture("_MainTex", WorldTexture(file, textureFolder, texture));
            if (smooth && !sky) m.SetFloat("_Glossiness", 0.05f);
            if (!sky && !smooth)
            {
                m.SetColor("_ShadeColor", name == "Skin" ? new Color(0.85f, 0.65f, 0.61f) : name == "Face" ? new Color(0.94f, 0.83f, 0.80f) : new Color(0.68f, 0.62f, 0.72f));
                if (name == "Face") m.SetFloat("_Threshold", -0.15f);
                // Almari tanpa garis luar supaya pemain boleh melihat keluar dari dalam.
                m.SetFloat("_OutlineWidth", name.StartsWith("Closet") || name == "Veil" ? 0f : file == "Garden" ? 0.0022f : 0.0012f);
                // Dunia dan gaun menerima lebih cahaya supaya warna putih tidak kelihatan kelabu.
                bool skin = name == "Skin" || name == "Face" || name == "Hair";
                m.SetFloat("_LightStrength", file.EndsWith("Extras") ? 0.14f : file.StartsWith("House") || file.StartsWith("Cafe") || file == "Props" || file == "Classroom" ? 0.24f : skin ? 0.18f : file == "Garden" ? 0.26f : 0.32f);
                if (name == "LampShade" || name == "Lantern") m.SetFloat("_LightStrength", 0.6f);
            }
            if (name.StartsWith("Glow"))
            {
                // Mentol dan tingkap bercahaya sendiri, tanpa bayang dan garis luar.
                m.SetFloat("_Lift", 1f);
                m.SetFloat("_OutlineWidth", 0f);
            }
            Tune(m, file, name);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // Langsir dan daun bergerak perlahan oleh angin. _SwayTop ialah ketinggian rel, tempat kain tidak bergerak.
        private static void Tune(Material m, string file, string name)
        {
            // Lantai dalam rumah memantulkan bilik sedikit (lihat RoomReflection).
            if (name.StartsWith("Floor") && m.HasProperty("_Glossiness"))
                m.SetFloat("_Glossiness", name == "FloorWood" ? 0.56f : name == "FloorTile" || name == "FloorLino" ? 0.68f : name == "FloorCafe" ? 0.64f : 0.35f);
            // Lantai licin hanya menunjukkan pantulan bilik. Kilauan lampu di atasnya terlalu terang.
            if (name == "FloorTile" || name == "FloorLino" || name == "FloorCafe")
            {
                m.SetFloat("_SpecularHighlights", 0f);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            if (name == "Ceiling" && m.HasProperty("_EmissionColor"))
            {
                // Siling memantulkan cahaya bilik, jadi ia tidak kelihatan kelabu di tepi.
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", file == "Classroom" ? new Color(0.10f, 0.07f, 0.06f) : new Color(0.16f, 0.15f, 0.14f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (!m.HasProperty("_Sway")) return;
            float sway = 0f, top = 2.3f;
            if (name.StartsWith("Curtain")) { sway = file == "Classroom" ? 0.055f : 0.020f; top = file == "Classroom" ? 2.7f : name == "CurtainKitchen" ? 2.2f : 2.3f; }
            else if (file == "HouseYard" && (name.StartsWith("Leaf") || name.StartsWith("Blossom") || name.StartsWith("Hedge"))) { sway = name.StartsWith("Hedge") ? 0.006f : 0.012f; top = -1f; }
            else if (name.StartsWith("Leaf")) { sway = 0.004f; top = -1f; }
            m.SetFloat("_Sway", sway);
            m.SetFloat("_SwayTop", top);
            // Tingkap kelas terbuka: langsirnya hanya mengembang ke dalam bilik.
            if (file == "Classroom" && sway > 0.02f) m.SetVector("_SwayDir", new Vector4(0.25f, 0f, -1f, 1f));
        }

        private static Material Glass(string path, string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            c.a = 0.20f;
            Material m = new Material(Shader.Find("Standard"));
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            m.SetColor("_Color", c);
            m.SetFloat("_Glossiness", 0.92f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Texture2D WorldTexture(string file, string folder, string texture)
        {
            string path = folder + "/" + texture + ".png";
            // Muka dan rambut pengantin menggunakan tekstur watak asal.
            if (!File.Exists(path)) return LoadCharacterTexture(file.Replace("Bride", "").Replace("Extras", ""), texture);
            TextureImporter t = (TextureImporter)AssetImporter.GetAtPath(path);
            if (t.anisoLevel != 8)
            {
                t.anisoLevel = 8;
                t.wrapMode = texture.Contains("sky") || texture.Contains("art") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                t.SaveAndReimport();
            }
            // Langit malam bersambung ke tepi sahaja. Jika berulang ke atas, warna ufuk bocor sebagai garis di puncak langit.
            if (texture.Contains("night") && t.wrapModeV != TextureWrapMode.Clamp)
            {
                t.wrapModeU = TextureWrapMode.Repeat;
                t.wrapModeV = TextureWrapMode.Clamp;
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- Pengakhiran ----------

        private static void BuildEndingScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.66f, 0.68f);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.90f, 0.78f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(42f, 28f, 0f);

            PlaceModel(GardenFolder, "Garden", GardenFolder, "GardenModel");
            Bride("Karuko", new Vector3(-0.52f, 0.12f, 0.95f), -8f, 0f);
            Bride("Ruka", new Vector3(0.52f, 0.12f, 0.95f), 8f, 1.7f);

            GameObject camObject = new GameObject("EndingCamera");
            camObject.tag = "MainCamera";
            Camera cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.05f;
            camObject.AddComponent<AudioListener>();
            // Taman ini sudah terang, jadi kesan cahaya dikurangkan.
            AddGlow(cam).glow = 0.10f;
            camObject.transform.position = new Vector3(0f, 1.75f, -6.4f);
            camObject.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
            BuildAudio(new GameObject("Audio"));

            RectTransform root = NewCanvas("EndingCanvas");
            RectTransform box = Card(root, "TextBox", BC, new Vector2(0f, 30f), new Vector2(1320f, 240f)).rectTransform;
            EndingSequence ending = root.gameObject.AddComponent<EndingSequence>();
            ending.cameraTransform = camObject.transform;
            ending.cameraStart = new Vector3(0f, 1.75f, -6.4f);
            ending.cameraEnd = new Vector3(0f, 1.42f, -1.75f);
            ending.body = Txt(box, "Body", _font, 34, Ink, TextAnchor.MiddleCenter, TC, new Vector2(0f, -30f), new Vector2(1200f, 136f));
            ending.hint = Txt(box, "Hint", _bold, 23, Crimson, TextAnchor.MiddleCenter, BC, new Vector2(0f, 32f), new Vector2(600f, 34f));
            ending.pages = new[]
            {
                "TRUE ENDING\nSeven years later.",
                "They finished school. They got jobs. They still argue about cake,\nand they still always buy two boxes.",
                "Karuko: \"You were a terrible liar, darling. I knew by the second day.\"",
                "Ruka: \"I-I knew too! Obviously! ...Okay, the fourth day.\"",
                "\"So why didn't you stop me?\"",
                "Karuko: \"Because you were trying so hard to give me a best friend.\"\nRuka: \"...Idiot. Stand up straight. We're about to start.\"",
                "TWO HEARTS, NO MORE LIES\nThank you for playing."
            };
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, EndingPath);
        }

        private static void Bride(string name, Vector3 position, float yaw, float phase)
        {
            GameObject model = PlaceModel(BrideFolder, name + "Bride", BrideFolder, name + "Bride");
            // Model menghadap -Z, iaitu ke arah kamera.
            model.transform.position = position;
            model.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            model.transform.localScale = Vector3.one * 1.04f;
            BrideIdle idle = model.AddComponent<BrideIdle>();
            idle.phase = phase;
            idle.happy = LoadCharacterTexture(name, name.ToLowerInvariant() + "_blush");
            idle.blink = LoadCharacterTexture(name, name.ToLowerInvariant() + "_blink");
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) if (r.name == "FaceMesh") idle.face = r;
        }
    }
}
