using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TwoHearts
{
    // Special Mode: satu malam musim sejuk bersama Karuko atau Ruka. Empat babak, semuanya dari mata pemain.
    public class DateDirector : MonoBehaviour
    {
        public StoryHud story;
        public DateHud hud;
        public DatePlayer player;
        public Actor karuko, ruka;
        public HandClasp claspKaruko, claspRuka;
        public GameObject cup;
        public AudioClip dateMusic, wheelMusic, endMusic;

        [Header("Tempat")]
        public GameObject town;
        public GameObject city;
        [Tooltip("Kejiranan rumahnya untuk babak terakhir.")]
        public GameObject street;
        public Transform cabin;
        public FerrisWheel ride;
        public Transform blanket;
        public GameObject snow;

        // Ujian automatik: pilih dan tekan sendiri.
        [NonSerialized] public static bool Auto;
        [NonSerialized] public static int AutoOption;

        public string Act { get; private set; }

        private Actor _girl;
        private DateRoute _route;
        private HandClasp _clasp;
        private Texture2D _photo;
        private bool _selecting = true, _together, _done, _climbing;
        private float _climb, _idle, _close;
        private bool _rush;
        private float _pace = 2.8f;
        private float _fov = 58f;
        private readonly List<string> _letter = new List<string>();
        private float _maxBpm;
        private Transform _eye;

        private static readonly Color Night = new Color(0.05f, 0.04f, 0.12f);
        private const float Scale = 0.75f;

        private void Start()
        {
            Time.timeScale = 1f;
            _eye = player.cam.transform;
            GameAudio.Play(dateMusic);
            city.SetActive(false);
            street.SetActive(false);
            claspKaruko.Bind(karuko);
            claspRuka.Bind(ruka);
            cup.SetActive(false);

            hud.pickKaruko.onClick.AddListener(delegate { Select(karuko); });
            hud.pickRuka.onClick.AddListener(delegate { Select(ruka); });
            hud.selectBack.onClick.AddListener(ToTitle);
            hud.nameBack.onClick.AddListener(delegate { hud.namePanel.SetActive(false); _girl = null; });
            hud.nameStart.onClick.AddListener(Begin);
            hud.memoryAgain.onClick.AddListener(delegate { SceneFader.Load(GameManager.SpecialScene); });
            hud.memoryTitle.onClick.AddListener(ToTitle);
            hud.resumeButton.onClick.AddListener(delegate { Pause(false); });
            hud.pauseTitle.onClick.AddListener(ToTitle);

            // Skrin pilihan: kedua-duanya berdiri di bawah pokok lampu.
            player.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            karuko.Place(new Vector3(-0.72f, 0f, 0.9f), 186f);
            ruka.Place(new Vector3(0.72f, 0f, 0.9f), 174f);
            karuko.lookAt = ruka.lookAt = _eye;
            _eye.position = new Vector3(0f, 1.36f, -2.35f);
            _eye.rotation = Quaternion.Euler(-1.5f, 0f, 0f);
            player.cam.fieldOfView = 40f;
            karuko.Act(BodyPose.HandsFront, Expression.Smile);
            ruka.Act(BodyPose.HandHip, Expression.Neutral);
            for (int i = 0; i < 2; i++)
            {
                Texture2D t = DateMemory.LoadPhoto((CharacterId)i);
                hud.savedPhotos[i].texture = t;
                hud.savedPhotos[i].transform.parent.gameObject.SetActive(t != null);
            }
            story.hint.text = "";
            story.Fade(Night, 0f, 1.2f);
        }

        // ---------- Pilihan gadis ----------

        private bool _kHover, _rHover;

        private void UpdateSelect()
        {
            float t = Time.time;
            _eye.position = new Vector3(Mathf.Sin(t * 0.35f) * 0.05f, 1.36f + Mathf.Sin(t * 0.5f) * 0.012f, -2.35f);
            if (_girl != null)
            {
                if (hud.namePanel.activeSelf && (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))) Begin();
                else if (hud.namePanel.activeSelf && Keys.Down(KeyCode.Escape)) { hud.namePanel.SetActive(false); _girl = null; }
                return;
            }
            bool k = hud.pickKaruko.GetComponent<UiButton>().Hovered, r = hud.pickRuka.GetComponent<UiButton>().Hovered;
            if (k != _kHover) { _kHover = k; karuko.Act(k ? BodyPose.Cheek : BodyPose.HandsFront, k ? Expression.Tender : Expression.Smile, k ? Emote.Heart : Emote.None); }
            if (r != _rHover) { _rHover = r; ruka.Act(r ? BodyPose.Fidget : BodyPose.HandHip, r ? Expression.Blush : Expression.Neutral, r ? Emote.Heart : Emote.None); }
            // Yang tidak dipilih akan cemburu sedikit.
            if (k && !r) ruka.face.SetMood(Expression.Pout);
            if (r && !k) karuko.face.SetMood(Expression.Wary);
            if (Keys.Down(KeyCode.Escape)) ToTitle();
        }

        public void Select(Actor girl)
        {
            if (!_selecting) return;
            _girl = girl;
            _route = DateScript.Get(girl.id);
            hud.nameTitle.text = "What should " + girl.id + " call you?";
            hud.nameInput.text = DateMemory.YourName;
            ((UnityEngine.UI.Text)hud.nameInput.placeholder).text = _route.nickname;
            hud.namePanel.SetActive(true);
            hud.nameInput.ActivateInputField();
            girl.Act(girl.id == CharacterId.Karuko ? BodyPose.Clasp : BodyPose.Cheer, Expression.Happy, Emote.Heart);
        }

        public void Begin()
        {
            if (!_selecting || _girl == null) return;
            _selecting = false;
            // Tanda < dan > boleh merosakkan teks berwarna, jadi ia dibuang.
            string typed = hud.nameInput.text.Replace("<", "").Replace(">", "").Trim();
            DateMemory.YourName = typed;
            _name = typed == "" ? _route.nickname : typed;
            _clasp = _girl.id == CharacterId.Karuko ? claspKaruko : claspRuka;
            hud.SetGirl(_girl.id);
            StartCoroutine(Night_());
        }

        private string _name = "";
        private string Fill(string text) { return text.Replace("{name}", _name); }

        // ---------- Aliran malam ----------

        private IEnumerator Night_()
        {
            GameAudio.Sfx("ui_start");
            yield return story.FadeTo(Night, 1f, 0.7f);
            hud.selectScreen.SetActive(false);
            (_girl == karuko ? ruka : karuko).gameObject.SetActive(false);
            player.enabled = true;
            Zoom(58f, true);
            hud.AddHearts(12f);
            LockCursor();

            yield return Meet();
            yield return Walk();
            yield return Wheel();
            yield return Door();
            Finish();
        }

        private void LockCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

        private IEnumerator Say(DateLine line, float after = 0.35f)
        {
            _girl.Act(line.pose, line.look, line.emote);
            yield return story.Say(_girl, line.text, Fill(line.text), after);
        }

        // Pilihan, jawapannya, dan jantungnya.
        private IEnumerator Choose(DateChoice choice, bool react = true, Transform focus = null)
        {
            story.Clear();
            // Pandang dia dahulu, kemudian barulah pilihan muncul. Kepala tidak lagi mengikut tetikus.
            Transform at = focus != null ? focus : _girl.body.Head;
            player.HoldLook(true);
            for (float t = 0f; t < 1.5f && player.AngleTo(at.position) > 9f; t += Time.deltaTime) { player.Guide(at, 0.2f); yield return null; }
            hud.Ask(choice.options);
            float wait = 0f;
            while (hud.IsChoosing)
            {
                wait += Time.deltaTime;
                player.Guide(at, 0.2f);
                if (Auto && wait > 0.8f) hud.Pick(Mathf.Min(AutoOption, choice.options.Length - 1));
                yield return null;
            }
            LockCursor();
            player.HoldLook(false);
            int i = hud.Picked;
            hud.AddHearts(choice.hearts[i] * Scale);
            if (choice.letter != null) _letter.Add(choice.letter[i]);
            if (react) yield return Say(choice.replies[i]);
        }

        // ---- Babak 1: jumpa di bawah pokok

        private IEnumerator Meet()
        {
            Act = "meet";
            _girl.Place(new Vector3(0.5f, 0f, 1.55f), 4f);
            _girl.lookAt = null;
            _girl.Act(_girl.id == CharacterId.Karuko ? BodyPose.HandsFront : BodyPose.Crossed, Expression.Neutral);
            player.Warp(new Vector3(-0.4f, 0f, -11.2f), 0f);
            player.speed = 2.3f;
            story.Fade(Night, 0f, 1.6f);
            yield return story.Title("6:00 PM", "Seven years later. The light tree.", 2.8f);
            player.canLook = player.canMove = true;
            hud.ShowHeart(true);
            hud.Objective(_girl.id + " is waiting under the light tree");
            hud.Prompt("W", "Walk to her");
            if (Auto) { player.autoLook = _girl.body.Head; player.autoMove = Vector2.up; }
            while (Flat(player.transform.position - _girl.transform.position).magnitude > 1.55f) yield return null;

            player.canMove = false;
            player.autoMove = Vector2.zero;
            hud.ClearPrompt();
            hud.Objective("");
            player.Guide(_girl.body.Head, 4f);
            // Dia belum menoleh. Pemain memilih cara menegurnya.
            yield return Choose(_route.meet, false);
            _girl.turnSpeed = 300f;
            _girl.FaceTowards(player.transform.position);
            _girl.lookAt = _eye;
            _girl.body.Hop();
            player.Guide(_girl.body.Head, 3f);
            yield return Say(_route.meet.replies[hud.Picked]);
            foreach (DateLine l in _route.arrive) { player.Guide(_girl.body.Head, 2f); yield return Say(l); }
            yield return Choose(_route.tonight);

            yield return Say(_route.offerHand, 0.1f);
            _girl.Act(BodyPose.ReachLeft, _girl.id == CharacterId.Karuko ? Expression.Tender : Expression.Shy);
            story.Clear();
            hud.Prompt("E", "Take her hand");
            yield return WaitForKey(KeyCode.E);
            hud.ClearPrompt();
            // Dia melangkah rapat, kemudian jari mereka bertaut.
            Vector3 me = player.transform.position, away = Flat(_girl.transform.position - me).normalized;
            Vector3 near = me + away * 0.86f;
            float side = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
            _clasp.home = Quaternion.Euler(0f, side, 0f) * new Vector3(0.19f, 1.00f, 0.44f);
            _clasp.turn = Quaternion.Euler(0f, side - 26f, 0f);
            _clasp.Reach();
            _look.position = player.transform.position + _clasp.home;
            Zoom(48f);
            for (float t = 0f; t < 1f || !_clasp.IsHeld; t += Time.deltaTime / 0.55f)
            {
                player.Guide(_look, 0.2f);
                if (t < 1f) _girl.transform.position = Vector3.Lerp(_girl.transform.position, near, t * t);
                yield return null;
            }
            GameAudio.Sfx("heart_up", 0.8f);
            hud.AddHearts(4f * Scale);
            // Pandang ke bawah, ke arah tangan yang baru bertaut, kemudian kembali ke mukanya yang merah.
            yield return LookAtHands(1.5f);
            _girl.Act(BodyPose.None, Expression.Blush, Emote.Heart);
            player.Guide(_girl.body.Head, 3f, new Vector3(0.05f, -0.06f, 0f));
            Zoom(50f);
            yield return story.Wait(1.7f);
            yield return story.FadeTo(Night, 1f, 0.7f);
            Zoom(58f, true);
        }

        // Pandangan turun ke tangan mereka di paras pinggang.
        private IEnumerator LookAtHands(float seconds)
        {
            Zoom(44f);
            for (float t = 0f; t < seconds; t += Time.deltaTime) { player.Guide(_clasp.transform, 0.2f); yield return null; }
        }

        // ---- Babak 2: berjalan berpegangan tangan

        private IEnumerator Walk()
        {
            Act = "walk";
            Fence(15.8f);
            player.Warp(new Vector3(-0.55f, 0f, 9.6f), 0f);
            player.speed = 1.5f;
            player.moveYaw = 0f;
            _clasp.home = ClaspWalking;
            _clasp.turn = Quaternion.identity;
            _girl.turnSpeed = 240f;
            _girl.Place(Beside(), 0f);
            _girl.Act(BodyPose.None, Expression.Smile);
            Together();
            _clasp.HoldNow();
            story.Fade(Night, 0f, 0.9f);
            player.canMove = true;
            hud.Objective("Walk to the ferris wheel together");
            hud.Prompt("W", "Walk");
            if (Auto) { player.autoLook = null; player.autoMove = Vector2.up; }

            yield return Reach(11.2f);
            hud.ClearPrompt();
            Glimpse(3.2f);
            yield return Say(_route.warm);
            story.Clear();
            yield return Squeeze();

            Fence(24.8f);
            yield return Reach(15.6f);
            yield return Stop(new Vector3(-3.3f, 1.35f, 17f), "Buy her something warm");
            yield return Choose(_route.drink, false);
            GameAudio.Sfx("rustle", 0.6f);
            cup.SetActive(true);
            DateLine sip = _route.drink.replies[hud.Picked];
            yield return Say(new DateLine(sip.text, sip.look, BodyPose.HoldCup, sip.emote), 0.8f);
            cup.SetActive(false);
            Go();

            StartCoroutine(Glance());
            yield return Reach(22.6f);
            yield return Photo();
            Go();

            yield return Reach(30.6f);
            yield return Stop(new Vector3(-3.3f, 1.5f, 32f), "Buy her a lucky charm");
            yield return Choose(_route.charm);
            Go();

            yield return Reach(39.4f);
            hud.Objective("");
            player.canMove = false;
            player.autoMove = Vector2.zero;
            yield return Front();
            yield return Say(_route.gate);
            GameAudio.Sfx("wheel_chime", 0.8f);
            Apart();
            yield return story.FadeTo(Night, 1f, 0.9f);
            story.Clear();
            player.moveYaw = null;
        }

        // Jalan dibuka sedikit demi sedikit, supaya pemain tidak melepasi gerai semasa dia masih bercakap.
        private void Fence(float end) { player.areas = new[] { new Rect(-1.7f, 9.2f, 2.3f, end - 9.2f) }; }

        // Pandang dia sekejap sambil terus berjalan.
        private void Glimpse(float seconds) { player.Guide(_girl.body.Head, seconds, new Vector3(-0.22f, -0.05f, 0f)); }

        private IEnumerator Reach(float z) { while (player.transform.position.z < z) yield return null; }

        private Vector3 Beside() { return player.transform.position + Vector3.Lerp(new Vector3(0.56f, 0f, 0.80f), new Vector3(0.52f, 0f, 0.76f), _close); }

        private void Together() { _together = true; _idle = _close = 0f; _girl.heading = 0f; }

        private void Apart()
        {
            _together = _reaching = false;
            _girl.twist = 0f;
            _girl.heading = null;
            _clasp.Release();
        }

        // Berhenti: dia berpusing ke hadapan pemain supaya mukanya jelas.
        private IEnumerator Front()
        {
            Apart();
            // Jari mereka terlerai dahulu, kemudian barulah dia melangkah.
            yield return new WaitForSeconds(0.22f);
            Vector3 p = player.transform.position + new Vector3(0.30f, 0f, 1.15f);
            _girl.Walk(p, 1.4f);
            for (float t = 0f; _girl.IsWalking && t < 2f; t += Time.deltaTime) yield return null;
            _girl.FaceTowards(player.transform.position);
            _girl.lookAt = _eye;
            player.Guide(_girl.body.Head, 3f);
            yield return new WaitForSeconds(0.35f);
        }

        private IEnumerator Stop(Vector3 stall, string objective)
        {
            player.canMove = false;
            player.autoMove = Vector2.zero;
            hud.Objective(objective);
            _look.position = stall;
            player.Guide(_look, 1.3f);
            yield return new WaitForSeconds(0.9f);
            yield return Front();
        }

        private void Go()
        {
            story.Clear();
            _girl.Act(BodyPose.None, Expression.Smile);
            // Tangan dicapai semula apabila dia sudah berada di sebelah.
            Together();
            _reaching = true;
            player.canMove = true;
            hud.Objective("Walk to the ferris wheel together");
            if (Auto) player.autoMove = Vector2.up;
        }

        // Dia menggenggam tiga kali. Genggam semula tepat pada masanya.
        private IEnumerator Squeeze()
        {
            int hits = 0;
            hud.RingAroundFace(false);
            yield return LookAtHands(0.7f);
            hud.Prompt("E", "Squeeze back when the circle closes");
            for (int i = 0; i < 3; i++)
            {
                const float time = 1.15f;
                bool pressed = false, hit = false;
                GameAudio.Sfx("heartbeat", 0.8f);
                for (float t = 0f; t < time + 0.28f; t += Time.deltaTime)
                {
                    player.Guide(_clasp.transform, 0.2f);
                    hud.Ring(true, i / 3f + (hit ? 1f / 3f : 0f), "She squeezes your hand");
                    hud.Pulse(hit ? -1f : Mathf.Clamp01(t / time));
                    if (!pressed && (Keys.Down(KeyCode.E) || (Auto && t > time - 0.02f)))
                    {
                        pressed = true;
                        hit = Mathf.Abs(t - time) < 0.24f;
                        _clasp.Squeeze();
                        GameAudio.Sfx(hit ? "answer_good" : "answer_bad", 0.7f);
                        if (hit) { hits++; hud.AddHearts(2f * Scale); }
                    }
                    yield return null;
                }
            }
            hud.Pulse(-1f);
            hud.ClearPrompt();
            StartCoroutine(HideRing());
            if (hits == 3) hud.AddHearts(4f * Scale);
            Zoom(58f);
            Glimpse(3.5f);
            yield return Say(hits == 3 ? _route.squeezeGood : _route.squeezeBad);
            story.Clear();
            _girl.Act(BodyPose.None, Expression.Smile);
        }

        private IEnumerator HideRing() { while (hud.ringGroup.alpha > 0f) { hud.Ring(false, 0f, ""); yield return null; } }

        // Jika pemain asyik memandangnya semasa berjalan, dia perasan.
        private bool _glancing;
        private IEnumerator Glance()
        {
            float looked = 0f;
            while (_together && player.transform.position.z < 21f)
            {
                looked = player.AngleTo(_girl.Eyes) < 15f ? looked + Time.deltaTime : 0f;
                if (looked > 1.5f)
                {
                    _glancing = true;
                    hud.AddHearts(3f * Scale);
                    yield return Say(_route.walkGlance);
                    story.Clear();
                    _girl.Act(BodyPose.None, Expression.Smile);
                    _glancing = false;
                    yield break;
                }
                yield return null;
            }
        }

        // ---- Gambar

        private IEnumerator Photo()
        {
            while (_glancing) yield return null;
            hud.Objective("Take a picture of her");
            player.canMove = false;
            player.autoMove = Vector2.zero;
            Apart();
            yield return new WaitForSeconds(0.22f);
            Vector3 from = player.transform.position, to = new Vector3(-0.35f, 0f, 25f);
            _girl.Walk(new Vector3(2.55f, 0f, 24.9f), 1.7f);
            player.Guide(_girl.body.Head, 5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.7f) { player.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            while (_girl.IsWalking) yield return null;
            // Naik ke atas pelantar hati.
            Vector3 low = _girl.transform.position, high = new Vector3(3.25f, 0.235f, 25f);
            _girl.body.Hop();
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { _girl.transform.position = Vector3.Lerp(low, high, t); yield return null; }
            _girl.FaceTowards(player.transform.position);
            _girl.lookAt = _eye;
            player.Guide(_girl.body.Head, 3f);
            yield return Say(_route.photoAsk);
            story.Clear();

            hud.CameraFrame(true, "Wait for the perfect moment, then press Space");
            player.Guide(_girl.body.Head, 1f, new Vector3(0f, -0.12f, 0f));
            bool taken = false, good = false;
            int pose = 0;
            float next = 0f, clock = 0f, held = 0f;
            while (!taken)
            {
                clock += Time.deltaTime;
                held += Time.deltaTime;
                Zoom(31f);
                if (clock >= next)
                {
                    _girl.Act(_route.photoPoses[pose], _route.photoLooks[pose]);
                    pose = (pose + 1) % _route.photoPoses.Length;
                    next = clock + (_route.id == CharacterId.Ruka ? 1.35f : 1.6f);
                    held = 0f;
                }
                Expression e = _girl.face.Shown;
                bool lovely = e == Expression.Happy || e == Expression.Tender || e == Expression.Blush;
                bool framed = player.AngleTo(_girl.Eyes) < 13f;
                bool press = Keys.Down(KeyCode.Space) || Keys.Click || (Auto && clock > 2f && held > 0.7f && (lovely || AutoOption == 0));
                if (clock > 0.5f && press && !hud.pauseScreen.activeSelf)
                {
                    if (!framed) { hud.CameraFrame(true, "She is not in the picture"); }
                    else { taken = true; good = lovely; }
                }
                yield return null;
            }
            hud.CameraFrame(false);
            _photo = Capture();
            DateMemory.SavePhoto(_route.id, _photo);
            GameAudio.Sfx("shutter");
            hud.Flash();
            hud.ShowPolaroid(_photo, good ? "The perfect moment" : "Caught on camera");
            hud.AddHearts((good ? 10f : 5f) * Scale);
            yield return new WaitForSeconds(0.9f);
            yield return Say(good ? _route.photoGood : _route.photoOk);
            hud.Objective("");
            yield return story.FadeTo(Night, 1f, 0.5f);
            Zoom(58f, true);
            player.Warp(new Vector3(-0.55f, 0f, 26.2f), 0f);
            _girl.Place(Beside(), 0f);
            Fence(41.6f);
            story.Fade(Night, 0f, 0.6f);
        }

        private Texture2D Capture()
        {
            const int size = 900;
            Camera cam = player.cam;
            RenderTexture rt = new RenderTexture(size, size, 24) { antiAliasing = 4 };
            float fov = cam.fieldOfView;
            cam.targetTexture = rt;
            cam.fieldOfView = 34f;
            cam.Render();
            RenderTexture old = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGB24, true);
            t.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
            t.Apply();
            RenderTexture.active = old;
            cam.targetTexture = null;
            cam.fieldOfView = fov;
            rt.Release();
            Destroy(rt);
            return t;
        }

        // ---- Babak 3: roda ferris

        private IEnumerator Wheel()
        {
            Act = "wheel";
            GameAudio.Play(wheelMusic);
            town.SetActive(false);
            city.SetActive(true);
            snow.SetActive(false);
            player.canMove = false;
            ride.SetAngle(-84f);
            player.transform.SetParent(cabin, true);
            _girl.transform.SetParent(cabin, true);
            player.eyeHeight = 1.15f;
            player.seatedYaw = 0f;
            player.seatedRange = 118f;
            player.Warp(cabin.position + new Vector3(0f, 0f, -0.78f), 0f);
            _girl.Place(cabin.position + new Vector3(0f, 0f, 0.86f), 180f);
            _girl.sit = _girl.body.sit = 1f;
            _girl.lookAt = null;
            _girl.Act(BodyPose.SitLap, Expression.Happy);
            blanket.localPosition = Vector3.zero;
            blanket.localRotation = Quaternion.identity;
            _climbing = true;
            Zoom(50f, true);
            story.Fade(Night, 0f, 1.4f);
            player.Guide(_girl.body.Head, 3f);
            yield return story.Wait(1.2f);
            yield return Say(_route.wheelIn, 0.8f);
            _girl.lookAt = _eye;
            story.Clear();
            yield return Gaze();

            player.Guide(_girl.body.Head, 2f);
            yield return Say(_route.askLine);
            yield return Choose(_route.ask);
            story.Clear();
            yield return story.Wait(0.8f);

            // Roda berhenti hanya apabila kabin mereka berada di puncak.
            _rush = true;
            if (ride.angle < 70f) yield return story.Think("The cabin climbs the last stretch. The whole city is below you.", 0.4f);
            while (ride.angle < 86f) yield return null;
            story.Clear();
            _climbing = false;
            GameAudio.Sfx("wheel_chime", 0.5f);
            yield return story.Wait(0.9f);
            player.Guide(_girl.body.Head, 2f);
            yield return Say(_route.stop);

            // Dia berpindah ke sebelah pemain.
            yield return story.FadeTo(Night, 1f, 0.45f);
            story.Clear();
            WearHat(false);
            ride.SetAngle(90f);
            player.eyeHeight = 1.31f;
            Zoom(60f, true);
            player.Warp(cabin.position + new Vector3(-0.29f, 0f, -1.00f), 9f, 0f);
            _girl.Place(cabin.position + new Vector3(0.18f, 0f, -0.72f), 0f);
            _girl.body.sit = 1f;
            _girl.lookAt = null;
            _girl.Act(BodyPose.Lean, Expression.Tender);
            blanket.localPosition = new Vector3(0.17f, 0f, 0.12f);
            blanket.localRotation = Quaternion.Euler(0f, 180f, 0f);
            GameAudio.Sfx("rustle", 0.6f);
            yield return new WaitForSeconds(0.5f);
            story.Fade(Night, 0f, 0.8f);
            _look.SetParent(cabin, true);
            _look.position = cabin.position + new Vector3(0.03f, 1.29f, 1.0f);
            player.Guide(_look, 2.5f);
            yield return story.Wait(1.2f);
            yield return Say(Lean(_route.lean));
            StartCoroutine(HeartSound());
            yield return ChooseLeaning(_route.shoulder);
            story.Clear();
            player.Guide(_look, 3f);
            _girl.lookAt = null;
            _girl.Act(BodyPose.Lean, Expression.Tender);
            yield return story.Think("The city is very small from up here. You wish the wheel would never move again.", 1.2f);
            _heartSound = false;
            yield return story.FadeTo(Night, 1f, 1f);
            story.Clear();

            _look.SetParent(null, true);
            player.transform.SetParent(null, true);
            _girl.transform.SetParent(null, true);
            _girl.sit = _girl.body.sit = 0f;
            WearHat(true);
        }

        // Topi ditanggalkan semasa dia bersandar, supaya tidak menutup pandangan.
        private void WearHat(bool on)
        {
            foreach (Renderer r in _girl.GetComponentsInChildren<Renderer>(true)) if (r.name == "HatMesh") r.enabled = on;
        }

        private static DateLine Lean(DateLine l) { return new DateLine(l.text, l.look, BodyPose.Lean, l.emote); }

        private IEnumerator ChooseLeaning(DateChoice c)
        {
            yield return Choose(c, false, _look);
            // Dia mengangkat kepala dan memandang pemain dari dekat.
            DateLine l = c.replies[hud.Picked];
            _girl.lookAt = _eye;
            _girl.headLimit = 84f;
            player.Guide(_girl.body.Head, 4f, new Vector3(0f, 0.03f, 0f));
            yield return Say(new DateLine(l.text, l.look, BodyPose.SitTurn, l.emote), 0.9f);
        }

        private bool _heartSound;
        private IEnumerator HeartSound()
        {
            _heartSound = true;
            while (_heartSound) { GameAudio.Sfx("heartbeat", 0.55f); yield return new WaitForSeconds(60f / hud.Bpm); }
        }

        // Karuko: siapa mengalih pandangan dahulu, dia kalah. Ruka: tidak tahan ditenung lama.
        private IEnumerator Gaze()
        {
            bool isRuka = _route.id == CharacterId.Ruka;
            player.Guide(_girl.body.Head, 2f);
            yield return Say(_route.gazeStart);
            story.Clear();
            float fill = 0f, away = 0f, clock = 0f, lastNag = -9f;
            int stage = 0;
            bool hiding = false;
            Transform eyes = _girl.body.Head;
            hud.RingAroundFace(true);
            if (Auto) player.autoLook = eyes;
            while (fill < 1f && clock < 60f)
            {
                yield return null;
                float dt = Time.deltaTime;
                clock += dt;
                bool looking = player.AngleTo(_girl.Eyes) < 10f;
                if (hiding)
                {
                    // Ruka menutup muka. Pandang ke luar sekejap.
                    if (Auto) { _look.position = cabin.position + new Vector3(3f, 1f, 1f); player.autoLook = _look; }
                    away = player.AngleTo(_girl.Eyes) > 24f ? away + dt : 0f;
                    hud.Ring(true, fill, "Give her a moment. Look out of the window");
                    if (away < 1.6f) continue;
                    hiding = false;
                    away = 0f;
                    _girl.lookAt = _eye;
                    if (Auto) player.autoLook = eyes;
                    StartCoroutine(Aside(_route.gazeNag));
                    continue;
                }
                hud.Ring(true, fill, "Look into her eyes");
                Zoom(Mathf.Lerp(50f, 29f, fill));
                if (looking) { fill += dt / (isRuka ? 8f : 11f); away = 0f; }
                else
                {
                    fill = Mathf.Max(stage * 0.34f, fill - dt * 0.04f);
                    away += dt;
                    if (!isRuka && away > 1.5f && clock - lastNag > 8f) { lastNag = clock; StartCoroutine(Aside(_route.gazeNag)); }
                }
                if (stage == 0 && fill > 0.34f) { stage = 1; hud.AddHearts(3f * Scale); StartCoroutine(Aside(_route.gazeWarm)); }
                else if (stage == 1 && fill > 0.68f)
                {
                    stage = 2;
                    hud.AddHearts(4f * Scale);
                    StartCoroutine(Aside(_route.gazeHot));
                    if (isRuka) { hiding = true; _girl.lookAt = null; }
                }
            }
            player.autoLook = null;
            StartCoroutine(HideRing());
            hud.AddHearts((fill >= 1f ? 8f : 2f) * Scale);
            while (_asides > 0) yield return null;
            yield return Say(_route.gazeWin);
            story.Clear();
            Zoom(46f);
            _girl.lookAt = _eye;
        }

        // Dialog yang tidak menghentikan permainan.
        private int _asides;
        private IEnumerator Aside(DateLine line)
        {
            _asides++;
            int mine = ++_asideId;
            _girl.Act(line.pose, line.look, line.emote);
            float length = _girl.Say(line.text);
            StartCoroutine(story.Say(_girl, line.text, Fill(line.text)));
            yield return new WaitForSeconds(length + 0.5f);
            if (mine == _asideId) story.Clear();
            _asides--;
        }
        private int _asideId;

        // ---- Babak 4: di hadapan pintunya

        private IEnumerator Door()
        {
            Act = "door";
            GameAudio.Play(dateMusic);
            city.SetActive(false);
            town.SetActive(false);
            street.SetActive(true);
            snow.SetActive(true);
            player.eyeHeight = 1.60f;
            player.seatedYaw = 0f;
            player.seatedRange = 100f;
            player.canLook = false;

            // Kejiranannya dahulu: dia berjalan masuk melalui pagar rumahnya, kemudian menoleh.
            player.Warp(new Vector3(56.4f, 0f, -3.9f), 36f, -2f);
            _girl.Place(new Vector3(58.3f, 0f, -1.5f), 60f);
            _girl.lookAt = null;
            _girl.turnSpeed = 240f;
            _girl.Act(BodyPose.None, Expression.Happy);
            Zoom(52f, true);
            yield return new WaitForSeconds(0.3f);
            story.Fade(Night, 0f, 1.0f);
            StartCoroutine(WalkIn());
            yield return story.Title("10:40 PM", "Her street, just before the snow stops.", 3.0f);
            yield return story.FadeTo(Night, 1f, 0.6f);
            _strolling = false;

            player.canLook = true;
            player.Warp(new Vector3(60f, 0f, 3.05f), 0f);
            _girl.Place(new Vector3(60.12f, 0.205f, 4.98f), 180f);
            _girl.lookAt = _eye;
            _girl.Act(BodyPose.HandsBack, Expression.Smile);
            Zoom(54f, true);
            yield return null;
            story.Fade(Night, 0f, 0.9f);
            yield return story.Wait(0.6f);
            player.Guide(_girl.body.Head, 3f);
            yield return Say(_route.doorLine);
            yield return Choose(_route.door);
            if (hud.Picked == 1) yield return Kiss();
            story.Clear();
            yield return story.Wait(0.5f);

            if (hud.Hearts >= 78f)
            {
                GameAudio.Play(endMusic);
                Vector3 from = player.transform.position, to = from + new Vector3(0f, 0f, 0.62f);
                player.Guide(_girl.body.Head, 4f);
                Zoom(47f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { player.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
                yield return Say(_route.propose, 0.3f);
                // Kotak dialog kosong seketika, supaya kata-katanya yang sebenar tidak terbaca lebih awal.
                story.Clear();
                yield return new WaitForSeconds(1.0f);
                GameAudio.Sfx("heartbeat", 0.8f);
                yield return Say(_route.marry, 0.9f);
                yield return Choose(_route.proposal);
                GameAudio.Sfx("heart_up");
                _girl.body.Hop();
                yield return story.Wait(0.8f);
            }
            player.Guide(_girl.body.Head, 3f);
            yield return Say(_route.goodnight, 1f);
            yield return story.FadeTo(new Color(1f, 0.95f, 0.96f), 1f, 1.4f);
            story.Clear();
        }

        // Kamera mengikutnya perlahan-lahan semasa dia masuk ke halaman.
        private bool _strolling;
        private IEnumerator WalkIn()
        {
            _strolling = true;
            Vector3 from = player.transform.position, to = from + new Vector3(1.5f, 0f, 0.9f);
            _girl.Walk(new Vector3(60f, 0f, -0.7f), 1.25f);
            bool turned = false;
            for (float t = 0f; _strolling && t < 1f; t += Time.deltaTime / 4.6f)
            {
                player.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                if (!_girl.IsWalking && !turned)
                {
                    turned = true;
                    _girl.FaceTowards(player.transform.position);
                    _girl.lookAt = _eye;
                    _girl.Act(BodyPose.Wave, Expression.Happy);
                }
                yield return null;
            }
        }

        // Kucupan di dahi: kamera mendekat, kemudian skrin menjadi putih.
        private IEnumerator Kiss()
        {
            story.Clear();
            _girl.eyesClosed = true;
            _girl.lookAt = null;
            _girl.Act(BodyPose.Clasp, Expression.Tender);
            yield return story.Wait(0.8f);
            hud.Prompt("E", "Lean in");
            yield return WaitForKey(KeyCode.E);
            hud.ClearPrompt();
            player.canLook = false;
            Vector3 from = player.transform.position;
            Vector3 brow = _girl.body.Head.position + new Vector3(0f, 0.13f, 0f);
            Vector3 to = new Vector3(brow.x, from.y, brow.z - 0.40f);
            _look.position = brow;
            player.Guide(_look, 4f);
            float eye = player.eyeHeight;
            GameAudio.Sfx("heartbeat", 0.9f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.1f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                player.transform.position = Vector3.Lerp(from, to, s);
                player.eyeHeight = Mathf.Lerp(eye, brow.y + 0.05f, s);
                if (t > 0.62f) story.Fade(new Color(1f, 0.93f, 0.95f), 1f, 0.7f);
                yield return null;
            }
            GameAudio.Sfx("heart_up");
            hud.AddHearts(6f * Scale);
            yield return new WaitForSeconds(1.1f);
            player.transform.position = from;
            player.eyeHeight = eye;
            player.canLook = true;
            _girl.eyesClosed = false;
            _girl.lookAt = _eye;
            _girl.Act(_route.kissAfter.pose, _route.kissAfter.look, _route.kissAfter.emote);
            player.Guide(_girl.body.Head, 3f);
            story.Fade(new Color(1f, 0.93f, 0.95f), 0f, 0.9f);
            yield return Say(_route.kissAfter);
        }

        // ---- Kenangan

        private void Finish()
        {
            Act = "memory";
            _done = true;
            hud.ShowHeart(false);
            hud.Objective("");
            int tier = hud.Hearts >= 78f ? 2 : hud.Hearts >= 50f ? 1 : 0;
            StringBuilder b = new StringBuilder(Fill(_route.letterOpen));
            foreach (string s in _letter) b.Append("\n\n").Append(s);
            b.Append("\n\n").Append(_route.letterClose);
            hud.ShowMemory(_route.endings[tier], b.ToString(), "Her heart at its fastest:  " + Mathf.RoundToInt(_maxBpm) + " bpm", _photo, _route.id);
            DateMemory.LeaveNote(_route.id, Fill(_route.message));
            story.Fade(new Color(1f, 0.95f, 0.96f), 0f, 1.2f);
            GameAudio.Sfx("page");
            Debug.Log("[Special] Tamat: " + _route.id + ", " + _route.endings[tier] + ", hati " + hud.Hearts.ToString("0"));
        }

        private void ToTitle()
        {
            Time.timeScale = 1f;
            GameAudio.StopSpeech();
            GameProgress.TitleSeen = false;
            SceneFader.Load(GameManager.HouseScene);
        }

        private void Pause(bool on)
        {
            hud.pauseScreen.SetActive(on);
            story.paused = on;
            Time.timeScale = on ? 0f : 1f;
            GameAudio.HoldSpeech(on);
            if (on) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (!hud.IsChoosing) { LockCursor(); player.HoldLook(false); }
        }

        // ---------- Setiap frame ----------

        private Transform _look;
        private void Awake() { _look = new GameObject("LookPoint").transform; }

        private void Update()
        {
            if (_selecting) { UpdateSelect(); return; }
            if (_done) return;
            _maxBpm = Mathf.Max(_maxBpm, hud.Bpm);
            if (Keys.Down(KeyCode.Escape)) Pause(!hud.pauseScreen.activeSelf);
            if (_together) StayBeside();
            player.cam.fieldOfView = Mathf.Lerp(player.cam.fieldOfView, _fov, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            if (Act == "wheel" && cabin != null)
            {
                _climb = Mathf.MoveTowards(_climb, _climbing ? 1f : 0f, Time.deltaTime * 0.6f);
                // Perlahan menghampiri puncak, dan tidak pernah melepasinya.
                float left = 90f - ride.angle;
                _pace = Mathf.MoveTowards(_pace, _rush ? 9f : 2.8f, Time.deltaTime * 3f);
                if (left > 0.05f) ride.SetAngle(ride.angle + _pace * _climb * Mathf.Clamp01(left / (_rush ? 16f : 30f) + 0.02f) * Time.deltaTime);
            }
            _clasp.walk = Mathf.Clamp01(player.Speed);
            if (cup.activeSelf)
            {
                cup.transform.position = (_girl.body.LeftPalm + _girl.body.RightPalm) * 0.5f;
                cup.transform.rotation = _girl.transform.rotation;
            }
        }

        private void Zoom(float fov, bool now = false) { _fov = fov; if (now) player.cam.fieldOfView = fov; }

        // Dia berjalan selangkah di hadapan pemain sambil memegang tangannya.
        private void StayBeside()
        {
            Vector3 to = Beside() - _girl.transform.position;
            to.y = 0f;
            if (_reaching && to.magnitude < 0.32f) { _reaching = false; _clasp.Reach(); }
            if (to.magnitude > 0.12f || player.Speed > 0.3f)
            {
                _girl.Walk(Beside() + Vector3.forward * (player.Speed > 0.3f ? 0.12f : 0f), Mathf.Clamp(player.Speed + to.magnitude * 2.2f, 0.4f, 3f));
                _idle = 0f;
            }
            else
            {
                _idle += Time.deltaTime;
                if (_idle > 0.5f) _girl.FaceTowards(player.transform.position);
            }
            // Berhenti: dia merapat dan tangan mereka terangkat sedikit di antara mereka.
            _close = Mathf.MoveTowards(_close, _idle > 0.4f ? 1f : 0f, Time.deltaTime * 2f);
            float s = Mathf.SmoothStep(0f, 1f, _close);
            _clasp.home = Vector3.Lerp(ClaspWalking, ClaspStanding, s);
            // Dia menoleh apabila pemain memandangnya atau berhenti.
            bool seen = player.AngleTo(_girl.Eyes) < 27f || _idle > 0.5f || GameAudio.IsSpeaking(_girl.id) || Mathf.Repeat(Time.time, 6.5f) < 2.6f;
            _girl.twist = Mathf.MoveTowards(_girl.twist, seen ? -44f : 0f, Time.deltaTime * 130f);
            _girl.lookAt = seen ? _eye : null;
            _girl.headLimit = 78f;
        }

        private bool _reaching;

        // Tempat genggaman dalam ruang badan pemain: semasa berjalan, dan semasa berhenti berhadapan.
        private static readonly Vector3 ClaspWalking = new Vector3(0.245f, 0.915f, 0.455f);
        private static readonly Vector3 ClaspStanding = new Vector3(0.265f, 0.985f, 0.440f);

        private IEnumerator WaitForKey(KeyCode key)
        {
            float t = 0f;
            yield return null;
            while (!Keys.Down(key) || hud.pauseScreen.activeSelf)
            {
                t += Time.deltaTime;
                if (Auto && t > 1f) yield break;
                yield return null;
            }
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
