using UnityEngine;

namespace TwoHearts
{
    // Menggerakkan muka: ekspresi bercampur lancar, kelipan, pandangan mata dan bibir semasa bercakap.
    public class FaceRig : MonoBehaviour
    {
        public CharacterId id;
        public Renderer face;

        // Titik yang dipandang. Kosong bermakna melihat ke hadapan.
        [System.NonSerialized] public bool hasGaze;
        [System.NonSerialized] public Vector3 gazePoint;
        // Mata ditutup kain: jangan lukis bulu mata di atas rambut atau kain.
        [System.NonSerialized] public bool eyesCovered;
        [System.NonSerialized] public bool eyesClosed;
        [System.NonSerialized] public Transform head;

        public Expression Shown { get; private set; }
        public bool IsTalking { get { return _talkLeft > 0f; } }

        private Expression _mood = Expression.Neutral;
        private Expression _flash;
        private float _flashLeft;
        private Look _look;
        private MaterialPropertyBlock _block;
        private float _browHeight, _browAngle, _blush, _gloom, _tear, _irisScale = 1f;
        private Vector2 _gaze, _dart;
        private float _nextDart, _nextBlink = 1.5f, _blink = 1f, _winkLeft, _change = 1f;
        private float _time;

        private string _line = "";
        private float _letter, _lettersPerSecond, _talkLeft, _mouthHold;
        private MouthShape _talkMouth;

        private static readonly int EyeId = Shader.PropertyToID("_Eye"), BrowId = Shader.PropertyToID("_Brow"), MouthId = Shader.PropertyToID("_Mouth");
        private static readonly int IrisId = Shader.PropertyToID("_Iris"), MoodId = Shader.PropertyToID("_Mood");

        private void Awake() { _look = FaceTable.Get(id, _mood); }

        // Perasaan asas.
        public void SetMood(Expression e) { _mood = e; }

        // Ekspresi sementara, kemudian kembali kepada perasaan asas.
        public void Play(Expression e, float seconds) { _flash = e; _flashLeft = seconds; }
        public void ClearFlash() { _flashLeft = 0f; }
        public void Wink(float seconds) { _winkLeft = seconds; }

        public void Talk(string line, float lettersPerSecond)
        {
            // Baris bersuara digerakkan oleh masa rakaman, lihat VoiceMouth.
            if (GameAudio.VoiceLength(id, line) > 0f) { _talkLeft = 0f; return; }
            _line = line;
            _letter = 0f;
            _lettersPerSecond = lettersPerSecond;
            _talkLeft = line.Length / lettersPerSecond;
            _mouthHold = 0f;
        }

        public void StopTalking() { _talkLeft = 0f; }

        public void Animate(float dt)
        {
            if (dt <= 0f) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            _time += dt;
            _flashLeft -= dt;
            _winkLeft -= dt;

            Expression next = _flashLeft > 0f ? _flash : _mood;
            if (next != Shown)
            {
                EyeShape before = _look.eye;
                Shown = next;
                _look = FaceTable.Get(id, next);
                // Mata separuh tertutup seketika supaya pertukaran bentuk tidak melompat.
                if (before != _look.eye) _change = 0f;
                // Jangan berkelip tepat pada saat ekspresi baharu muncul.
                _nextBlink = Mathf.Max(_nextBlink, _time + 0.9f);
            }

            float k = 1f - Mathf.Exp(-13f * dt);
            _browHeight = Mathf.Lerp(_browHeight, _look.browHeight, k);
            _browAngle = Mathf.Lerp(_browAngle, _look.browAngle, k);
            _irisScale = Mathf.Lerp(_irisScale, _look.irisScale, k);
            _blush = Mathf.MoveTowards(_blush, _look.blush, dt * 1.8f);
            _gloom = Mathf.MoveTowards(_gloom, _look.gloom, dt * 1.6f);
            _tear = Mathf.MoveTowards(_tear, _look.tear, dt * 1.5f);

            UpdateGaze(dt);
            EyeShape eye = UpdateEyes(dt);
            EyeShape left = _winkLeft > 0f ? EyeShape.Happy : eye;
            MouthShape mouth = UpdateMouth(dt);

            face.GetPropertyBlock(_block);
            _block.SetVector(EyeId, new Vector4((float)left, (float)eye, eyesCovered ? 0f : 0.72f, 0f));
            _block.SetVector(BrowId, new Vector4(_browHeight, _browAngle, _browHeight, _browAngle));
            _block.SetVector(MouthId, new Vector4((float)mouth, 1.2f, 1.2f, 0f));
            _block.SetVector(IrisId, new Vector4((float)_look.iris, _irisScale, _gaze.x, _gaze.y));
            _block.SetVector(MoodId, new Vector4(_blush, _gloom, _tear, 0f));
            face.SetPropertyBlock(_block);
        }

        private void UpdateGaze(float dt)
        {
            // Mata sentiasa bergerak sedikit, seperti mata sebenar.
            bool fixedStare = Shown == Expression.Stare || Shown == Expression.Hollow;
            if (_time > _nextDart)
            {
                _nextDart = _time + Random.Range(0.5f, 2.2f);
                _dart = fixedStare ? Vector2.zero : new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.4f, 0.4f));
            }
            Vector2 target = new Vector2(_look.gazeX, _look.gazeY) + _dart;
            if (hasGaze && head != null && !eyesCovered)
            {
                Vector3 local = Quaternion.Inverse(FaceRotation()) * (gazePoint - head.position);
                local.y -= 0.12f;
                float yaw = Mathf.Atan2(local.x, Mathf.Max(0.05f, local.z)) * Mathf.Rad2Deg;
                float pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                // Paksi x tekstur terbalik berbanding kanan watak.
                target += new Vector2(-Mathf.Clamp(yaw * 0.15f, -4.2f, 4.2f), Mathf.Clamp(pitch * 0.13f, -2.6f, 2.6f));
            }
            target.x = Mathf.Clamp(target.x, -4.6f, 4.6f);
            target.y = Mathf.Clamp(target.y, -3f, 3f);
            _gaze = Vector2.Lerp(_gaze, target, 1f - Mathf.Exp(-(fixedStare ? 7f : 20f) * dt));
        }

        // Putaran muka dalam dunia: tulang kepala dibandingkan dengan keadaan rehatnya.
        private Quaternion _headRest = Quaternion.identity;
        public void Setup(Transform headBone, Transform root)
        {
            head = headBone;
            _headRest = Quaternion.Inverse(root.rotation) * headBone.rotation;
        }
        private Quaternion FaceRotation() { return head.rotation * Quaternion.Inverse(_headRest); }

        private EyeShape UpdateEyes(float dt)
        {
            _blink += dt;
            _change += dt;
            if (_time > _nextBlink)
            {
                bool rare = Shown == Expression.Stare || Shown == Expression.Hollow || Shown == Expression.Shock;
                _blink = 0f;
                // Kadang-kadang berkelip dua kali.
                _nextBlink = _time + (rare ? Random.Range(7f, 13f) : Random.value < 0.18f ? 0.24f : Random.Range(1.8f, 4.8f));
            }
            if (eyesClosed) return EyeShape.Closed;
            EyeShape shape = _look.eye;
            if (shape == EyeShape.Happy || shape == EyeShape.Closed) return _change < 0.05f ? EyeShape.Half : shape;
            if (_blink < 0.035f || (_blink > 0.10f && _blink < 0.145f)) return EyeShape.Half;
            if (_blink < 0.10f) return EyeShape.Closed;
            return _change < 0.05f ? EyeShape.Half : shape;
        }

        // Vokal sebenar daripada VOICEVOX kepada bentuk mulut.
        private MouthShape VoiceMouth(int shape)
        {
            bool loud = Shown == Expression.Angry || Shown == Expression.Shock;
            switch (shape)
            {
                case 1: return loud ? MouthShape.Shout : MouthShape.BigA;
                case 2: return loud ? MouthShape.Grit : MouthShape.E;
                case 3: return MouthShape.SmallA;
                case 4: return loud ? MouthShape.Grit : MouthShape.E;
                case 5: return MouthShape.O;
            }
            // Mulut tertutup: ekspresi yang asalnya ternganga perlu dirapatkan.
            switch (_look.mouth)
            {
                case MouthShape.Laugh: return MouthShape.Smile;
                case MouthShape.Shout: case MouthShape.Gasp: case MouthShape.SmallA: case MouthShape.BigA: case MouthShape.O: return MouthShape.Neutral;
                default: return _look.mouth;
            }
        }

        private MouthShape UpdateMouth(float dt)
        {
            int voiced = GameAudio.MouthOf(id);
            if (voiced >= 0) return VoiceMouth(voiced);
            if (_talkLeft <= 0f) return _look.mouth;
            _talkLeft -= dt;
            _letter += _lettersPerSecond * dt;
            _mouthHold -= dt;
            if (_mouthHold > 0f) return _talkMouth;

            int i = Mathf.Clamp((int)_letter, 0, _line.Length - 1);
            bool loud = Shown == Expression.Angry || Shown == Expression.Shock || (id == CharacterId.Ruka && _line.IndexOf('!') >= 0);
            char c = char.ToLowerInvariant(_line[i]);
            MouthShape m;
            if (c == 'a') m = loud ? MouthShape.Shout : MouthShape.BigA;
            else if (c == 'i' || c == 'e' || c == 'y') m = loud ? MouthShape.Grit : MouthShape.E;
            else if (c == 'o' || c == 'u' || c == 'w') m = MouthShape.O;
            else if (c == 'm' || c == 'b' || c == 'p' || c == '.' || c == ',') m = _look.mouth;
            else m = _talkMouth == MouthShape.SmallA ? MouthShape.E : MouthShape.SmallA;
            _talkMouth = m;
            _mouthHold = 0.075f;
            return m;
        }
    }
}
