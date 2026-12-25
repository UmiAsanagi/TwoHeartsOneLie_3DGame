using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TwoHearts.EditorTools
{
    // Pembina antara muka: gaya surat cinta, kertas krim dengan merah (Karuko) dan biru (Ruka).
    public static partial class HouseSceneBuilder
    {
        private static readonly Color Ink = new Color(0.17f, 0.11f, 0.15f);
        private static readonly Color InkSoft = new Color(0.38f, 0.28f, 0.33f);
        private static readonly Color Cream = new Color(1f, 0.97f, 0.94f);
        private static readonly Color Crimson = new Color(0.78f, 0.20f, 0.29f);
        private static readonly Color Steel = new Color(0.24f, 0.47f, 0.79f);
        private static readonly Color Track = new Color(0.90f, 0.82f, 0.79f);
        private static readonly Vector2 TL = new Vector2(0f, 1f), TC = new Vector2(0.5f, 1f), TR = new Vector2(1f, 1f);
        private static readonly Vector2 ML = new Vector2(0f, 0.5f), MC = new Vector2(0.5f, 0.5f), MR = new Vector2(1f, 0.5f);
        private static readonly Vector2 BL = new Vector2(0f, 0f), BC = new Vector2(0.5f, 0f), BR = new Vector2(1f, 0f);

        private static Font _bold, _display;

        private static void LoadFonts()
        {
            // Hati pada skrin peralihan dimuat terus oleh SceneFader, jadi ia berada dalam Resources.
            string heart = Root + "/Resources/fader_heart.png";
            TextureImporter icon = (TextureImporter)AssetImporter.GetAtPath(heart);
            if (icon != null && icon.textureType != TextureImporterType.Sprite)
            {
                icon.textureType = TextureImporterType.Sprite;
                icon.spriteImportMode = SpriteImportMode.Single;
                icon.SaveAndReimport();
            }

            _font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Nunito-SemiBold.ttf");
            _bold = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Nunito-ExtraBold.ttf");
            _display = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/YesevaOne-Regular.ttf");
        }

        private static Sprite Spr(string name, float border = 0f)
        {
            string path = Root + "/UI/" + name + ".png";
            TextureImporter t = (TextureImporter)AssetImporter.GetAtPath(path);
            Vector4 b = Vector4.one * border;
            if (t.textureType != TextureImporterType.Sprite || t.spriteBorder != b)
            {
                t.textureType = TextureImporterType.Sprite;
                t.spriteImportMode = SpriteImportMode.Single;
                t.spriteBorder = b;
                bool emote = name.StartsWith("emote");
                t.mipmapEnabled = emote || name.StartsWith("mark") || name == "disc" || name == "petal";
                // Ikon perasaan berada dalam dunia 3D: satu gambar bersamaan satu unit.
                if (emote) t.spritePixelsPerUnit = 256f;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------- Blok asas ----------

        private static Image Img(RectTransform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false)
        {
            Image i = Panel(parent, name, color);
            i.sprite = sprite;
            i.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            i.preserveAspect = !sliced;
            Place(i.rectTransform, anchor, pos, size);
            return i;
        }

        private static LivePortrait Live(RectTransform parent, string name, CharacterId id, PortraitFrame frame, Vector2 anchor, Vector2 pos, Vector2 size, bool poke)
        {
            RawImage image = Rect(parent, name).gameObject.AddComponent<RawImage>();
            image.raycastTarget = poke;
            image.enabled = false; // LivePortrait menghidupkannya apabila gambar sudah ada
            Place(image.rectTransform, anchor, pos, size);
            LivePortrait p = image.gameObject.AddComponent<LivePortrait>();
            p.id = id;
            p.frame = frame;
            p.pokeable = p.followCursor = poke;
            p.faceAt = new Vector2(0.5f, frame == PortraitFrame.Full ? 0.71f : 0.62f);
            return p;
        }

        // Muka hidup dalam bulatan. Pulangkan gelang luar supaya warnanya boleh berubah.
        private static RectTransform FaceDisc(RectTransform parent, string name, CharacterId id, Color color, Vector2 anchor, Vector2 pos, float size, out Image ring, out LivePortrait face)
        {
            ring = Img(parent, name, Spr("disc"), color, anchor, pos, new Vector2(size, size));
            Img(ring.rectTransform, "Rim", Spr("disc"), Cream, MC, Vector2.zero, Vector2.one * (size * 0.94f));
            Image back = Img(ring.rectTransform, "Back", Spr("disc"), Color.Lerp(color, Color.white, 0.45f), MC, Vector2.zero, Vector2.one * (size * 0.86f));
            back.gameObject.AddComponent<Mask>();
            face = Live(back.rectTransform, "Face", id, PortraitFrame.Chip, MC, Vector2.zero, Vector2.one * (size * 0.86f), false);
            return ring.rectTransform;
        }

        private static void Intro(GameObject screen, Vector2 offset, params Component[] items)
        {
            PanelIntro p = screen.AddComponent<PanelIntro>();
            p.offset = offset;
            List<RectTransform> list = new List<RectTransform>();
            foreach (Component c in items) list.Add((RectTransform)c.transform);
            p.items = list.ToArray();
        }

        private static Image Round(RectTransform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            return Img(parent, name, Spr("round", 30f), color, anchor, pos, size, true);
        }

        private static Image Card(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            return Img(parent, name, Spr("card", 50f), Color.white, anchor, pos, size, true);
        }

        private static Text Txt(RectTransform parent, string name, Font font, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 area, string text = "")
        {
            Text t = Rect(parent, name).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            // Tanpa ini, Unity membuang teks jika kotaknya rendah sedikit daripada tinggi huruf.
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            t.text = text;
            Place(t.rectTransform, anchor, pos, area);
            return t;
        }

        // Bar membulat. Pulangkan bahagian isi yang diubah melalui anchor.
        private static Image RoundBar(RectTransform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            Image back = Img(parent, name, Spr("pill", 31f), Track, anchor, pos, size, true);
            back.pixelsPerUnitMultiplier = 64f / size.y;
            back.gameObject.AddComponent<Mask>();
            Image fill = Panel(back.rectTransform, "Fill", color);
            Stretch(fill.rectTransform);
            return fill;
        }

        private static Button Btn(RectTransform parent, string name, string label, Color back, Color text, int size, Vector2 anchor, Vector2 pos, Vector2 area, out Text labelText, string sound = "ui_click")
        {
            Image bg = Round(parent, name, back, anchor, pos, area);
            bg.raycastTarget = true;
            Button b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            ColorBlock c = b.colors;
            c.highlightedColor = new Color(1f, 0.93f, 0.90f);
            c.pressedColor = new Color(0.85f, 0.78f, 0.76f);
            c.disabledColor = new Color(0.75f, 0.70f, 0.70f, 0.6f);
            b.colors = c;
            Navigation none = b.navigation;
            none.mode = Navigation.Mode.None;
            b.navigation = none;
            bg.gameObject.AddComponent<UiButton>().clickSound = sound;
            labelText = Txt(bg.rectTransform, "Label", _bold, size, text, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), area - new Vector2(24f, 8f), label);
            return b;
        }

        private static Image KeyCap(RectTransform parent, string label, Vector2 anchor, Vector2 pos, float width, out Text text)
        {
            Image k = Img(parent, "Key", Spr("key", 24f), Color.white, anchor, pos, new Vector2(width, 52f), true);
            text = Txt(k.rectTransform, "Text", _bold, 24, Ink, TextAnchor.MiddleCenter, MC, new Vector2(0f, 3f), new Vector2(width, 44f), label);
            return k;
        }

        // Bar bond: isi merah dari kiri dan biru dari kanan, bertemu di tengah.
        private static void BondBar(RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size, out RectTransform left, out RectTransform right)
        {
            Image l = RoundBar(parent, "Bond", Crimson, anchor, pos, size);
            left = l.rectTransform;
            Image r = Panel((RectTransform)left.parent, "FillRight", Steel);
            Stretch(r.rectTransform);
            right = r.rectTransform;
            float lift = anchor == TC ? 12f : 0f;
            Img(parent, "HeartK", Spr("heart"), Crimson, anchor, pos + new Vector2(-size.x * 0.5f - 6f, lift), new Vector2(46f, 46f));
            Img(parent, "HeartR", Spr("heart"), Steel, anchor, pos + new Vector2(size.x * 0.5f + 6f, lift), new Vector2(46f, 46f));
        }

        private static RectTransform NewCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Kawasan 1920 x 1080 sentiasa muat, walaupun skrin lebih lebar atau lebih tinggi.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return go.GetComponent<RectTransform>();
        }

        // ---------- HUD ----------

        private static void BuildHud(GameManager game, SuspicionSystem suspicion, DayCycleManager day, AlibiSystem alibi, PlayerInteraction interaction, Camera cam, Rect mapArea)
        {
            RectTransform root = NewCanvas("UI");
            GameObject events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>().sendNavigationEvents = false;
            events.AddComponent<StandaloneInputModule>();

            GameHUD hud = root.gameObject.AddComponent<GameHUD>();
            hud.gameManager = game;
            hud.suspicionSystem = suspicion;
            hud.dayCycle = day;
            hud.alibiSystem = alibi;
            hud.playerInteraction = interaction;
            hud.mainCamera = cam;

            RectTransform closet = Rect(root, "ClosetOverlay");
            Stretch(closet);
            for (int i = 0; i < 9; i++)
            {
                RectTransform r = Panel(closet, "Slat" + i, new Color(0.10f, 0.06f, 0.05f, 0.97f)).rectTransform;
                r.anchorMin = new Vector2(0f, i / 9f);
                r.anchorMax = new Vector2(1f, i / 9f + 0.062f);
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            RectTransform cloth = HideArt(root, "CurtainOverlay", "hide_curtain"), leaves = HideArt(root, "LeavesOverlay", "hide_leaves");
            hud.hideOverlays = new[] { closet.gameObject, cloth.gameObject, leaves.gameObject };
            foreach (GameObject o in hud.hideOverlays) o.SetActive(false);

            RectTransform vig = Rect(root, "Vignette");
            Stretch(vig);
            hud.vignette = vig.gameObject.AddComponent<RawImage>();
            hud.vignette.raycastTarget = false;
            hud.vignette.color = Color.clear;

            RectTransform h = Rect(root, "Hud");
            Stretch(h);
            hud.hudPanel = h.gameObject;

            // Kad hari dan objektif
            RectTransform card = Card(h, "DayCard", TL, new Vector2(16f, -14f), new Vector2(620f, 148f)).rectTransform;
            hud.dayTab = Round(card, "Tab", Crimson, ML, new Vector2(26f, 2f), new Vector2(88f, 96f));
            Txt(hud.dayTab.rectTransform, "Word", _bold, 18, Cream, TextAnchor.MiddleCenter, TC, new Vector2(0f, -10f), new Vector2(88f, 24f), "DAY");
            hud.dayNumber = Txt(hud.dayTab.rectTransform, "Number", _display, 52, Cream, TextAnchor.MiddleCenter, BC, new Vector2(0f, 8f), new Vector2(88f, 58f), "1");
            hud.dayTitle = Txt(card, "Title", _display, 30, Ink, TextAnchor.MiddleLeft, TL, new Vector2(132f, -24f), new Vector2(450f, 38f), "The Bookmark");
            hud.dayCard = card;
            hud.stepTick = Img(card, "Tick", Spr("check"), new Color(0.20f, 0.66f, 0.38f), MR, new Vector2(-34f, 4f), new Vector2(92f, 92f));
            hud.objective = Txt(card, "Objective", _font, 22, Ink, TextAnchor.UpperLeft, TL, new Vector2(132f, -64f), new Vector2(456f, 60f), "Objective");

            // Bond
            RectTransform bond = Card(h, "BondCard", TC, new Vector2(0f, -14f), new Vector2(520f, 112f)).rectTransform;
            hud.bondText = Txt(bond, "Text", _bold, 22, Ink, TextAnchor.MiddleCenter, TC, new Vector2(0f, -20f), new Vector2(300f, 28f), "Bond 0%");
            BondBar(bond, TC, new Vector2(0f, -58f), new Vector2(360f, 20f), out hud.bondLeft, out hud.bondRight);

            // Masa
            RectTransform time = Card(h, "TimeCard", TR, new Vector2(-16f, -14f), new Vector2(220f, 104f)).rectTransform;
            hud.timerIcon = Img(time, "Icon", Spr("clock"), Ink, ML, new Vector2(32f, 3f), new Vector2(42f, 42f));
            hud.timer = Txt(time, "Time", _bold, 38, Ink, TextAnchor.MiddleLeft, ML, new Vector2(88f, 3f), new Vector2(120f, 50f), "3:00");

            hud.karukoMeter = Meter(h, CharacterId.Karuko, false);
            hud.rukaMeter = Meter(h, CharacterId.Ruka, true);

            // Lengkung arah pandangan mereka
            hud.sightArrows = new[] { Arrow(h, CharacterId.Karuko, Crimson), Arrow(h, CharacterId.Ruka, Steel) };

            // Barang di tangan
            Image held = Round(h, "Held", new Color(Ink.r, Ink.g, Ink.b, 0.86f), BC, new Vector2(0f, 22f), new Vector2(520f, 58f));
            hud.heldCard = held.rectTransform;
            Img(held.rectTransform, "Icon", Spr("heart"), new Color(1f, 0.55f, 0.63f), ML, new Vector2(20f, 0f), new Vector2(34f, 34f));
            hud.heldText = Txt(held.rectTransform, "Text", _bold, 24, Cream, TextAnchor.MiddleCenter, MC, new Vector2(16f, 1f), new Vector2(430f, 44f), "Holding the note");

            // Dilihat
            hud.spottedCard = Round(h, "Spotted", Cream, TC, new Vector2(0f, -140f), new Vector2(430f, 58f));
            hud.spotted = hud.spottedCard.gameObject;
            hud.spottedIcon = Img(hud.spottedCard.rectTransform, "Eye", Spr("eye"), Ink, ML, new Vector2(20f, 0f), new Vector2(40f, 40f));
            hud.spottedText = Txt(hud.spottedCard.rectTransform, "Text", _bold, 25, Ink, TextAnchor.MiddleCenter, MC, new Vector2(24f, 1f), new Vector2(350f, 44f), "She can see you");

            // Tengah
            RectTransform reticle = Rect(h, "Reticle");
            Place(reticle, MC, Vector2.zero, new Vector2(70f, 70f));
            hud.reticle = reticle.gameObject;
            Img(reticle, "DotShadow", Spr("pill"), new Color(0f, 0f, 0f, 0.35f), MC, Vector2.zero, new Vector2(12f, 12f));
            Img(reticle, "Dot", Spr("pill"), Color.white, MC, Vector2.zero, new Vector2(8f, 8f));
            hud.reticleRing = Img(reticle, "Ring", Spr("ring"), new Color(1f, 1f, 1f, 0f), MC, Vector2.zero, new Vector2(44f, 44f));
            hud.holdRing = Img(reticle, "Hold", Spr("ring"), new Color(1f, 0.55f, 0.63f), MC, Vector2.zero, new Vector2(68f, 68f));
            hud.holdRing.type = Image.Type.Filled;
            hud.holdRing.fillMethod = Image.FillMethod.Radial360;
            hud.holdRing.fillOrigin = 2;
            hud.holdRing.fillAmount = 0f;

            Image prompt = Round(h, "Prompt", new Color(Ink.r, Ink.g, Ink.b, 0.86f), MC, new Vector2(0f, -96f), new Vector2(400f, 66f));
            hud.prompt = prompt.gameObject;
            HorizontalLayoutGroup row = prompt.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 24, 7, 7);
            row.spacing = 14f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            ContentSizeFitter fit = prompt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            Image key = Img(prompt.rectTransform, "Key", Spr("key", 24f), Color.white, MC, Vector2.zero, new Vector2(56f, 52f), true);
            hud.promptKey = key.gameObject;
            HorizontalLayoutGroup keyRow = key.gameObject.AddComponent<HorizontalLayoutGroup>();
            keyRow.padding = new RectOffset(18, 18, 6, 12);
            keyRow.childControlWidth = keyRow.childControlHeight = true;
            hud.promptKeyText = Txt(key.rectTransform, "Text", _bold, 24, Ink, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(40f, 40f), "E");
            hud.promptText = Txt(prompt.rectTransform, "Text", _bold, 26, Cream, TextAnchor.MiddleLeft, MC, Vector2.zero, new Vector2(300f, 44f), "Take");

            // Dialog
            RectTransform sub = Card(h, "Subtitle", BC, new Vector2(0f, 150f), new Vector2(1000f, 142f)).rectTransform;
            hud.subtitle = sub.gameObject;
            hud.subtitleText = Txt(sub, "Text", _font, 30, Ink, TextAnchor.MiddleLeft, MC, new Vector2(62f, -2f), new Vector2(780f, 84f));
            Image speakerRing;
            FaceDisc(sub, "Speaker", CharacterId.Karuko, Cream, ML, new Vector2(-34f, 6f), 172f, out speakerRing, out hud.subtitleFace);
            hud.subtitleTag = Round(sub, "Tag", Crimson, TL, new Vector2(150f, 14f), new Vector2(160f, 46f));
            hud.subtitleName = Txt(hud.subtitleTag.rectTransform, "Name", _bold, 25, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(150f, 40f), "Karuko");

            sub.gameObject.SetActive(false);
            prompt.gameObject.SetActive(false);
            held.gameObject.SetActive(false);
            BuildNotebook(h, hud, game, day, interaction, cam, mapArea);
            BuildTips(h, hud, game, day, interaction);
            BuildAlibi(root, game, suspicion, alibi);
            BuildMenus(root, game, suspicion, day);

            RectTransform sparks = Rect(root, "Sparks");
            Stretch(sparks);
            sparks.gameObject.AddComponent<UiBurst>().sprite = Spr("heart");
        }

        private static SightArrow Arrow(RectTransform parent, CharacterId id, Color color)
        {
            RectTransform r = Rect(parent, id + "Sight");
            Place(r, MC, Vector2.zero, new Vector2(400f, 400f));
            r.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            SightArrow a = r.gameObject.AddComponent<SightArrow>();
            a.color = Color.Lerp(color, Color.white, 0.15f);
            a.arc = Img(r, "Arc", Spr("arc"), new Color(0.10f, 0.05f, 0.08f, 0.55f), MC, Vector2.zero, new Vector2(400f, 400f));
            a.filled = Img(r, "Fill", Spr("arc"), a.color, MC, Vector2.zero, new Vector2(400f, 400f));
            a.filled.type = Image.Type.Filled;
            a.filled.fillMethod = Image.FillMethod.Horizontal;
            // Pusat bulatan mata berada di atas lengkung.
            Image disc = Img(r, "Disc", Spr("disc"), Cream, MC, new Vector2(0f, 212f), new Vector2(52f, 52f));
            a.eye = Img(disc.rectTransform, "Eye", Spr("eye"), color, MC, Vector2.zero, new Vector2(38f, 38f));
            return a;
        }

        // ---------- Buku nota ----------

        // Petunjuk pemain baharu, di bawah kad hari.
        private static void BuildTips(RectTransform h, GameHUD hud, GameManager game, DayCycleManager day, PlayerInteraction interaction)
        {
            Image card = Round(h, "Tip", new Color(Cream.r, Cream.g, Cream.b, 0.97f), TL, new Vector2(30f, -176f), new Vector2(500f, 68f));
            HorizontalLayoutGroup row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(18, 26, 8, 8);
            row.spacing = 14f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            Image heart = Img(card.rectTransform, "Heart", Spr("heart"), Crimson, ML, Vector2.zero, new Vector2(30f, 30f));
            LayoutElement fixedSize = heart.gameObject.AddComponent<LayoutElement>();
            fixedSize.preferredWidth = fixedSize.preferredHeight = 30f;
            Image key = Img(card.rectTransform, "Key", Spr("key", 24f), Color.white, ML, Vector2.zero, new Vector2(56f, 52f), true);
            HorizontalLayoutGroup keyRow = key.gameObject.AddComponent<HorizontalLayoutGroup>();
            keyRow.padding = new RectOffset(18, 18, 6, 12);
            keyRow.childControlWidth = keyRow.childControlHeight = true;

            TipCard t = h.parent.gameObject.AddComponent<TipCard>();
            t.gameManager = game;
            t.dayCycle = day;
            t.interaction = interaction;
            t.controller = interaction.controller;
            t.notebook = hud.notebook;
            t.card = card.rectTransform;
            t.group = card.gameObject.AddComponent<CanvasGroup>();
            t.group.blocksRaycasts = false;
            t.key = key.gameObject;
            t.keyText = Txt(key.rectTransform, "Text", _bold, 22, Ink, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(40f, 40f), "Tab");
            t.text = Txt(card.rectTransform, "Text", _bold, 24, Ink, TextAnchor.MiddleLeft, MC, Vector2.zero, new Vector2(300f, 44f), "Tip");
        }

        private static void BuildNotebook(RectTransform h, GameHUD hud, GameManager game, DayCycleManager day, PlayerInteraction interaction, Camera cam, Rect area)
        {
            NotebookMap n = h.gameObject.AddComponent<NotebookMap>();
            hud.notebook = n;
            n.gameManager = game;
            n.dayCycle = day;
            n.interaction = interaction;
            n.mainCamera = cam;
            n.area = area;

            // Petunjuk kekunci di bawah kad masa
            Text t;
            Image hint = Round(h, "NotebookHint", new Color(Ink.r, Ink.g, Ink.b, 0.55f), TR, new Vector2(-24f, -124f), new Vector2(204f, 54f));
            Image key = KeyCap(hint.rectTransform, "Tab", ML, new Vector2(8f, 0f), 74f, out t);
            key.rectTransform.localScale = Vector3.one * 0.8f;
            Txt(hint.rectTransform, "Text", _bold, 22, Cream, TextAnchor.MiddleLeft, ML, new Vector2(84f, 1f), new Vector2(110f, 40f), "Notebook");

            RectTransform panel = Rect(h, "Notebook");
            Stretch(panel);
            n.panel = panel.gameObject;
            RectTransform card = Card(panel, "Card", MC, new Vector2(0f, 10f), new Vector2(1420f, 640f)).rectTransform;
            n.card = card;
            float height = 460f, width = height * area.width / area.height;
            if (width > 760f) { width = 760f; height = width * area.height / area.width; }
            Txt(card, "Title", _display, 40, Ink, TextAnchor.MiddleLeft, TL, new Vector2(64f, -40f), new Vector2(500f, 52f), "Notebook");
            Image frame = Round(card, "Frame", new Color(0.86f, 0.74f, 0.70f), TL, new Vector2(58f, -108f), new Vector2(width + 12f, height + 12f));
            n.map = Rect(frame.rectTransform, "Map").gameObject.AddComponent<RawImage>();
            n.map.raycastTarget = false;
            Place(n.map.rectTransform, MC, Vector2.zero, new Vector2(width, height));
            RectTransform m = n.map.rectTransform;
            n.targetMark = MapMark(m, "Target", "mark_star", Color.white, 46f);
            n.karukoMark = MapMark(m, "Karuko", "mark_girl", Crimson, 42f);
            n.rukaMark = MapMark(m, "Ruka", "mark_girl", Steel, 42f);
            n.playerMark = MapMark(m, "Player", "mark_player", Cream, 40f);

            float x = 58f + width + 50f, w = 1420f - x - 60f;
            Txt(card, "Plan", _bold, 26, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(x, -100f), new Vector2(w, 34f), "The plan");
            n.steps = Txt(card, "Steps", _font, 24, Ink, TextAnchor.UpperLeft, TL, new Vector2(x, -142f), new Vector2(w, 260f), "Steps");
            Txt(card, "Where", _bold, 26, Crimson, TextAnchor.MiddleLeft, BL, new Vector2(x, 150f), new Vector2(w, 34f), "Where I last saw them");
            n.karukoNote = Txt(card, "KarukoNote", _bold, 24, Crimson, TextAnchor.MiddleLeft, BL, new Vector2(x, 108f), new Vector2(w, 34f), "Karuko");
            n.rukaNote = Txt(card, "RukaNote", _bold, 24, Steel, TextAnchor.MiddleLeft, BL, new Vector2(x, 70f), new Vector2(w, 34f), "Ruka");
            panel.gameObject.SetActive(false);
        }

        private static RectTransform MapMark(RectTransform map, string name, string sprite, Color color, float size)
        {
            Image i = Img(map, name, Spr(sprite), color, MC, Vector2.zero, new Vector2(size, size));
            i.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            i.gameObject.AddComponent<CanvasGroup>();
            return i.rectTransform;
        }

        private static RectTransform HideArt(RectTransform root, string name, string sprite)
        {
            Image i = Panel(root, name, Color.white);
            i.sprite = Spr(sprite);
            Stretch(i.rectTransform);
            return i.rectTransform;
        }

        private static SuspicionMeterUI Meter(RectTransform parent, CharacterId id, bool right)
        {
            Color color = id == CharacterId.Karuko ? Crimson : Steel;
            Vector2 corner = right ? BR : BL;
            float s = right ? -1f : 1f;
            RectTransform root = Rect(parent, id + "Meter");
            Place(root, corner, new Vector2(s * 18f, 16f), new Vector2(540f, 150f));
            RectTransform card = Card(root, "Card", corner, new Vector2(s * 56f, 0f), new Vector2(470f, 128f)).rectTransform;
            TextAnchor near = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, far = right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Vector2 top = right ? TR : TL, topFar = right ? TL : TR;

            SuspicionMeterUI m = root.gameObject.AddComponent<SuspicionMeterUI>();
            m.id = id;
            m.calmColor = color;
            Txt(card, "Name", _display, 28, Ink, near, top, new Vector2(s * 108f, -24f), new Vector2(180f, 36f), id.ToString());
            m.status = Txt(card, "Status", _bold, 21, color, far, topFar, new Vector2(-s * 34f, -25f), new Vector2(190f, 34f), "Calm");
            m.fillImage = RoundBar(card, "Bar", color, topFar, new Vector2(-s * 34f, -68f), new Vector2(326f, 22f));
            m.fill = m.fillImage.rectTransform;
            RectTransform bar = (RectTransform)m.fill.parent;
            foreach (float mark in new[] { 0.30f, 0.60f, 0.85f })
            {
                RectTransform tick = Panel(bar, "Tick", new Color(1f, 1f, 1f, 0.75f)).rectTransform;
                tick.anchorMin = new Vector2(mark, 0f);
                tick.anchorMax = new Vector2(mark, 1f);
                tick.sizeDelta = new Vector2(3f, 0f);
                tick.anchoredPosition = Vector2.zero;
            }
            m.delta = Txt(card, "Delta", _display, 34, Color.clear, TextAnchor.MiddleCenter, topFar, new Vector2(-s * 150f, -40f), new Vector2(110f, 44f), "+0");
            LivePortrait face;
            m.chip = FaceDisc(root, "Chip", id, color, corner, Vector2.zero, 150f, out m.chipRing, out face);
            return m;
        }

        // ---------- Alibi ----------

        private static void BuildAlibi(RectTransform root, GameManager game, SuspicionSystem suspicion, AlibiSystem alibi)
        {
            RectTransform holder = Rect(root, "Alibi");
            Stretch(holder);
            AlibiPanel a = holder.gameObject.AddComponent<AlibiPanel>();
            a.gameManager = game;
            a.suspicionSystem = suspicion;
            a.alibiSystem = alibi;

            Image dim = Panel(holder, "Screen", new Color(0.12f, 0.05f, 0.09f, 0.62f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            a.root = dim.gameObject;
            a.dim = dim;
            a.group = dim.gameObject.AddComponent<CanvasGroup>();
            a.portrait = Live(dim.rectTransform, "Portrait", CharacterId.Karuko, PortraitFrame.Bust, BL, Vector2.zero, new Vector2(960f, 1054f), true);
            a.portrait.pokeable = false;
            a.portraitRect = (RectTransform)a.portrait.transform;
            a.rightMark = Spr("check");
            a.wrongMark = Spr("cross");

            RectTransform card = Card(dim.rectTransform, "Card", MR, new Vector2(-70f, 0f), new Vector2(1010f, 690f)).rectTransform;
            a.card = card;
            a.nameTag = Round(card, "Tag", Crimson, TL, new Vector2(48f, 16f), new Vector2(200f, 58f));
            a.nameText = Txt(a.nameTag.rectTransform, "Name", _display, 32, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(190f, 48f), "Karuko");
            a.counter = Txt(card, "Counter", _bold, 23, new Color(Ink.r, Ink.g, Ink.b, 0.65f), TextAnchor.MiddleRight, TR, new Vector2(-56f, -36f), new Vector2(420f, 34f), "She wants an answer");
            a.question = Txt(card, "Question", _font, 34, Ink, TextAnchor.MiddleLeft, TC, new Vector2(0f, -78f), new Vector2(890f, 140f), "Question");
            a.timeFillImage = RoundBar(card, "Time", Crimson, TC, new Vector2(0f, -232f), new Vector2(890f, 16f));
            a.timeFill = a.timeFillImage.rectTransform;
            a.buttons = new Button[3];
            a.buttonTexts = new Text[3];
            a.buttonBacks = new Image[3];
            a.buttonMarks = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                Text label;
                a.buttons[i] = Btn(card, "Choice" + (i + 1), "Answer", new Color(0.97f, 0.89f, 0.86f), Ink, 28, TC, new Vector2(0f, -276f - i * 120f), new Vector2(890f, 104f), out label, "");
                label.font = _font;
                label.alignment = TextAnchor.MiddleLeft;
                Place(label.rectTransform, MC, new Vector2(42f, 1f), new Vector2(730f, 90f));
                a.buttonTexts[i] = label;
                a.buttons[i].GetComponent<UiButton>().burst = false;
                a.buttonBacks[i] = a.buttons[i].GetComponent<Image>();
                a.buttonMarks[i] = Img((RectTransform)a.buttons[i].transform, "Mark", a.rightMark, Color.white, MR, new Vector2(-18f, 0f), new Vector2(58f, 58f));
                Text n;
                KeyCap((RectTransform)a.buttons[i].transform, (i + 1).ToString(), ML, new Vector2(24f, 0f), 54f, out n);
            }
            // Panel disembunyikan supaya Game view kemas semasa menyunting.
            dim.gameObject.SetActive(false);
        }

        // ---------- Menu ----------

        private static void BuildMenus(RectTransform root, GameManager game, SuspicionSystem suspicion, DayCycleManager day)
        {
            RectTransform holder = Rect(root, "Menus");
            Stretch(holder);
            MenuScreens m = holder.gameObject.AddComponent<MenuScreens>();
            m.gameManager = game;
            m.suspicionSystem = suspicion;
            m.dayCycle = day;
            Text t;

            // Tajuk
            RectTransform title = Rect(holder, "Title");
            Stretch(title);
            m.titleScreen = title.gameObject;
            Image art = Panel(title, "Art", Color.white);
            art.sprite = Spr("title_bg");
            Place(art.rectTransform, MC, Vector2.zero, new Vector2(1920f, 1080f));
            AspectRatioFitter cover = art.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 1920f / 1080f;
            m.titleKaruko = Live(art.rectTransform, "Karuko", CharacterId.Karuko, PortraitFrame.Full, TL, new Vector2(556f, 40f), new Vector2(1024f, 1304f), true);
            m.titleRuka = Live(art.rectTransform, "Ruka", CharacterId.Ruka, PortraitFrame.Full, TL, new Vector2(952f, 10f), new Vector2(1024f, 1304f), true);
            DropShadow(m.titleKaruko, 0.32f);
            DropShadow(m.titleRuka, 0.32f);
            RectTransform petals = Rect(title, "Petals");
            Stretch(petals);
            UiPetals fall = petals.gameObject.AddComponent<UiPetals>();
            fall.sprite = Spr("petal");
            fall.quietLeft = -330f;
            fall.colors = new[] { new Color(1f, 0.85f, 0.86f), new Color(1f, 0.76f, 0.79f), new Color(1f, 0.95f, 0.93f) };
            // Benang merah bermula pada hati di atas huruf i, turun di sisi menu, kemudian mengikat enam hati hari.
            Image thread = Thread(title, "Thread", "title_thread", new Vector2(70f, -378f), new Vector2(704f, 600f));
            Image logo = Img(title, "Logo", Spr("logo"), Color.white, TL, new Vector2(70f, -44f), new Vector2(824f, 336f));
            Image beat = Img(logo.rectTransform, "Heart", Spr("charm"), Color.white, TL, Vector2.zero, new Vector2(66f, 66f));
            Pin(beat.rectTransform, new Vector2(450f, -144f));
            beat.gameObject.AddComponent<UiBeat>();
            Color blush = new Color(1f, 0.89f, 0.86f);
            Text tagline = Txt(title, "Tagline", _font, 26, blush, TextAnchor.UpperLeft, TL, new Vector2(150f, -350f), new Vector2(560f, 76f), "Make two rivals best friends in six days.\nDon't get caught.");

            // Butang utama ialah sampul surat dengan meterai lilin.
            m.continueButton = Bare(title, "Continue", new Vector2(150f, -442f), new Vector2(500f, 120f), "");
            RectTransform envelope = (RectTransform)m.continueButton.transform;
            Image paper = Img(envelope, "Envelope", Spr("envelope"), Color.white, MC, Vector2.zero, new Vector2(532f, 152f));
            m.continueButton.targetGraphic = paper;
            m.continueText = Txt(envelope, "Label", _display, 44, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(36f, -16f), new Vector2(350f, 56f), "Continue");
            m.continueSub = Txt(envelope, "Sub", _font, 24, InkSoft, TextAnchor.MiddleLeft, TL, new Vector2(37f, -70f), new Vector2(360f, 34f), "Day 1, The Bookmark");

            m.storyButton = MenuRow(title, "StoryMode", "Story Mode", 31, new Vector2(150f, -582f), new Vector2(330f, 60f), 330f, Cream, Cream, Crimson, "");
            m.specialButton = MenuRow(title, "SpecialMode", "Special Mode", 31, new Vector2(150f, -646f), new Vector2(330f, 60f), 330f, new Color(1f, 0.75f, 0.80f), Cream, new Color(0.93f, 0.42f, 0.55f), "");
            Img((RectTransform)m.specialButton.transform, "Heart", Spr("heart"), new Color(1f, 0.55f, 0.65f), ML, new Vector2(238f, 0f), new Vector2(28f, 28f));
            m.titleSettingsButton = MenuRow(title, "Settings", "Settings", 25, new Vector2(150f, -714f), new Vector2(152f, 48f), 152f, blush, Cream, Crimson, "ui_click");
            m.creditsButton = MenuRow(title, "Credits", "Credits", 25, new Vector2(302f, -714f), new Vector2(142f, 48f), 142f, blush, Cream, Crimson, "ui_click");
            m.quitButton = MenuRow(title, "Quit", "Quit", 25, new Vector2(444f, -714f), new Vector2(110f, 48f), 110f, blush, Cream, Crimson, "ui_back");

            Text choose = m.dayHint = Txt(title, "Days", _bold, 25, blush, TextAnchor.MiddleLeft, TL, new Vector2(152f, -788f), new Vector2(520f, 36f), "Choose a day");
            m.dayTitles = new[] { "The Bookmark", "Her Favourite Song", "A Note From Nobody", "Two Boxes of Cake", "Same Time, Same Place", "The Surprise" };
            m.dayButtons = new Button[6];
            m.dayLocks = new GameObject[6];
            m.dayNumbers = new Text[6];
            m.dayHearts = new Image[6];
            m.dayGloss = new GameObject[6];
            m.dayColors = new Color[6];
            for (int i = 0; i < 6; i++)
            {
                m.dayColors[i] = i == 5 ? new Color(0.62f, 0.42f, 0.72f) : i % 2 == 0 ? new Color(0.86f, 0.24f, 0.34f) : new Color(0.27f, 0.51f, 0.84f);
                m.dayButtons[i] = Bare(title, "Day" + (i + 1), new Vector2(146f + i * 84f, -836f), new Vector2(86f, 86f), "ui_click");
                RectTransform day6 = (RectTransform)m.dayButtons[i].transform;
                Vector2 full = new Vector2(86f, 86f);
                m.dayButtons[i].targetGraphic = Img(day6, "Rim", Spr("heart_rim"), Color.white, MC, Vector2.zero, full);
                m.dayHearts[i] = Img(day6, "Fill", Spr("heart_fill"), m.dayColors[i], MC, Vector2.zero, full);
                m.dayGloss[i] = Img(day6, "Gloss", Spr("heart_gloss"), Color.white, MC, Vector2.zero, full).gameObject;
                m.dayNumbers[i] = Txt(day6, "Number", _bold, 32, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 3f), full, (i + 1).ToString());
                m.dayLocks[i] = Img(day6, "Lock", Spr("lock"), new Color(1f, 1f, 1f, 0.75f), MC, new Vector2(0f, 4f), new Vector2(28f, 28f)).gameObject;
            }
            Charm(title, 112f, thread, m.continueButton, m.storyButton, m.specialButton, m.titleSettingsButton, m.creditsButton, m.quitButton);

            // Mesej telefon daripada gadis yang dibawa keluar dalam Special Mode.
            RectTransform note = Card(title, "Note", TR, new Vector2(-40f, -40f), new Vector2(560f, 170f)).rectTransform;
            m.note = note.gameObject;
            m.noteHeart = Img(note, "Heart", Spr("heart"), Crimson, ML, new Vector2(34f, 0f), new Vector2(62f, 62f));
            m.noteFrom = Txt(note, "From", _bold, 26, Ink, TextAnchor.MiddleLeft, TL, new Vector2(116f, -28f), new Vector2(380f, 34f), "Karuko");
            m.noteText = Txt(note, "Text", _font, 23, Ink, TextAnchor.UpperLeft, TL, new Vector2(116f, -64f), new Vector2(404f, 80f), "");
            Intro(note.gameObject, new Vector2(620f, 0f), note);
            Txt(title, "Hint", _font, 22, new Color(1f, 0.90f, 0.88f, 0.65f), TextAnchor.MiddleLeft, BL, new Vector2(152f, 34f), new Vector2(500f, 30f), "Press Space to play. Tap a girl to say hi.");
            m.creditText = Txt(title, "VoiceCredit", _bold, 21, new Color(1f, 1f, 1f, 0.75f), TextAnchor.LowerRight, BR, new Vector2(-28f, 18f), new Vector2(900f, 28f), "");
            Intro(m.titleScreen, new Vector2(-90f, 0f), logo, tagline, m.continueButton, m.storyButton, m.specialButton, m.titleSettingsButton, m.creditsButton, m.quitButton, choose,
                m.dayButtons[0], m.dayButtons[1], m.dayButtons[2], m.dayButtons[3], m.dayButtons[4], m.dayButtons[5]);

            // Kad hari
            RectTransform card = StoryCard(holder, "DayScreen", out m.dayScreen, out m.dayArt, out m.dayPortraitA, out m.dayPortraitB);
            m.dayLabel = Txt(card, "Label", _bold, 30, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(590f, -58f), new Vector2(400f, 38f), "Day 1");
            m.dayTitle = Txt(card, "Title", _display, 54, Ink, TextAnchor.MiddleLeft, TL, new Vector2(588f, -96f), new Vector2(760f, 70f), "The Bookmark");
            m.dayBody = Txt(card, "Body", _font, 27, Ink, TextAnchor.UpperLeft, TL, new Vector2(590f, -184f), new Vector2(740f, 340f), "Story");
            string[,] keys = { { "WASD", "Move" }, { "Ctrl", "Sneak" }, { "E", "Interact" }, { "Tab", "Notebook" } };
            float[] widths = { 104f, 84f, 54f, 76f }, texts = { 74f, 88f, 104f, 120f };
            float x = 590f;
            for (int i = 0; i < 4; i++)
            {
                KeyCap(card, keys[i, 0], BL, new Vector2(x, 164f), widths[i], out t);
                Txt(card, "KeyText", _font, 22, Ink, TextAnchor.MiddleLeft, BL, new Vector2(x + widths[i] + 9f, 170f), new Vector2(texts[i] + 10f, 40f), keys[i, 1]);
                x += widths[i] + texts[i] + 14f;
            }
            m.startButton = Btn(card, "Start", "Start the day", Crimson, Cream, 31, BL, new Vector2(590f, 58f), new Vector2(330f, 80f), out t, "");
            Fancy(m.startButton);
            Txt(card, "Space", _font, 22, new Color(Ink.r, Ink.g, Ink.b, 0.6f), TextAnchor.MiddleLeft, BL, new Vector2(944f, 80f), new Vector2(300f, 36f), "or press Space");
            m.dayBackButton = MenuRow(card, "Back", "Title", 24, new Vector2(1236f, -40f), new Vector2(126f, 46f), 126f, InkSoft, Cream, new Color(0.90f, 0.36f, 0.48f), "ui_back");
            Intro(m.dayScreen, new Vector2(0f, -46f), card, m.dayLabel, m.dayTitle, m.dayBody, m.startButton);

            // Keputusan
            card = StoryCard(holder, "EndScreen", out m.endScreen, out m.endArt, out m.endPortraitA, out m.endPortraitB);
            m.endTitle = Txt(card, "Title", _display, 60, Ink, TextAnchor.MiddleLeft, TL, new Vector2(588f, -80f), new Vector2(760f, 78f), "Day complete");
            m.endBody = Txt(card, "Body", _font, 29, Ink, TextAnchor.UpperLeft, TL, new Vector2(590f, -184f), new Vector2(740f, 200f), "Text");
            RectTransform bond = Rect(card, "Bond");
            Place(bond, BL, new Vector2(590f, 190f), new Vector2(740f, 110f));
            m.endBond = bond.gameObject;
            m.endBondText = Txt(bond, "Text", _bold, 28, Ink, TextAnchor.MiddleLeft, TL, new Vector2(0f, 0f), new Vector2(400f, 36f), "Bond 15%");
            BondBar(bond, MC, new Vector2(0f, -22f), new Vector2(640f, 28f), out m.endBondLeft, out m.endBondRight);
            m.nextButton = Btn(card, "Next", "Next day", Crimson, Cream, 31, BL, new Vector2(590f, 58f), new Vector2(330f, 80f), out m.nextText, "ui_start");
            m.replayButton = Btn(card, "Replay", "Replay", new Color(0.95f, 0.86f, 0.83f), Ink, 27, BL, new Vector2(944f, 58f), new Vector2(200f, 80f), out t);
            Fancy(m.nextButton);
            Fancy(m.replayButton);
            Intro(m.endScreen, new Vector2(0f, -46f), card, m.endTitle, m.endBody, bond, m.nextButton, m.replayButton);

            BuildPause(holder, m);

            // Tetapan: bunyi dan tetikus di kiri, pilihan permainan di kanan.
            RectTransform settings = DimScreen(holder, "Settings", out m.settingsScreen);
            card = Letter(settings, "letter_wide", MC, Vector2.zero, new Vector2(1480f, 790f), 0f);
            Text head = Txt(card, "Title", _display, 66, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(80f, -52f), new Vector2(600f, 84f), "Settings");
            Image line = Img(card, "Thread", Spr("thread_line"), Color.white, TC, new Vector2(0f, -142f), new Vector2(1320f, 44f));
            m.musicSlider = SettingRow(card, "Music", -216f, out m.musicValue);
            m.sfxSlider = SettingRow(card, "Sounds", -308f, out m.sfxValue);
            m.voiceSlider = SettingRow(card, "Voices", -400f, out m.voiceValue);
            m.sensitivitySlider = SettingRow(card, "Mouse speed", -492f, out m.sensitivityValue);
            m.difficultyChoice = ChoiceRow(card, "Difficulty", -216f, "Easy", "Normal");
            m.qualityChoice = ChoiceRow(card, "Graphics", -308f, "Low", "Medium", "High");
            m.screenChoice = ChoiceRow(card, "Screen", -400f, "Full screen", "Window");
            m.swayChoice = ChoiceRow(card, "Walking sway", -492f, "On", "Off");
            m.settingsNote = Txt(card, "Note", _font, 23, InkSoft, TextAnchor.MiddleCenter, TC, new Vector2(0f, -570f), new Vector2(1300f, 40f), "");
            m.settingsBackButton = Btn(card, "Back", "Done", Crimson, Cream, 31, BC, new Vector2(0f, 58f), new Vector2(330f, 84f), out t, "ui_back");
            Fancy(m.settingsBackButton);
            Intro(m.settingsScreen, new Vector2(0f, -40f), card, head, line);

            BuildModeScreen(holder, m);
            BuildCredits(holder, m);

            m.fade = Panel(holder, "Fade", Color.clear);
            Stretch(m.fade.rectTransform);
            foreach (GameObject g in new[] { m.titleScreen, m.dayScreen, m.endScreen, m.pauseScreen, m.settingsScreen, m.modeScreen, m.creditsScreen, m.fade.gameObject }) g.SetActive(false);
        }

        // Pilihan kesukaran sebelum Story Mode bermula.
        private static void BuildModeScreen(RectTransform holder, MenuScreens m)
        {
            RectTransform dim = DimScreen(holder, "ModeScreen", out m.modeScreen);
            RectTransform card = Letter(dim, "letter_settings", MC, Vector2.zero, new Vector2(940f, 760f), -1.2f);
            Text head = Txt(card, "Title", _display, 54, Crimson, TextAnchor.MiddleCenter, TC, new Vector2(0f, -58f), new Vector2(820f, 76f), "How do you want to play?");
            Image line = Img(card, "Thread", Spr("thread_line"), Color.white, TC, new Vector2(0f, -136f), new Vector2(760f, 44f));
            m.easyButton = ModeCard(card, "Easy", "Enjoy the story. They get suspicious slowly,\nand you have more time.", "1", Steel, -206f);
            m.normalButton = ModeCard(card, "Normal", "The full challenge. They notice quickly,\nand the clock is strict.", "2", Crimson, -392f);
            Txt(card, "Hint", _font, 23, InkSoft, TextAnchor.MiddleCenter, BC, new Vector2(0f, 120f), new Vector2(800f, 34f), "You can change this any time in Settings.");
            m.modeBackButton = MenuRow(card, "Back", "Back", 26, new Vector2(400f, -654f), new Vector2(140f, 50f), 140f, Ink, Cream, new Color(0.90f, 0.36f, 0.48f), "ui_back");
            Intro(m.modeScreen, new Vector2(0f, -46f), card, head, line, m.easyButton, m.normalButton);
        }

        private static Button ModeCard(RectTransform card, string label, string text, string key, Color color, float y)
        {
            Text t;
            Button b = Btn(card, label, "", color, Cream, 40, TC, new Vector2(0f, y), new Vector2(780f, 162f), out t, "ui_click");
            Fancy(b);
            RectTransform r = (RectTransform)b.transform;
            Txt(r, "Name", _display, 46, Cream, TextAnchor.MiddleLeft, TL, new Vector2(40f, -20f), new Vector2(500f, 58f), label);
            Txt(r, "Text", _font, 25, new Color(1f, 0.95f, 0.92f), TextAnchor.UpperLeft, TL, new Vector2(42f, -78f), new Vector2(640f, 72f), text);
            KeyHint(b, key, 54f, 30f);
            return b;
        }

        // Kredit di tengah, Karuko di kiri dan Ruka di kanan.
        private static void BuildCredits(RectTransform holder, MenuScreens m)
        {
            RectTransform screen = DimScreen(holder, "Credits", out m.creditsScreen);
            screen.GetComponent<Image>().color = new Color(0.11f, 0.045f, 0.09f, 1f);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 7; j++)
                    Img(screen, "Heart", Spr("heart"), new Color(0.78f, 0.20f, 0.29f, 0.13f), i == 0 ? BL : BR, new Vector2((i == 0 ? 1f : -1f) * (40f + (j % 2) * 250f), 60f + j * 150f), new Vector2(64f, 64f));
            Live(screen, "Karuko", CharacterId.Karuko, PortraitFrame.Full, BL, new Vector2(-210f, -330f), new Vector2(880f, 1121f), true);
            Live(screen, "Ruka", CharacterId.Ruka, PortraitFrame.Full, BR, new Vector2(210f, -330f), new Vector2(880f, 1121f), true);

            RectTransform view = Rect(screen, "Viewport");
            Place(view, MC, new Vector2(0f, 34f), new Vector2(860f, 960f));
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(view, "Content");
            Place(content, TC, Vector2.zero, new Vector2(860f, 100f));
            CreditsRoll roll = screen.gameObject.AddComponent<CreditsRoll>();
            roll.script = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/UI/credits.txt");
            roll.viewport = view;
            roll.content = content;
            roll.display = _display;
            roll.bold = _bold;
            roll.normal = _font;

            Text t;
            m.creditsBackButton = Btn(screen, "Back", "Back", Crimson, Cream, 28, TL, new Vector2(48f, -40f), new Vector2(170f, 66f), out t, "ui_back");
            Fancy(m.creditsBackButton);
            Txt(screen, "Hint", _font, 22, new Color(1f, 0.90f, 0.88f, 0.55f), TextAnchor.MiddleCenter, BC, new Vector2(0f, 22f), new Vector2(800f, 30f), "Scroll or hold Space to move faster. Esc to go back.");
        }

        // ---------- Bahagian menu gaya surat cinta ----------

        // Letak mengikut pusat, bukan penjuru, supaya boleh berpusing dan berdegup di tempatnya.
        private static void Pin(RectTransform r, Vector2 centre)
        {
            r.pivot = MC;
            r.anchoredPosition = centre;
        }

        private static void DropShadow(Component graphic, float strength)
        {
            Shadow s = graphic.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.16f, 0.04f, 0.10f, strength);
            s.effectDistance = new Vector2(16f, -12f);
        }

        // Butang tanpa rupa: hanya kawasan sentuhan. Lukisannya ditambah oleh pemanggil.
        private static Button Bare(RectTransform parent, string name, Vector2 pos, Vector2 size, string sound)
        {
            Image hit = Panel(parent, name, Color.clear);
            hit.raycastTarget = true;
            Place(hit.rectTransform, TL, pos, size);
            Button b = hit.gameObject.AddComponent<Button>();
            ColorBlock c = b.colors;
            c.highlightedColor = new Color(1f, 0.95f, 0.93f);
            c.pressedColor = new Color(0.90f, 0.82f, 0.80f);
            c.disabledColor = new Color(0.72f, 0.60f, 0.65f, 1f);
            b.colors = c;
            Navigation none = b.navigation;
            none.mode = Navigation.Mode.None;
            b.navigation = none;
            hit.gameObject.AddComponent<UiButton>().clickSound = sound;
            return b;
        }

        // Baris menu: teks sahaja, dan reben terbuka di belakangnya apabila disentuh.
        private static Button MenuRow(RectTransform parent, string name, string label, int size, Vector2 pos, Vector2 area, float ribbonWidth, Color rest, Color hot, Color ribbon, string sound)
        {
            Button b = Bare(parent, name, pos, area, sound);
            RectTransform r = (RectTransform)b.transform;
            Image band = Img(r, "Ribbon", Spr("ribbon", 26f), ribbon, ML, Vector2.zero, new Vector2(ribbonWidth, area.y), true);
            b.targetGraphic = band;
            UiButton feel = b.GetComponent<UiButton>();
            feel.hoverScale = 1.02f;
            UiRibbonRow row = b.gameObject.AddComponent<UiRibbonRow>();
            row.ribbon = band.rectTransform;
            row.label = Txt(r, "Label", _bold, size, rest, TextAnchor.MiddleLeft, ML, new Vector2(22f, 1f), new Vector2(area.x - 24f, area.y - 6f), label);
            row.rest = rest;
            row.hot = hot;
            row.slide = size < 28 ? 4f : 10f;
            return b;
        }

        private static Image Thread(RectTransform parent, string name, string sprite, Vector2 pos, Vector2 size)
        {
            Image i = Img(parent, name, Spr(sprite), Color.white, TL, pos, size);
            i.preserveAspect = false;
            i.type = Image.Type.Filled;
            i.fillMethod = Image.FillMethod.Vertical;
            i.fillOrigin = (int)Image.OriginVertical.Top;
            return i;
        }

        private static void Charm(RectTransform parent, float x, Image thread, params Button[] stops)
        {
            Image heart = Img(parent, "Charm", Spr("charm"), Color.white, TL, Vector2.zero, new Vector2(72f, 72f));
            Pin(heart.rectTransform, new Vector2(x, 0f));
            UiCharm c = heart.gameObject.AddComponent<UiCharm>();
            c.thread = thread;
            c.stops = System.Array.ConvertAll(stops, b => b.GetComponent<UiButton>());
        }

        // Butang utama: tepi timbul, bukan segi empat rata.
        private static void Fancy(Button b)
        {
            Image i = (Image)b.targetGraphic;
            i.sprite = Spr("button", 30f);
        }

        // Kertas surat dengan jalur mel udara. Gambarnya lebih besar sedikit kerana ada bayang.
        private static RectTransform Letter(RectTransform parent, string sprite, Vector2 anchor, Vector2 pos, Vector2 size, float tilt)
        {
            RectTransform r = Rect(parent, "Letter");
            Place(r, anchor, pos, size);
            r.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Img(r, "Paper", Spr(sprite), Color.white, MC, Vector2.zero, size + new Vector2(60f, 60f));
            return r;
        }

        private static Image Stamp(RectTransform letter, string sprite, float mark, out Text small, out Text big)
        {
            Img(letter, "Postmark", Spr("postmark"), Color.white, TR, new Vector2(-104f, -70f), new Vector2(208f, 112f) * mark);
            Image s = Img(letter, "Stamp", Spr(sprite), Color.white, TR, new Vector2(-34f, -40f), new Vector2(154f, 180f));
            small = Txt(s.rectTransform, "Small", _bold, 19, Crimson, TextAnchor.MiddleCenter, MC, new Vector2(0f, 21f), new Vector2(80f, 26f), "Day");
            big = Txt(s.rectTransform, "Big", _display, 40, Crimson, TextAnchor.MiddleCenter, MC, new Vector2(0f, -9f), new Vector2(80f, 46f), "1");
            return s;
        }

        private static Button BigChoice(RectTransform letter, string name, string label, Color color, Vector2 pos, Vector2 size)
        {
            Text t;
            Button b = Btn(letter, name, label, color, Cream, 38, TL, pos, size, out t);
            Fancy(b);
            t.font = _display;
            t.alignment = TextAnchor.MiddleLeft;
            Place(t.rectTransform, ML, new Vector2(34f, 4f), new Vector2(size.x - 150f, size.y - 12f));
            return b;
        }

        private static void KeyHint(Button b, string key, float width, float right)
        {
            Text t;
            Image k = KeyCap((RectTransform)b.transform, key, MR, new Vector2(-right, 0f), width, out t);
            k.rectTransform.localScale = Vector3.one * 0.86f;
        }

        // Peringatan kekunci, dua lajur. Pulangkan teksnya supaya boleh ditukar mengikut scene.
        private static Text[] ControlsGrid(RectTransform letter, float top, float column, string[,] keys)
        {
            Txt(letter, "ControlsTitle", _display, 30, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(66f, top), new Vector2(300f, 38f), "Controls");
            Text[] texts = new Text[keys.GetLength(0)];
            for (int i = 0; i < texts.Length; i++)
            {
                Text t;
                string key = keys[i, 0];
                float x = 66f + (i % 2) * column, y = top - 46f - (i / 2) * 49f;
                float width = key.Length <= 1 ? 54f : 34f + key.Length * 14f;
                const float shrink = 0.80f;
                Image k = KeyCap(letter, key, TL, new Vector2(x, y), width, out t);
                k.rectTransform.localScale = Vector3.one * shrink;
                texts[i] = Txt(letter, "Control", _font, 23, Ink, TextAnchor.MiddleLeft, TL, new Vector2(x + 100f, y), new Vector2(column - 100f, 42f), keys[i, 1]);
            }
            return texts;
        }

        // Jeda: surat di kiri, dan gadis hari ini menunggu di kanan.
        private static void BuildPause(RectTransform holder, MenuScreens m)
        {
            RectTransform pause = DimScreen(holder, "Pause", out m.pauseScreen);
            Image dim = pause.GetComponent<Image>();
            dim.sprite = Spr("pause_dim");
            dim.color = Color.white;

            // Panel warna sentiasa setinggi skrin, walaupun nisbah skrin bukan 16:9.
            RectTransform side = Rect(pause, "Side");
            side.anchorMin = BR;
            side.anchorMax = TR;
            side.pivot = MR;
            side.sizeDelta = new Vector2(960f, 0f);
            AspectRatioFitter fit = side.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = 960f / 1080f;
            m.pauseSide = Panel(side, "Colour", Crimson);
            m.pauseSide.sprite = Spr("pause_side");
            Stretch(m.pauseSide.rectTransform);
            Image lace = Panel(side, "Lace", Color.white);
            lace.sprite = Spr("pause_lace");
            Stretch(lace.rectTransform);
            m.pausePortraitB = Live(side, "PortraitB", CharacterId.Ruka, PortraitFrame.Full, BL, new Vector2(178f, -330f), new Vector2(1024f, 1304f), false);
            m.pausePortraitA = Live(side, "PortraitA", CharacterId.Karuko, PortraitFrame.Full, BL, new Vector2(50f, -284f), new Vector2(1024f, 1304f), false);
            foreach (LivePortrait p in new[] { m.pausePortraitA, m.pausePortraitB }) { p.followCursor = true; DropShadow(p, 0.32f); }

            RectTransform say = Rect(side, "Say");
            Place(say, TL, new Vector2(-70f, -96f), new Vector2(450f, 144f));
            Img(say, "Tail", Spr("bubble_tail"), Color.white, BR, new Vector2(-34f, -28f), new Vector2(60f, 45f));
            Img(say, "Back", Spr("bubble", 40f), Color.white, MC, Vector2.zero, new Vector2(450f, 144f), true);
            m.pauseSpeakerTag = Round(say, "Tag", Crimson, TL, new Vector2(38f, 12f), new Vector2(128f, 40f));
            m.pauseSpeakerTag.pixelsPerUnitMultiplier = 1.5f;
            m.pauseSpeaker = Txt(m.pauseSpeakerTag.rectTransform, "Name", _bold, 22, Cream, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(120f, 32f), "Karuko");
            m.pauseLine = Txt(say, "Line", _bold, 27, Ink, TextAnchor.MiddleLeft, MC, new Vector2(4f, -2f), new Vector2(374f, 80f), "Where are you going, darling?");
            Intro(side.gameObject, new Vector2(260f, 0f), side, say);

            RectTransform letter = Letter(pause, "letter_pause", ML, new Vector2(140f, 0f), new Vector2(700f, 960f), 1.6f);
            m.stamps = new[] { Spr("stamp_karuko"), Spr("stamp_ruka"), Spr("stamp_both") };
            m.pauseStamp = Stamp(letter, "stamp_karuko", 1f, out m.pauseDayWord, out m.pauseDayNumber);
            Txt(letter, "Title", _display, 80, Crimson, TextAnchor.MiddleLeft, TL, new Vector2(64f, -56f), new Vector2(420f, 100f), "Paused");
            m.pauseDay = Txt(letter, "Day", _bold, 27, Ink, TextAnchor.MiddleLeft, TL, new Vector2(67f, -158f), new Vector2(420f, 36f), "The Bookmark");
            m.pauseObjective = Txt(letter, "Objective", _font, 26, InkSoft, TextAnchor.UpperLeft, TL, new Vector2(67f, -212f), new Vector2(566f, 76f), "Objective");
            Img(letter, "Clock", Spr("clock"), Crimson, TL, new Vector2(66f, -302f), new Vector2(30f, 30f));
            m.pauseTime = Txt(letter, "Time", _bold, 24, Ink, TextAnchor.MiddleLeft, TL, new Vector2(104f, -300f), new Vector2(150f, 34f), "3:05 left");
            Img(letter, "Heart", Spr("heart"), Crimson, TL, new Vector2(256f, -302f), new Vector2(30f, 30f));
            m.pauseBond = Txt(letter, "Bond", _bold, 24, Ink, TextAnchor.MiddleLeft, TL, new Vector2(296f, -300f), new Vector2(200f, 34f), "Bond 15%");
            Image thread = Thread(letter, "Thread", "pause_thread", new Vector2(30f, -338f), new Vector2(640f, 350f));

            Color pink = new Color(0.90f, 0.36f, 0.48f);
            m.resumeButton = BigChoice(letter, "Resume", "Resume", Crimson, new Vector2(82f, -388f), new Vector2(560f, 88f));
            m.restartButton = MenuRow(letter, "Restart", "Restart the day", 30, new Vector2(82f, -490f), new Vector2(560f, 60f), 380f, Ink, Cream, pink, "ui_click");
            m.pauseSettingsButton = MenuRow(letter, "Settings", "Settings", 30, new Vector2(82f, -558f), new Vector2(560f, 60f), 380f, Ink, Cream, pink, "ui_click");
            m.toTitleButton = MenuRow(letter, "ToTitle", "Back to title", 30, new Vector2(82f, -626f), new Vector2(560f, 60f), 380f, Ink, Cream, pink, "ui_back");
            KeyHint(m.resumeButton, "Esc", 74f, 18f);
            KeyHint(m.restartButton, "R", 54f, 18f);
            KeyHint(m.toTitleButton, "T", 54f, 18f);
            Charm(letter, 48f, thread, m.resumeButton, m.restartButton, m.pauseSettingsButton, m.toTitleButton);
            m.pauseKeyTexts = ControlsGrid(letter, -700f, 304f, new[,]
            {
                { "WASD", "Walk" }, { "Mouse", "Look around" },
                { "Ctrl", "Sneak quietly" }, { "Tab", "Notebook" },
                { "E", "Take or hide" }, { "Hold E", "Put it in place" },
                { "1 2 3", "Answer her" }, { "Esc", "Pause" }
            });
            Intro(m.pauseScreen, new Vector2(-70f, 0f), letter, m.resumeButton, m.restartButton, m.pauseSettingsButton, m.toTitleButton);
        }

        private static RectTransform DimScreen(RectTransform parent, string name, out GameObject screen)
        {
            Image dim = Panel(parent, name, new Color(0.14f, 0.06f, 0.11f, 0.66f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            screen = dim.gameObject;
            return dim.rectTransform;
        }

        // Kad besar dengan potret di kiri dan teks di kanan.
        private static RectTransform StoryCard(RectTransform parent, string name, out GameObject screen, out Image art, out LivePortrait portraitA, out LivePortrait portraitB)
        {
            RectTransform dim = DimScreen(parent, name, out screen);
            RectTransform card = Card(dim, "Card", MC, Vector2.zero, new Vector2(1410f, 800f)).rectTransform;
            art = Round(card, "Art", Crimson, ML, new Vector2(38f, 4f), new Vector2(510f, 706f));
            art.gameObject.AddComponent<Mask>();
            RectTransform a = art.rectTransform;
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 7; j++)
                    Img(a, "Heart", Spr("heart"), new Color(1f, 1f, 1f, 0.10f), BL, new Vector2(18f + i * 104f + (j % 2) * 52f, 14f + j * 102f), new Vector2(38f, 38f));
            portraitA = Live(a, "PortraitA", CharacterId.Karuko, PortraitFrame.Bust, BC, new Vector2(0f, -10f), new Vector2(610f, 670f), true);
            portraitB = Live(a, "PortraitB", CharacterId.Ruka, PortraitFrame.Bust, BC, new Vector2(105f, -60f), new Vector2(610f, 670f), true);
            return card;
        }

        private static Slider SettingRow(RectTransform card, string label, float y, out Text value)
        {
            Txt(card, label, _bold, 28, Ink, TextAnchor.MiddleLeft, TL, new Vector2(78f, y), new Vector2(220f, 50f), label);
            value = Txt(card, label + "Value", _bold, 26, Ink, TextAnchor.MiddleRight, TL, new Vector2(620f, y), new Vector2(90f, 50f), "70%");
            RectTransform r = Rect(card, label + "Slider");
            Place(r, TL, new Vector2(282f, y - 5f), new Vector2(330f, 40f));
            Slider s = r.gameObject.AddComponent<Slider>();
            Image hit = Panel(r, "Hit", Color.clear);
            hit.raycastTarget = true;
            Stretch(hit.rectTransform);
            Image fill = RoundBar(r, "Track", Crimson, MC, Vector2.zero, new Vector2(330f, 18f));
            RectTransform area = Rect(r, "HandleArea");
            Stretch(area);
            area.offsetMin = new Vector2(16f, 0f);
            area.offsetMax = new Vector2(-16f, 0f);
            Image handle = Img(area, "Handle", Spr("heart"), Crimson, MC, Vector2.zero, new Vector2(48f, 48f));
            handle.raycastTarget = true;
            handle.preserveAspect = true;
            handle.rectTransform.sizeDelta = new Vector2(48f, 8f);
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            Navigation none = s.navigation;
            none.mode = Navigation.Mode.None;
            s.navigation = none;
            s.value = 0.7f;
            return s;
        }

        // Pilihan sebaris di lajur kanan tetapan.
        private static UiChoice ChoiceRow(RectTransform card, string label, float y, params string[] options)
        {
            Txt(card, label, _bold, 28, Ink, TextAnchor.MiddleLeft, TL, new Vector2(778f, y), new Vector2(220f, 50f), label);
            const float width = 410f, height = 56f;
            Image back = Round(card, label + "Choice", Track, TL, new Vector2(990f, y + 3f), new Vector2(width, height));
            RectTransform r = back.rectTransform;
            UiChoice c = r.gameObject.AddComponent<UiChoice>();
            float cell = width / options.Length;
            Image marker = Round(r, "Marker", Crimson, ML, Vector2.zero, new Vector2(cell - 8f, height - 8f));
            c.marker = marker.rectTransform;
            c.buttons = new Button[options.Length];
            c.labels = new Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                Button b = Bare(r, options[i], Vector2.zero, new Vector2(cell - 8f, height - 8f), "ui_click");
                Place((RectTransform)b.transform, ML, new Vector2(4f + i * cell, 0f), new Vector2(cell - 8f, height - 8f));
                UiButton feel = b.GetComponent<UiButton>();
                feel.hoverScale = 1.02f;
                feel.burst = false;
                c.buttons[i] = b;
                c.labels[i] = Txt((RectTransform)b.transform, "Label", _bold, 24, InkSoft, TextAnchor.MiddleCenter, MC, new Vector2(0f, 1f), new Vector2(cell - 8f, height - 10f), options[i]);
            }
            return c;
        }

        // ---------- Audio ----------

        private static GameAudio BuildAudio(GameObject target)
        {
            GameAudio a = target.AddComponent<GameAudio>();
            a.titleMusic = Music("title");
            a.karukoMusic = Music("karuko");
            a.rukaMusic = Music("ruka");
            a.finaleMusic = Music("finale");
            a.endingMusic = Music("ending");
            a.tensionLayer = Music("tension");
            a.winJingle = Music("win");
            a.loseJingle = Music("lose");
            List<AudioClip> sounds = new List<AudioClip>();
            foreach (string file in Directory.GetFiles(Root + "/Audio/Sfx", "*.wav"))
                sounds.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(file.Replace('\\', '/')));
            a.sounds = sounds.ToArray();
            a.voiceBank = AssetDatabase.LoadAssetAtPath<VoiceBank>(VoiceRecorder.BankPath);
            a.roomTone = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Sfx/room_tone.wav");
            return a;
        }

        private static AudioClip Music(string name)
        {
            string path = Root + "/Audio/Music/" + name + ".ogg";
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming || !importer.loadInBackground)
            {
                // Lagu panjang distrim supaya tidak menggunakan banyak memori.
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                importer.defaultSampleSettings = s;
                importer.loadInBackground = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
