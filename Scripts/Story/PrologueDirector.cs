using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Pembuka Story Mode: bagaimana Karuko dan Ruka bermusuhan, dan rancangan untuk menyatukan mereka.
    public class PrologueDirector : MonoBehaviour
    {
        public StoryHud hud;
        public Camera cam;
        public Light sun;
        public Actor karuko, ruka;
        public AudioClip schoolMusic, roofMusic;
        public CanvasGroup notebook;
        public Text notebookBody;

        private Vector3 _from, _to, _lookFrom, _lookTo;
        private float _time, _seconds = 1f;
        private bool _leaving;

        private static readonly Color Black = new Color(0.06f, 0.03f, 0.07f);

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            notebook.alpha = 0f;
            hud.hint.text = "Space  Next        Esc  Skip story";
            karuko.lookAt = ruka.lookAt = null;
            StartCoroutine(Run());
        }

        private void Update()
        {
            if (Keys.Down(KeyCode.Escape)) Leave();
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, _time / _seconds);
            // Goyangan sangat kecil supaya kamera terasa dipegang tangan.
            Vector3 hand = new Vector3(Mathf.PerlinNoise(Time.time * 0.6f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 0.6f) - 0.5f, 0f) * 0.018f;
            cam.transform.position = Vector3.Lerp(_from, _to, t) + hand;
            cam.transform.LookAt(Vector3.Lerp(_lookFrom, _lookTo, t) + hand * 0.5f);
        }

        private void Shot(Vector3 from, Vector3 lookFrom, Vector3 to, Vector3 lookTo, float fov, float seconds)
        {
            _from = from; _to = to; _lookFrom = lookFrom; _lookTo = lookTo;
            _seconds = seconds;
            _time = 0f;
            cam.fieldOfView = fov;
        }

        private IEnumerator Say(Actor who, string line, BodyPose pose, Expression look, Emote icon = Emote.None)
        {
            who.Act(pose, look, icon);
            return hud.Say(who, line, line);
        }

        private IEnumerator Cut(Color color)
        {
            yield return hud.FadeTo(color, 1f, 0.3f);
            hud.Clear();
            hud.Fade(color, 0f, 0.45f);
        }

        private IEnumerator Run()
        {
            GameAudio.Play(schoolMusic);
            hud.Bars(true);
            Transform eye = cam.transform;

            // ---- Pagi di koridor
            karuko.Place(new Vector3(1.2f, 0f, 1.7f), -90f);
            ruka.Place(new Vector3(5.4f, 0f, 0.95f), 0f);
            ruka.Act(BodyPose.Crossed, Expression.Neutral);
            karuko.Act(BodyPose.HandsFront, Expression.Smile);
            karuko.Walk(new Vector3(-4.6f, 0f, 1.55f), 1.15f);
            Shot(new Vector3(-9.6f, 1.75f, 1.0f), new Vector3(0f, 1.3f, 1.6f), new Vector3(-7.4f, 1.5f, 1.25f), new Vector3(0f, 1.25f, 1.6f), 44f, 7f);
            hud.Fade(Black, 0f, 1.4f);
            yield return hud.Think("Spring. My second year of high school.");
            yield return hud.Think("Karuko, class 2-A. She remembers everything I say.");

            karuko.Place(new Vector3(-4.6f, 0f, 1.55f), -90f);
            karuko.lookAt = eye;
            Shot(new Vector3(-6.0f, 1.40f, 1.18f), new Vector3(-4.6f, 1.38f, 1.52f), new Vector3(-5.75f, 1.41f, 1.22f), new Vector3(-4.6f, 1.40f, 1.54f), 34f, 6f);
            hud.Clear();
            yield return Say(karuko, "Good morning, darling. You stayed up two hours too late last night.", BodyPose.Cheek, Expression.Tender, Emote.Heart);

            ruka.lookAt = null;
            Shot(new Vector3(6.1f, 1.45f, 2.55f), new Vector3(5.4f, 1.34f, 0.95f), new Vector3(5.9f, 1.42f, 2.25f), new Vector3(5.42f, 1.38f, 0.95f), 36f, 8f);
            yield return hud.Think("Ruka, class 2-B. She denies everything I say.");
            ruka.lookAt = eye;
            hud.Clear();
            yield return Say(ruka, "I wasn't waiting for you! I just like this window!", BodyPose.BothHips, Expression.Shy, Emote.Sweat);
            ruka.Act(BodyPose.Crossed, Expression.Pout);
            yield return hud.Think("I am dating both of them. That is my first problem.");

            // ---- Bertembung
            karuko.Place(new Vector3(-3.0f, 0f, 1.6f), 90f);
            ruka.Place(new Vector3(3.0f, 0f, 1.6f), -90f);
            karuko.lookAt = ruka.body.Head;
            ruka.lookAt = karuko.body.Head;
            karuko.Act(BodyPose.HandsFront, Expression.Neutral);
            ruka.Act(BodyPose.None, Expression.Neutral);
            karuko.Walk(new Vector3(-0.52f, 0f, 1.6f), 1.15f);
            ruka.Walk(new Vector3(0.52f, 0f, 1.6f), 1.15f);
            Shot(new Vector3(-0.2f, 1.45f, 0.14f), new Vector3(0f, 1.18f, 1.7f), new Vector3(0f, 1.42f, 0.14f), new Vector3(0f, 1.30f, 1.7f), 64f, 3.2f);
            yield return hud.Think("And this is my second problem.", 1.1f);
            while (karuko.IsWalking || ruka.IsWalking) yield return null;
            GameAudio.Sfx("spark", 0.7f);
            Shot(new Vector3(-0.98f, 1.50f, 1.02f), new Vector3(0.52f, 1.40f, 1.62f), new Vector3(-0.90f, 1.49f, 1.06f), new Vector3(0.52f, 1.41f, 1.62f), 40f, 4f);
            hud.Clear();
            yield return Say(ruka, "Move. You're in my way.", BodyPose.BothHips, Expression.Angry, Emote.Vein);
            Shot(new Vector3(0.98f, 1.50f, 1.02f), new Vector3(-0.52f, 1.40f, 1.62f), new Vector3(0.90f, 1.49f, 1.06f), new Vector3(-0.52f, 1.41f, 1.62f), 40f, 6f);
            yield return Say(karuko, "This corridor is three metres wide... Ruka.", BodyPose.HandsBack, Expression.Stare, Emote.Gloom);
            yield return hud.Think("They have hated each other since the school festival.");

            // ---- Kek terakhir
            yield return Cut(Color.white);
            karuko.Place(new Vector3(22.82f, 0f, 3.35f), 90f);
            ruka.Place(new Vector3(25.18f, 0f, 3.35f), -90f);
            karuko.Act(BodyPose.HandsFront, Expression.Curious);
            ruka.Act(BodyPose.Clasp, Expression.Happy, Emote.Sparkle);
            Shot(new Vector3(24f, 1.55f, 0.35f), new Vector3(24f, 1.25f, 3.6f), new Vector3(24f, 1.40f, 0.95f), new Vector3(24f, 1.18f, 3.5f), 48f, 6f);
            yield return hud.Think("One slice of strawberry shortcake. Two girls.");
            GameAudio.Sfx("spark", 0.6f);
            hud.Clear();
            yield return Say(ruka, "I saw it first!", BodyPose.Fists, Expression.Angry, Emote.Vein);
            Shot(new Vector3(23.95f, 1.38f, 2.35f), new Vector3(22.84f, 1.40f, 3.35f), new Vector3(23.85f, 1.38f, 2.45f), new Vector3(22.84f, 1.41f, 3.35f), 40f, 5f);
            yield return Say(karuko, "I know. I was watching you see it.", BodyPose.Clasp, Expression.Smirk, Emote.Gloom);
            karuko.Act(BodyPose.Reach, Expression.Stare);
            ruka.Act(BodyPose.Reach, Expression.Angry);
            Shot(new Vector3(24f, 1.40f, 1.5f), new Vector3(24f, 1.05f, 3.4f), new Vector3(24f, 1.22f, 2.15f), new Vector3(24f, 1.02f, 3.4f), 50f, 1.1f);
            hud.Clear();
            yield return new WaitForSeconds(1.0f);
            GameAudio.Sfx("cake_fall");
            hud.Fade(Black, 1f, 0.05f);
            yield return new WaitForSeconds(1.3f);
            yield return hud.Think("The cake did not survive.", 1.2f);

            // ---- Jangan dekati dia
            karuko.Place(new Vector3(-0.52f, 0f, 1.6f), 90f);
            ruka.Place(new Vector3(0.52f, 0f, 1.6f), -90f);
            Shot(new Vector3(-1.9f, 1.50f, 0.35f), new Vector3(0.1f, 1.32f, 1.65f), new Vector3(-1.6f, 1.48f, 0.45f), new Vector3(0.12f, 1.34f, 1.65f), 46f, 9f);
            karuko.Act(BodyPose.HandsBack, Expression.Wary);
            hud.Clear();
            hud.Fade(Black, 0f, 0.5f);
            yield return Say(ruka, "Stay away from him! I mean it!", BodyPose.BothHips, Expression.Angry, Emote.Vein);
            Shot(new Vector3(0.98f, 1.50f, 1.02f), new Vector3(-0.52f, 1.40f, 1.62f), new Vector3(0.80f, 1.48f, 1.12f), new Vector3(-0.52f, 1.41f, 1.62f), 38f, 7f);
            yield return Say(karuko, "From him? How interesting. I was about to tell you the same thing.", BodyPose.Cheek, Expression.Hollow, Emote.Gloom);
            yield return hud.Think("Each one thinks the other wants to steal me. Neither knows I said yes to both.");
            yield return hud.Think("If they find out, I lose them both.");

            // ---- Bumbung waktu senja
            yield return Cut(Black);
            GameAudio.Play(roofMusic);
            sun.color = new Color(1f, 0.72f, 0.52f);
            sun.transform.rotation = Quaternion.Euler(16f, 180f, 0f);
            RenderSettings.ambientLight = new Color(0.72f, 0.56f, 0.62f);
            karuko.lookAt = ruka.lookAt = null;
            karuko.Place(new Vector3(196.6f, 0f, 4.42f), 0f);
            ruka.Place(new Vector3(203.4f, 0f, 4.42f), 0f);
            karuko.sit = ruka.sit = karuko.body.sit = ruka.body.sit = 1f;
            karuko.Act(BodyPose.SitLap, Expression.Sad);
            ruka.Act(BodyPose.SitLap, Expression.Sad);
            Shot(new Vector3(200f, 1.9f, -5.2f), new Vector3(200f, 1.5f, 6f), new Vector3(200f, 1.6f, -2.6f), new Vector3(200f, 1.5f, 6f), 50f, 11f);
            yield return hud.Think("Then one evening, I saw them from the rooftop door.");
            yield return hud.Think("Karuko eats lunch alone. Ruka eats lunch alone.");
            Shot(new Vector3(195.2f, 1.22f, 5.45f), new Vector3(196.6f, 1.08f, 4.45f), new Vector3(195.45f, 1.18f, 5.35f), new Vector3(196.6f, 1.10f, 4.45f), 34f, 7f);
            hud.Clear();
            yield return Say(karuko, "It must be nice... to have a friend.", BodyPose.SitLap, Expression.Sad);
            Shot(new Vector3(204.8f, 1.22f, 5.45f), new Vector3(203.4f, 1.08f, 4.45f), new Vector3(204.55f, 1.18f, 5.35f), new Vector3(203.4f, 1.10f, 4.45f), 34f, 7f);
            yield return Say(ruka, "Hmph. Who needs friends anyway...", BodyPose.SitLap, Expression.Sad);
            Shot(new Vector3(200f, 1.55f, -1.6f), new Vector3(200f, 1.5f, 6f), new Vector3(200f, 2.5f, -4.4f), new Vector3(200f, 1.9f, 6f), 52f, 14f);
            yield return hud.Think("They hum the same song. They love the same cake. They are lonely in the same way.");
            yield return hud.Think("They are not enemies. They are best friends who have not met yet.", 1.4f);

            // ---- Buku rancangan
            hud.Clear();
            string[] plan =
            {
                "Day 1   The bookmark", "Day 2   The song", "Day 3   The kind note", "Day 4   The cake receipt", "Day 5   The two invitations", "Day 6   One table, two best friends",
                "", "Then I tell them the truth."
            };
            notebookBody.text = "";
            GameAudio.Sfx("page");
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { notebook.alpha = t / 0.5f; yield return null; }
            notebook.alpha = 1f;
            foreach (string row in plan)
            {
                notebookBody.text += row + "\n";
                if (row != "") GameAudio.Sfx("ui_hover", 0.8f, 0.1f);
                yield return hud.Wait(row == "" ? 0.2f : 0.75f);
            }
            yield return hud.Wait(1.6f);
            yield return hud.FadeTo(Black, 1f, 0.7f);
            notebook.alpha = 0f;
            yield return hud.Title("Six days", "Make two rivals best friends. Don't get caught.", 3.2f);
            Leave();
        }

        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            StopAllCoroutines();
            StartCoroutine(Go());
        }

        private IEnumerator Go()
        {
            GameAudio.StopSpeech();
            yield return hud.FadeTo(Black, 1f, 0.4f);
            GameProgress.TitleSeen = true;
            SceneFader.Load(GameManager.HouseScene);
        }
    }
}
