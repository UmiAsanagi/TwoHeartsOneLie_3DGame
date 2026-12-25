using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts.EditorTools
{
    // Hari 5, separuh pertama: bilik darjah 2-B selepas waktu sekolah. Ruka bertugas membersihkan kelas.
    public static partial class HouseSceneBuilder
    {
        private const string SchoolPath = Root + "/Scenes/DayScene_School.unity";

        private enum PlayPlace { House, Cafe, School }

        private static readonly Vector3 MyDesk = new Vector3(-2.6f, 0.7185f, 5.8f), RukaDesk = new Vector3(1.92f, 0.7185f, 1.3f);

        private static Light BuildSchoolRoom(out Transform lights)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            Dictionary<string, Transform> boxes = LoadColliders(SchoolFolder + "/Classroom.boxes.txt", "SchoolColliders");
            GameObject model = PlaceModel(SchoolFolder, "Classroom", SchoolFolder, "ClassroomModel");
            // Dinding hanya sekeping, jadi kedua-dua mukanya perlu menghalang matahari.
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) if (r.name.Contains("Shell")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

            ShadowBlock("Roof", new Vector3(0f, 3.22f, 2.3f), new Vector3(15f, 0.40f, 10.6f));
            ShadowBlock("BeamAbove", new Vector3(0f, 2.86f, 7.10f), new Vector3(9.8f, 0.55f, 0.34f));
            ShadowBlock("SillBelow", new Vector3(0f, 0.44f, 7.10f), new Vector3(9.8f, 0.90f, 0.30f));
            foreach (float x in new[] { -4.80f, 4.80f }) ShadowBlock("Side", new Vector3(x, 1.5f, 3.5f), new Vector3(0.36f, 3.2f, 7.4f));
            ShadowBlock("Inner", new Vector3(0f, 2.62f, -0.05f), new Vector3(14f, 0.90f, 0.10f));

            HidingSpot locker = boxes["HideLocker"].gameObject.AddComponent<HidingSpot>();
            locker.prompt = "[E] Hide in the cleaning locker";
            locker.hideAnchor = Marker(locker.transform, "HideAnchor", -3.83f, 0.02f, 0.52f, 82f);
            locker.exitAnchor = Marker(locker.transform, "ExitAnchor", -3.42f, 0.05f, 0.82f, 70f);
            HidingSpot curtain = boxes["HideCurtain"].gameObject.AddComponent<HidingSpot>();
            curtain.prompt = "[E] Hide behind the curtain";
            curtain.overlay = 1;
            curtain.hideAnchor = Marker(curtain.transform, "HideAnchor", 4.18f, 0.02f, 6.58f, 208f);
            curtain.exitAnchor = Marker(curtain.transform, "ExitAnchor", 3.52f, 0.05f, 6.50f, 235f);

            lights = new GameObject("Lights").transform;
            Light sun = Sun(new Color(1f, 0.66f, 0.42f), 1.25f, new Vector3(25f, 196f, 0f));
            sun.transform.SetParent(lights, true);
            sun.shadowStrength = 0.8f;
            // Pantulan cahaya senja dari lantai, dan koridor yang lebih sejuk.
            Light main = PointLight(lights, "Light_Class", 0f, 1.9f, 4.2f, new Color(1f, 0.78f, 0.62f), 0.80f, 8.5f);
            Light front = PointLight(lights, "Light_Board", 3.4f, 2.2f, 2.6f, new Color(1f, 0.82f, 0.68f), 0.45f, 5f);
            Light hall = PointLight(lights, "Light_Corridor", -3f, 2.2f, -1.2f, new Color(0.96f, 0.84f, 0.86f), 0.75f, 7f);
            Light hall2 = PointLight(lights, "Light_Corridor2", 3f, 2.2f, -1.2f, new Color(0.96f, 0.84f, 0.86f), 0.75f, 7f);
            foreach (Light l in new[] { front, hall, hall2 }) l.shadows = LightShadows.None;
            return main;
        }

        // Kotak yang tidak kelihatan tetapi menghalang matahari, supaya cahaya tidak bocor di sambungan dinding.
        private static void ShadowBlock(string name, Vector3 position, Vector3 size)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Shadow" + name;
            go.transform.position = position;
            go.transform.localScale = size;
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat("Wall", 0.86f, 0.80f, 0.72f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        private static Dictionary<string, Waypoint> BuildSchoolWaypoints()
        {
            Transform p = new GameObject("Waypoints").transform;
            Dictionary<string, Waypoint> w = new Dictionary<string, Waypoint>();
            // Lorong antara barisan meja: F di hadapan (papan), B di belakang (rak beg).
            float[] lanes = { 0.52f, 2.05f, 3.55f, 5.05f, 6.50f };
            for (int i = 0; i < lanes.Length; i++)
            {
                Point(p, w, "F" + i, 2.62f, lanes[i], 90f, 0f);
                Point(p, w, "B" + i, i == 0 ? -3.35f : -3.70f, i == 0 ? 0.62f : lanes[i], -90f, 0f);
            }
            Point(p, w, "Board", 4.02f, 2.6f, 90f, 9f);
            Point(p, w, "BoardLeft", 4.02f, 4.1f, 90f, 9f);
            Point(p, w, "ClassWindow", 0.6f, 6.54f, 0f, 8f);
            Point(p, w, "MyDesk", -2.6f, 6.44f, 180f, 5f);
            Point(p, w, "BagShelf", -3.74f, 3.9f, -90f, 9f);
            // Dia menyapu di sepanjang lorong antara meja, jadi setiap hentian membelakangi meja pemain atau mejanya sendiri.
            Point(p, w, "Sweep", -0.35f, 3.55f, 90f, 10f);
            Point(p, w, "SweepBack", -1.85f, 5.05f, -90f, 9f);
            Point(p, w, "RukaDesk", 1.9f, 0.46f, 0f, 3f);
            Point(p, w, "DoorFront", 3.35f, 0.52f, 180f, 0f);
            Point(p, w, "HallFront", 3.35f, -1.15f, 180f, 0f);
            Point(p, w, "Hall", 0f, -1.35f, 180f, 9f);
            Point(p, w, "HallBack", -3.35f, -1.15f, 180f, 0f);

            for (int i = 0; i < 4; i++) { Link(w, "F" + i, "F" + (i + 1)); }
            Link(w, "B0", "B1"); Link(w, "B1", "B2"); Link(w, "B2", "BagShelf"); Link(w, "BagShelf", "B3"); Link(w, "B3", "B4");
            Link(w, "F1", "B1");
            Link(w, "F2", "Sweep"); Link(w, "Sweep", "B2");
            Link(w, "F3", "SweepBack"); Link(w, "SweepBack", "B3");
            Link(w, "F4", "ClassWindow"); Link(w, "ClassWindow", "MyDesk"); Link(w, "MyDesk", "B4");
            Link(w, "F1", "Board"); Link(w, "F2", "Board"); Link(w, "F2", "BoardLeft"); Link(w, "Board", "BoardLeft");
            Link(w, "F0", "RukaDesk"); Link(w, "RukaDesk", "B0");
            Link(w, "F0", "DoorFront"); Link(w, "DoorFront", "HallFront"); Link(w, "HallFront", "Hall"); Link(w, "Hall", "HallBack"); Link(w, "HallBack", "B0");
            return w;
        }

        private static DaySetup[] BuildSchoolDay(Dictionary<string, Waypoint> w)
        {
            Transform root = new GameObject("Days").transform;
            DaySetup d = Day(root, 5, "Same Time, Same Place", 7f, 200f, 1f, new Color(0.74f, 0.63f, 0.64f), new Color(1f, 0.82f, 0.68f),
                "Two invitations. Same place, same time. Neither girl knows about the other.\nRuka has cleaning duty after class, and her blue bag is on her desk by the front door.\nThe chairs on the corridor side are already up on the desks. Crouch behind them and she won't see you.\n\nTake the blue invitation from your own desk by the window and hide it in Ruka's bag.",
                "One card is in Ruka's bag, and she is humming.\nNow go home. The other half of the plan is waiting there.");
            Spot bag = Bag(d.transform, true, RukaDesk, 0f);
            bag.swivel = bag.glow[0];
            d.plans = new[] { Plan(CharacterId.Ruka, w["Board"], false, w["RukaDesk"],
                "An invitation? For ME?! ...I-I'm not smiling! It's just warm in here!", w["Sweep"], w["ClassWindow"], w["BoardLeft"], w["BagShelf"], w["Hall"], w["Board"], w["SweepBack"]) };
            d.steps = new[] { Step(d, Item.CardBlue, new Vector3(-2.62f, 0.7190f, 5.72f), bag, "Take the blue invitation", "Hide the card in Ruka's bag",
                "Take the blue invitation from your desk by the window", "Hide the blue card in Ruka's bag, on her desk by the front door") };
            d.questions = DayContent.ForDay(5, 0);
            d.startSound = "chime_school";
            d.openingLine = "Cleaning duty, all by myself... This is so unfair!";
            return new[] { d };
        }

        private static void BuildSchoolDetails(DayCycleManager day)
        {
            Transform p = new GameObject("LivingDetails").transform;
            Clock(p, day, new Vector3(4.565f, 2.775f, 3.5f), 90f, 16.33f);
            LoopSound(p, "school_air", new Vector3(0f, 2.2f, 6.6f), 0.55f, 3f, 16f);
            BuildSchoolDaylight(p, day);
        }
    }
}
