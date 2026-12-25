using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Meter syak seorang watak: muka hidup yang meniru perasaannya, status, bar dan nombor terapung.
    public class SuspicionMeterUI : MonoBehaviour
    {
        public CharacterId id;
        public RectTransform chip;
        public Image chipRing;
        public Text status;
        public RectTransform fill;
        public Image fillImage;
        public Text delta;
        public Color calmColor;
        [System.NonSerialized] public CharacterVisual actor;

        private float _shown = -1f, _last;
        private float _change, _quiet, _deltaAge = 9f;
        private float _shake, _pop;
        private Vector2 _deltaHome, _chipHome;
        private int _stage;

        private void Awake()
        {
            _deltaHome = delta.rectTransform.anchoredPosition;
            _chipHome = chip.anchoredPosition;
            delta.color = Color.clear;
        }

        public void Refresh(float value)
        {
            float dt = Time.deltaTime;
            if (_shown < 0f) { _shown = _last = value; }
            _shown = Mathf.Lerp(_shown, value, 1f - Mathf.Exp(-10f * dt));
            fill.anchorMax = new Vector2(Mathf.Clamp01(_shown / 100f), 1f);
            CountChange(value, dt);

            int stage = value >= 85f ? 3 : value >= 60f ? 2 : value >= 30f ? 1 : 0;
            if (stage != _stage) { _pop = 1f; if (stage > _stage) _shake = 1f; _stage = stage; }
            status.text = stage == 3 ? "Almost caught!" : stage == 2 ? "Danger" : stage == 1 ? "Suspicious" : "Calm";
            status.color = stage >= 2 ? Color.Lerp(calmColor, new Color(0.55f, 0.05f, 0.12f), Mathf.PingPong(Time.time * 3f, 1f)) : calmColor;
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 3f);
            status.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(_pop * Mathf.PI));

            float pulse = stage >= 2 ? Mathf.PingPong(Time.time * (stage == 3 ? 4f : 2f), 1f) : 0f;
            fillImage.color = Color.Lerp(calmColor, Color.white, pulse * 0.35f);
            chipRing.color = Color.Lerp(calmColor, new Color(1f, 0.30f, 0.35f), pulse);
            chip.localScale = Vector3.one * (1f + pulse * 0.05f + 0.10f * Mathf.Sin(_pop * Mathf.PI));
            _shake = Mathf.MoveTowards(_shake, stage == 3 ? 0.25f : 0f, dt * 2f);
            chip.anchoredPosition = _chipHome + new Vector2(Mathf.Sin(Time.time * 61f), Mathf.Cos(Time.time * 53f)) * (6f * _shake);

            Mirror();
        }

        // Potret kecil meniru ekspresi watak sebenar, termasuk bibirnya semasa bercakap.
        private void Mirror()
        {
            PortraitStage stage = PortraitStage.Get(id);
            if (stage == null || actor == null) return;
            // Semasa soal jawab, AlibiPanel yang mengawal studio yang sama.
            if (actor.gameManager.State == GameState.Alibi) return;
            stage.face.eyesClosed = actor.face.eyesCovered;
            stage.SetScene(BodyPose.None, actor.face.Shown);
        }

        // Kumpulkan perubahan kecil, kemudian papar sebagai satu nombor.
        private void CountChange(float value, float dt)
        {
            float d = value - _last;
            _last = value;
            bool drifting = d <= 0f && d > -4f * dt - 0.01f;
            if (!drifting) { _change += d; _quiet = 0f; }
            else _quiet += dt;

            _deltaAge += dt;
            if (Mathf.Abs(_change) >= 1f && (_quiet > 0.25f || Mathf.Abs(_change) >= 12f))
            {
                delta.text = (_change > 0f ? "+" : "") + Mathf.RoundToInt(_change);
                _deltaAge = 0f;
                if (_change >= 4f) _shake = Mathf.Max(_shake, 0.7f);
                _change = 0f;
            }
            float t = Mathf.Clamp01(_deltaAge / 1.3f);
            bool worse = delta.text.StartsWith("+");
            Color c = worse ? new Color(0.86f, 0.12f, 0.20f) : new Color(0.16f, 0.60f, 0.38f);
            c.a = t >= 1f ? 0f : 1f - t * t;
            delta.color = c;
            delta.rectTransform.anchoredPosition = _deltaHome + Vector2.up * (46f * (1f - Mathf.Pow(1f - t, 3f)));
            delta.rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Clamp01(1f - _deltaAge * 6f));
        }

        public void Speak(string line, float lettersPerSecond)
        {
            PortraitStage stage = PortraitStage.Get(id);
            if (stage != null) stage.face.Talk(line, lettersPerSecond);
        }
    }
}
