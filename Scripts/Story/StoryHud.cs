using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Sari kata, kotak hitam gaya filem, kad tajuk dan pudar. Dikongsi oleh babak cerita dan Special Mode.
    public class StoryHud : MonoBehaviour
    {
        public CanvasGroup lineBox;
        public Image nameBack;
        public Text nameText;
        public Text lineText;
        public Text hint;
        public RectTransform barTop, barBottom;
        public Image fade;
        public CanvasGroup titleGroup;
        public Text titleBig, titleSmall;
        public Color karukoColor = new Color(0.78f, 0.20f, 0.29f);
        public Color rukaColor = new Color(0.24f, 0.47f, 0.79f);

        [System.NonSerialized] public bool paused;
        // Digunakan oleh ujian automatik untuk menekan "terus" tanpa papan kekunci.
        public static bool AutoAdvance;

        private float _bars, _barsTarget;
        private float _fadeAlpha = 1f, _fadeTarget, _fadeSpeed = 1f;
        private Color _fadeColor = new Color(0.06f, 0.03f, 0.07f);
        private string _full = "";
        private float _letters;
        private Text _typing;

        private void Awake()
        {
            lineBox.alpha = 0f;
            titleGroup.alpha = 0f;
            hint.text = "";
            fade.gameObject.SetActive(true);
            ApplyFade();
        }

        public static bool Pressed()
        {
            return Keys.Down(KeyCode.Space) || Keys.Down(KeyCode.Return) || Keys.Click;
        }

        public void Bars(bool on) { _barsTarget = on ? 1f : 0f; }

        public void Fade(Color color, float alpha, float seconds)
        {
            if (_fadeAlpha < 0.02f || seconds <= 0f) _fadeColor = color;
            _fadeTarget = alpha;
            _fadeSpeed = 1f / Mathf.Max(0.01f, seconds);
            if (seconds <= 0f) _fadeAlpha = alpha;
            ApplyFade();
        }

        public IEnumerator FadeTo(Color color, float alpha, float seconds)
        {
            Fade(color, alpha, seconds);
            while (!Mathf.Approximately(_fadeAlpha, _fadeTarget)) yield return null;
        }

        private void ApplyFade()
        {
            fade.color = new Color(_fadeColor.r, _fadeColor.g, _fadeColor.b, _fadeAlpha);
            fade.enabled = _fadeAlpha > 0.001f;
        }

        // Dialog bersuara. Boleh dipercepatkan dengan Space atau klik.
        public IEnumerator Say(Actor who, string key, string shown, float after = 0.35f)
        {
            bool karuko = who.id == CharacterId.Karuko;
            nameText.text = karuko ? "Karuko" : "Ruka";
            nameBack.color = karuko ? karukoColor : rukaColor;
            nameBack.gameObject.SetActive(true);
            float length = who.Say(key);
            Type(lineText, shown);
            yield return Wait(length + after);
            GameAudio.StopSpeech();
            who.face.StopTalking();
            _typing = null;
            lineText.text = shown;
        }

        // Fikiran pemain: tiada suara, hanya teks.
        public IEnumerator Think(string text, float extra = 0.9f)
        {
            Clear();
            nameBack.gameObject.SetActive(false);
            Type(lineText, text);
            yield return Wait(text.Length / 17f + extra);
        }

        public void Clear()
        {
            _typing = null;
            _full = "";
            lineText.text = "";
        }

        private void Type(Text target, string text)
        {
            _typing = target;
            _full = text;
            _letters = 0f;
            target.text = "";
        }

        public IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                yield return null;
                if (paused) continue;
                t += Time.deltaTime;
                if (t <= 0.25f || !Pressed()) continue;
                // Tekanan pertama menghabiskan teks yang sedang ditaip. Tekanan kedua meneruskan cerita.
                if (_typing != null && _letters < _full.Length) { _letters = _full.Length; continue; }
                yield break;
            }
        }

        public IEnumerator Title(string big, string small, float seconds = 2.6f)
        {
            titleBig.text = big;
            titleSmall.text = small;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                titleGroup.alpha = Mathf.Clamp01(Mathf.Min(t / 0.5f, (seconds - t) / 0.6f));
                titleGroup.transform.localScale = Vector3.one * (1f + 0.03f * t / seconds);
                yield return null;
            }
            titleGroup.alpha = 0f;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, _fadeTarget, _fadeSpeed * dt);
            ApplyFade();

            _bars = Mathf.Lerp(_bars, _barsTarget, 1f - Mathf.Exp(-5f * dt));
            barTop.anchoredPosition = new Vector2(0f, Mathf.Lerp(120f, 0f, _bars));
            barBottom.anchoredPosition = new Vector2(0f, Mathf.Lerp(-120f, 0f, _bars));

            if (_typing != null)
            {
                _letters += Time.deltaTime * 46f;
                _typing.text = _full.Substring(0, Mathf.Clamp((int)_letters, 0, _full.Length));
            }
            lineBox.alpha = Mathf.MoveTowards(lineBox.alpha, lineText.text != "" ? 1f : 0f, dt * 6f);
        }
    }
}
