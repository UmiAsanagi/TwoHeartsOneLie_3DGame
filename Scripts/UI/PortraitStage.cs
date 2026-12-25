using UnityEngine;

namespace TwoHearts
{
    public enum PortraitFrame { Full, Bust, Chip }

    // Studio kecil jauh di bawah peta: salinan watak yang dirakam oleh kamera sendiri untuk potret hidup dalam UI.
    [DefaultExecutionOrder(60)]
    public class PortraitStage : MonoBehaviour
    {
        private static readonly PortraitStage[] Stages = new PortraitStage[2];
        public static PortraitStage Get(CharacterId id) { return Stages[(int)id]; }

        public CharacterId id;
        public BodyRig body;
        public FaceRig face;
        public EmoteBubble emote;
        [Tooltip("Full dan Bust berkongsi kamera pertama, Chip menggunakan kamera kedua.")]
        public Camera wideCamera;
        public Camera chipCamera;

        private readonly RenderTexture[] _textures = new RenderTexture[3];
        private int _wideFrame = -9, _chipFrame = -9;
        private bool _started;

        private BodyPose _basePose, _actPose;
        private Expression _baseFace, _actFace;
        private float _actLeft;
        private Vector2 _look, _lookNow;
        private float _lookUntil, _idle, _idleGlance;
        private int _pokes;
        private float _pokeCool;

        private bool IsKaruko { get { return id == CharacterId.Karuko; } }
        public bool IsActing { get { return _actLeft > 0f; } }

        private void Awake()
        {
            Stages[(int)id] = this;
            face.id = id;
            body.Setup(transform);
            face.Setup(body.Head, transform);
            emote.head = body.Head;
            emote.viewer = wideCamera;
            wideCamera.enabled = chipCamera.enabled = false;
            body.energy = IsKaruko ? 0.85f : 1.15f;
            // Cahaya studio: warna watak tidak dipengaruhi lampu bilik.
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is SpriteRenderer) continue;
                r.GetPropertyBlock(block);
                block.SetFloat("_Studio", 1f);
                r.SetPropertyBlock(block);
            }
        }

        private void OnDestroy()
        {
            if (Stages[(int)id] == this) Stages[(int)id] = null;
            foreach (RenderTexture t in _textures) if (t != null) { t.Release(); Destroy(t); }
        }

        // Dipanggil setiap frame oleh LivePortrait yang sedang dipaparkan.
        public RenderTexture Show(PortraitFrame frame)
        {
            int i = (int)frame;
            if (_textures[i] == null)
            {
                int w = frame == PortraitFrame.Chip ? 256 : frame == PortraitFrame.Bust ? 960 : 1024;
                int h = frame == PortraitFrame.Chip ? 256 : frame == PortraitFrame.Bust ? 1054 : 1304;
                _textures[i] = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, name = id + " " + frame };
            }
            if (frame == PortraitFrame.Chip) { _chipFrame = Time.frameCount; chipCamera.targetTexture = _textures[i]; }
            else
            {
                _wideFrame = Time.frameCount;
                if (wideCamera.targetTexture != _textures[i]) { wideCamera.targetTexture = _textures[i]; Aim(frame); }
            }
            return _textures[i];
        }

        private void Aim(PortraitFrame frame)
        {
            float side = IsKaruko ? -1f : 1f;
            Transform t = wideCamera.transform;
            if (frame == PortraitFrame.Full)
            {
                t.localPosition = new Vector3(0f, 1.38f, 3.2f);
                t.LookAt(transform.position + Vector3.up * 1.20f);
                wideCamera.fieldOfView = 18.8f;
            }
            else
            {
                t.localPosition = new Vector3(side * 0.28f, 1.44f, 1.92f);
                t.LookAt(transform.position + Vector3.up * 1.335f);
                wideCamera.fieldOfView = 20.5f;
            }
        }

        // ---------- Lakonan ----------

        public void SetScene(BodyPose pose, Expression look)
        {
            _basePose = pose;
            _baseFace = look;
        }

        public void Act(BodyPose pose, Expression look, float seconds, Emote icon = Emote.None)
        {
            _actPose = pose;
            _actFace = look;
            _actLeft = seconds;
            if (icon != Emote.None) emote.Show(icon, Mathf.Clamp(seconds, 1.2f, 2.6f));
        }

        public void ClearAct() { _actLeft = 0f; _pokes = 0; emote.Show(Emote.None); }

        // point: arah kursor dari mukanya, dilihat oleh pemain (x kanan, y atas).
        public void LookAt(Vector2 point) { _look = point; _lookUntil = Time.unscaledTime + 2.5f; }

        // Pemain menyentuh kepalanya. Reaksi berubah jika terlalu kerap.
        public void Poke()
        {
            _pokes++;
            _pokeCool = 4f;
            body.Hop();
            if (IsKaruko)
            {
                if (_pokes == 1) Act(BodyPose.HandsFront, Expression.Curious, 1.8f, Emote.Question);
                else if (_pokes == 2) Act(BodyPose.Cheek, Expression.Blush, 2.4f, Emote.Heart);
                else if (_pokes == 3) Act(BodyPose.Clasp, Expression.Happy, 2.2f, Emote.Sparkle);
                else if (_pokes < 6) Act(BodyPose.HandsBack, Expression.Smirk, 2f, Emote.Dots);
                else Act(BodyPose.None, Expression.Hollow, 3f, Emote.Gloom);
            }
            else
            {
                if (_pokes == 1) Act(BodyPose.Shock, Expression.Shock, 1.2f, Emote.Exclaim);
                else if (_pokes == 2) Act(BodyPose.Fidget, Expression.Blush, 2.2f, Emote.Sweat);
                else if (_pokes == 3) Act(BodyPose.Crossed, Expression.Pout, 2.2f, Emote.Dots);
                else if (_pokes < 6) Act(BodyPose.BothHips, Expression.Angry, 2f, Emote.Vein);
                else Act(BodyPose.Cheer, Expression.Happy, 2.4f, Emote.Heart);
            }
            if (GameAudio.Speak(id, "[tap " + (_pokes < 5 ? _pokes : _pokes == 5 ? 4 : 5) + "]") <= 0f) GameAudio.VoiceBlip(id);
        }

        private void LateUpdate()
        {
            bool wide = _wideFrame >= Time.frameCount - 1, chip = _chipFrame >= Time.frameCount - 1;
            wideCamera.enabled = wide;
            // Potret kecil cukup dirakam selang satu frame, bergilir antara kedua-dua gadis.
            chipCamera.enabled = chip && (Time.frameCount + (int)id) % 2 == 0;
            if (!wide && !chip) { _started = false; return; }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!_started) { _started = true; body.Settle(); }
            _actLeft -= dt;
            _pokeCool -= dt;
            if (_pokeCool <= 0f) _pokes = 0;

            Expression look = _actLeft > 0f ? _actFace : _baseFace;
            body.SetPose(_actLeft > 0f ? _actPose : _basePose);
            face.SetMood(look);
            body.tremble = look == Expression.Angry ? 0.7f : 0f;
            body.stiffness = look == Expression.Stare || look == Expression.Hollow ? 1f : 0f;
            body.headTilt = look == Expression.Curious ? (IsKaruko ? 8f : -8f) : look == Expression.Hollow ? 9f : look == Expression.Tender ? 5f : 0f;

            // Tanpa kursor, dia memandang pemain dan sekali-sekala menjeling ke tepi.
            _idle -= dt;
            if (_idle <= 0f) { _idle = Random.Range(2f, 4.5f); _idleGlance = Random.value < 0.35f ? Random.Range(-0.35f, 0.35f) : 0f; }
            Vector2 want = Time.unscaledTime < _lookUntil ? _look : new Vector2(_idleGlance, 0f);
            _lookNow = Vector2.Lerp(_lookNow, want, 1f - Mathf.Exp(-6f * dt));
            // Kamera berada di hadapannya, jadi kanan pemain ialah kiri watak.
            body.headYaw = Mathf.Clamp(-_lookNow.x * 32f, -26f, 26f);
            body.headPitch = Mathf.Clamp(-_lookNow.y * 20f, -13f, 15f);
            face.hasGaze = true;
            Camera eyes = wide ? wideCamera : chipCamera;
            Vector3 seen = eyes.transform.position + eyes.transform.right * want.x * 1.5f + eyes.transform.up * want.y * 1.2f;
            face.gazePoint = seen;

            body.Animate(dt);
            face.Animate(dt);
            emote.Animate(dt);
        }
    }
}
