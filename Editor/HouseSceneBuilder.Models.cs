using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Bahagian ketiga pembina: menyediakan bahan toon dan memasang model FBX.
    public static partial class HouseSceneBuilder
    {
        private static string CharacterFolder(string name) { return Root + "/Characters/" + name; }

        // nama bahan, warna, tekstur (jika ada), warna bayang
        private static readonly string[][] KarukoMaterials =
        {
            new[] { "Skin", "#FDE3D3", "", "#D9A79C" },
            new[] { "Face", "#FFFFFF", "karuko_base", "#EFD3CB" },
            new[] { "Hair", "#FFFFFF", "karuko_hair", "#9A94A6" },
            new[] { "Cardigan", "#48464C", "", "#A39DAE" },
            new[] { "CardiganRib", "#FFFFFF", "karuko_rib", "#A39DAE" },
            new[] { "DarkInner", "#26252B", "", "#A39DAE" },
            new[] { "Shirt", "#F6F5FA", "", "#B3AFCB" },
            new[] { "Ribbon", "#AB222E", "", "#A08096" },
            new[] { "Skirt", "#FFFFFF", "karuko_skirt", "#9A94AE" },
            new[] { "Socks", "#33363E", "", "#A39DAE" },
            new[] { "Loafer", "#74492F", "", "#9C889A" },
            new[] { "Sole", "#4A2F22", "", "#9C889A" },
            new[] { "Button", "#2C2A30", "", "#A39DAE" },
            new[] { "Choker", "#1F1C20", "", "#A39DAE" }
        };

        private static readonly string[][] RukaMaterials =
        {
            new[] { "Skin", "#FDE3D3", "", "#D9A79C" },
            new[] { "Face", "#FFFFFF", "ruka_base", "#EFD3CB" },
            new[] { "Hair", "#FFFFFF", "ruka_hair", "#A08C98" },
            new[] { "Jacket", "#FFFFFF", "ruka_jacket", "#9FA0BE" },
            new[] { "Sleeve", "#FFFFFF", "ruka_sleeve", "#9FA0BE" },
            new[] { "JacketRib", "#FFFFFF", "ruka_rib", "#9FA0BE" },
            new[] { "DarkInner", "#1F2940", "", "#9FA0BE" },
            new[] { "White", "#F4F5FA", "", "#B3AFCB" },
            new[] { "Zipper", "#A9AFBD", "", "#9FA0BE" },
            new[] { "Sailor", "#FFFFFF", "ruka_sailor", "#9FA0BE" },
            new[] { "Scarf", "#2F5CAB", "", "#8F90BE" },
            new[] { "Skirt", "#FFFFFF", "ruka_skirt", "#9FA0BE" },
            new[] { "Waistband", "#2C3B5A", "", "#9FA0BE" },
            new[] { "Socks", "#2D3340", "", "#A39DAE" },
            new[] { "Loafer", "#5A3A2E", "", "#9C889A" },
            new[] { "Sole", "#3A251E", "", "#9C889A" },
            new[] { "Scrunchie", "#FFFFFF", "ruka_scrunchie", "#9FA0C4" }
        };

        private static bool HasModel(string name) { return File.Exists(CharacterFolder(name) + "/" + name + ".fbx"); }

        private static GameObject PrepareModel(string name, string[][] materials)
        {
            string folder = CharacterFolder(name);
            string path = folder + "/" + name + ".fbx";
            Shader toon = Shader.Find("TwoHearts/Toon"), toonFace = Shader.Find("TwoHearts/ToonFace");
            Directory.CreateDirectory(folder + "/Materials");
            AssetDatabase.Refresh();

            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            foreach (string[] row in materials)
            {
                string matPath = folder + "/Materials/" + name + "_" + row[0] + ".mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                bool face = row[0] == "Face";
                if (m == null)
                {
                    m = new Material(face ? toonFace : toon);
                    Color c, shade;
                    ColorUtility.TryParseHtmlString(row[1], out c);
                    ColorUtility.TryParseHtmlString(row[3], out shade);
                    if (!face)
                    {
                        m.SetColor("_Color", c);
                        m.SetColor("_ShadeColor", shade);
                        if (row[2] != "") m.SetTexture("_MainTex", LoadCharacterTexture(name, row[2]));
                    }
                    AssetDatabase.CreateAsset(m, matPath);
                }
                // Nilai di bawah sentiasa dikemas kini, supaya bahan daripada binaan lama turut mendapat rupa baharu.
                if (face) SetupFace(m, toonFace, name);
                else
                {
                    m.SetFloat("_KeyShade", row[0] == "Skin" ? 0.8f : 0.7f);
                    m.SetFloat("_Rim", 0.35f);
                }
                m.SetFloat("_Lift", 0.26f);
                EditorUtility.SetDirty(m);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), row[0]), m);
            }
            importer.SaveAndReimport();
            MakeHumanoid(importer, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // Rig Humanoid membolehkan animasi Mixamo digunakan kemudian. Nama tulang sama dengan nama Unity.
        private static void MakeHumanoid(ModelImporter importer, string path)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            List<SkeletonBone> skeleton = new List<SkeletonBone>();
            List<HumanBone> human = new List<HumanBone>();
            HashSet<string> known = new HashSet<string>(HumanTrait.BoneName);
            foreach (Transform t in asset.GetComponentsInChildren<Transform>())
            {
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
                if (!known.Contains(t.name)) continue;
                HumanBone bone = new HumanBone { boneName = t.name, humanName = t.name };
                bone.limit.useDefaultValues = true;
                human.Add(bone);
            }
            HumanDescription d = importer.humanDescription;
            d.human = human.ToArray();
            d.skeleton = skeleton.ToArray();
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = d;
            importer.SaveAndReimport();
        }

        private static void SetupFace(Material m, Shader shader, string name)
        {
            name = name.Replace("Winter", "");
            string who = name.ToLowerInvariant(), own = CharacterFolder(name) + "/" + who, shared = Root + "/Characters/Shared/";
            if (m.shader != shader) m.shader = shader;
            m.SetTexture("_MainTex", FaceTexture(own + "_base.png", false));
            m.SetTexture("_IrisTex", FaceTexture(own + "_iris.png", true));
            m.SetTexture("_EyeTex", FaceTexture(shared + "face_eyes.png", false));
            m.SetTexture("_BrowTex", FaceTexture(shared + "face_brow.png", false));
            m.SetTexture("_MouthTex", FaceTexture(shared + "face_mouth.png", true));
            m.SetTexture("_FxTex", FaceTexture(shared + "face_fx.png", false));
            m.SetVector("_LineColor", name == "Karuko" ? new Vector4(0.137f, 0.110f, 0.133f, 1f) : new Vector4(0.165f, 0.110f, 0.094f, 1f));
            m.renderQueue = -1;
        }

        // Lapisan muka dicampur dalam ruang gamma oleh shader, jadi sRGB mesti dimatikan.
        private static Texture2D FaceTexture(string path, bool alpha)
        {
            TextureImporter t = (TextureImporter)AssetImporter.GetAtPath(path);
            if (t.sRGBTexture || t.wrapMode != TextureWrapMode.Clamp || t.alphaIsTransparency != alpha)
            {
                t.sRGBTexture = false;
                t.wrapMode = TextureWrapMode.Clamp;
                t.alphaIsTransparency = alpha;
                t.filterMode = FilterMode.Trilinear;
                t.anisoLevel = 4;
                t.maxTextureSize = 2048;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D LoadCharacterTexture(string character, string file)
        {
            string path = CharacterFolder(character) + "/" + file + ".png";
            TextureImporter t = (TextureImporter)AssetImporter.GetAtPath(path);
            if (t.wrapMode != TextureWrapMode.Clamp || t.maxTextureSize != 2048)
            {
                t.wrapMode = TextureWrapMode.Clamp;
                t.maxTextureSize = 2048;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static PartnerStealthAI BuildFromModel(string name, CharacterId id, string[][] materials)
        {
            GameObject root = new GameObject(name);
            Transform head = Group(root.transform, "HeadPivot");
            head.localPosition = new Vector3(0f, 1.44f, 0f);

            GameObject model = PlaceGirl(root.transform, name, materials);
            PartnerStealthAI ai = AddBrain(root, head, new Renderer[0], id);
            CharacterVisual visual = model.AddComponent<CharacterVisual>();
            visual.ai = ai;
            visual.headPivot = head;
            AddRig(model, id, out visual.body, out visual.face, out visual.emote);
            return ai;
        }

        private static GameObject PlaceGirl(Transform parent, string name, string[][] materials)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(PrepareModel(name, materials));
            model.name = name + "Model";
            model.transform.SetParent(parent, false);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Animator animator = model.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
            return model;
        }

        private static void AddRig(GameObject model, CharacterId id, out BodyRig body, out FaceRig face, out EmoteBubble emote)
        {
            body = model.AddComponent<BodyRig>();
            face = model.AddComponent<FaceRig>();
            face.id = id;
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true;
                if (r.name == "FaceMesh") face.face = r;
            }
            Transform holder = Group(model.transform.parent, "Emote");
            emote = holder.gameObject.AddComponent<EmoteBubble>();
            emote.icon = Group(holder, "Icon").gameObject.AddComponent<SpriteRenderer>();
            List<Sprite> icons = new List<Sprite>();
            foreach (string n in System.Enum.GetNames(typeof(Emote))) if (n != "None") icons.Add(Spr("emote_" + n.ToLowerInvariant()));
            emote.sprites = icons.ToArray();
        }

        // ---------- Potret hidup ----------

        // Dua studio jauh di bawah peta. Setiap satu mempunyai model dan kamera sendiri.
        private static void BuildPortraits()
        {
            BuildPortrait("Karuko", CharacterId.Karuko, KarukoMaterials);
            BuildPortrait("Ruka", CharacterId.Ruka, RukaMaterials);
        }

        private static void BuildPortrait(string name, CharacterId id, string[][] materials)
        {
            if (!HasModel(name)) return;
            GameObject root = new GameObject("Portrait_" + name);
            root.transform.position = new Vector3(id == CharacterId.Karuko ? -20f : 20f, -300f, 0f);
            GameObject model = PlaceGirl(root.transform, name, materials);
            PortraitStage stage = root.AddComponent<PortraitStage>();
            stage.id = id;
            AddRig(model, id, out stage.body, out stage.face, out stage.emote);
            stage.wideCamera = PortraitCamera(root.transform, "WideCamera");
            stage.chipCamera = PortraitCamera(root.transform, "ChipCamera");
            float side = id == CharacterId.Karuko ? -1f : 1f;
            stage.chipCamera.transform.localPosition = new Vector3(side * 0.28f, 1.44f, 1.92f);
            stage.chipCamera.transform.LookAt(root.transform.position + Vector3.up * 1.43f);
            stage.chipCamera.fieldOfView = 9.8f;
        }

        private static Camera PortraitCamera(Transform parent, string name)
        {
            Camera c = Group(parent, name).gameObject.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Color.clear;
            c.nearClipPlane = 0.2f;
            c.farClipPlane = 6f;
            c.depth = -5f;
            c.allowHDR = false;
            c.enabled = false;
            return c;
        }

        private static ScreenGlow AddGlow(Camera cam)
        {
            ScreenGlow g = cam.gameObject.AddComponent<ScreenGlow>();
            g.shader = Shader.Find("Hidden/TwoHearts/ScreenGlow");
            return g;
        }
    }
}
