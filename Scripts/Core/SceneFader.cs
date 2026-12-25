using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TwoHearts
{
    // Peralihan antara scene: skrin menjadi gelap perlahan, satu hati berdegup sementara memuat, kemudian terang semula.
    public class SceneFader : MonoBehaviour
    {
        private const float OutSeconds = 0.32f, InSeconds = 0.5f;
        private static readonly Color Dark = new Color(0.115f, 0.055f, 0.105f);

        private static SceneFader _instance;
        public static bool Busy { get; private set; }

        private CanvasGroup _group;
        private RectTransform _heart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; Busy = false; }

        // Layar pertama permainan juga muncul perlahan dari gelap.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FirstScene() { Get().StartCoroutine(Get().Reveal(0.8f)); }

        public static void Load(string scene)
        {
            if (Busy) return;
            Busy = true;
            Get().StartCoroutine(Get().Go(scene));
        }

        private static SceneFader Get()
        {
            if (_instance != null) return _instance;
            GameObject go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SceneFader>();
            _instance.Build();
            return _instance;
        }

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            Image back = NewImage("Dark", Dark);
            back.rectTransform.anchorMin = Vector2.zero;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;

            Image heart = NewImage("Heart", new Color(0.93f, 0.42f, 0.55f));
            heart.sprite = Resources.Load<Sprite>("fader_heart");
            _heart = heart.rectTransform;
            _heart.anchorMin = _heart.anchorMax = new Vector2(1f, 0f);
            _heart.anchoredPosition = new Vector2(-92f, 88f);
            _heart.sizeDelta = new Vector2(58f, 58f);
            _group.alpha = 0f;
        }

        private Image NewImage(string imageName, Color color)
        {
            GameObject go = new GameObject(imageName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Image i = go.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        private IEnumerator Go(string scene)
        {
            for (float t = _group.alpha; t < 1f; t += Step(OutSeconds))
            {
                Show(t);
                yield return null;
            }
            Show(1f);
            AsyncOperation load = SceneManager.LoadSceneAsync(scene);
            while (!load.isDone) { Show(1f); yield return null; }
            Time.timeScale = 1f;
            // Frame pertama selepas memuat biasanya panjang. Tunggu sebentar supaya peralihan tidak tersentak.
            yield return null;
            yield return null;
            Busy = false;
            yield return Reveal(InSeconds);
        }

        private IEnumerator Reveal(float seconds)
        {
            for (float t = 1f; t > 0f; t -= Step(seconds))
            {
                if (Busy) yield break;
                Show(t);
                yield return null;
            }
            Show(0f);
        }

        private static float Step(float seconds) { return Mathf.Min(Time.unscaledDeltaTime, 0.05f) / seconds; }

        private void Show(float t)
        {
            float k = t * t * (3f - 2f * t);
            _group.alpha = k;
            AudioListener.volume = 1f - k;
            float beat = Mathf.Repeat(Time.unscaledTime * 1.15f, 1f);
            _heart.localScale = Vector3.one * (1f + 0.16f * Mathf.Exp(-beat * 9f) + 0.10f * Mathf.Exp(-Mathf.Abs(beat - 0.24f) * 16f));
        }
    }
}
