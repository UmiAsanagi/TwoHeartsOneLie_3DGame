using System;
using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Antara muka Special Mode: jantungnya, pilihan, gambar, renungan mata dan halaman kenangan.
    public class DateHud : MonoBehaviour
    {
        [Header("Jantungnya")]
        public CanvasGroup heartGroup;
        public RectTransform heart;
        public Image heartImage;
        public Text bpmText;
        public Text heartLabel;
        public RectTransform heartFill;

        [Header("Objektif dan kekunci")]
        public CanvasGroup objectiveGroup;
        public Text objectiveText;
        public CanvasGroup promptGroup;
        public Text promptKey, promptText;

        [Header("Pilihan")]
        public CanvasGroup choiceGroup;
        public Button[] choiceButtons;
        public Text[] choiceTexts;

        [Header("Cincin")]
        public CanvasGroup ringGroup;
        public Image ringFill, ringTrack;
        public Sprite ringSmall, ringLarge;
        public RectTransform ringPulse;
        public Text ringText;

        [Header("Gambar")]
        public CanvasGroup cameraFrame;
        public Text cameraText;
        public Image flash;
        public RectTransform polaroid;
        public RawImage polaroidPhoto;
        public Text polaroidText;

        [Header("Pilih gadis")]
        public GameObject selectScreen;
        public Button pickKaruko, pickRuka, selectBack;
        public GameObject namePanel;
        public Text nameTitle;
        public InputField nameInput;
        public Button nameStart, nameBack;
        public RawImage[] savedPhotos;

        [Header("Kenangan")]
        public GameObject memoryScreen;
        public RawImage memoryPhoto;
        public GameObject memoryNoPhoto;
        public Text memoryEnding, memoryLetter, memoryStats;
        public Button memoryAgain, memoryTitle;

        [Header("Jeda")]
        public GameObject pauseScreen;
        public Button resumeButton, pauseTitle;

        public Color karukoColor = new Color(0.78f, 0.20f, 0.29f);
        public Color rukaColor = new Color(0.24f, 0.47f, 0.79f);

        public bool IsChoosing { get; private set; }
        public int Picked { get; private set; }
        public float Hearts { get; private set; }
        public int Bpm { get { return Mathf.RoundToInt(Mathf.Lerp(72f, 148f, _shown / 100f)); } }

        private float _shown, _beat, _pop;
        private string _objective = "", _prompt = "";
        private float _polaroidTime = 99f;

        private void Awake()
        {
            foreach (CanvasGroup g in new[] { heartGroup, objectiveGroup, promptGroup, choiceGroup, ringGroup, cameraFrame }) g.alpha = 0f;
            choiceGroup.blocksRaycasts = choiceGroup.interactable = false;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int pick = i;
                choiceButtons[i].onClick.AddListener(delegate { Pick(pick); });
            }
            polaroid.gameObject.SetActive(false);
            flash.color = Color.clear;
            memoryScreen.SetActive(false);
            pauseScreen.SetActive(false);
            namePanel.SetActive(false);
        }

        public void SetGirl(CharacterId id)
        {
            Color c = id == CharacterId.Karuko ? karukoColor : rukaColor;
            heartImage.color = c;
            heartFill.GetComponent<Image>().color = c;
            ringFill.color = c;
            heartLabel.text = id + "'s heartbeat";
            foreach (Button b in choiceButtons) b.targetGraphic.color = Color.Lerp(c, new Color(0.12f, 0.06f, 0.12f), 0.30f);
        }

        public void ShowHeart(bool on) { heartGroup.alpha = on ? 1f : 0f; }

        public void AddHearts(float amount)
        {
            Hearts = Mathf.Clamp(Hearts + amount, 0f, 100f);
            if (amount <= 0f) return;
            _pop = 1f;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, heart.position);
            UiBurst.Play(heart, at, heartImage.color, amount >= 8f ? 14 : 8);
            if (amount >= 8f) GameAudio.Sfx("heart_up", 0.8f);
        }

        public void Objective(string text) { _objective = text; if (text != "") { objectiveText.text = text; } }
        public void Prompt(string key, string text) { _prompt = text; if (text != "") { promptKey.text = key; promptText.text = text; } }
        public void ClearPrompt() { _prompt = ""; }

        // ---------- Pilihan ----------

        public void Ask(string[] options)
        {
            Picked = -1;
            IsChoosing = true;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                choiceButtons[i].gameObject.SetActive(i < options.Length);
                if (i < options.Length) choiceTexts[i].text = (i + 1) + "   " + options[i];
            }
            choiceGroup.blocksRaycasts = choiceGroup.interactable = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Pick(int index)
        {
            if (!IsChoosing || !choiceButtons[index].gameObject.activeSelf) return;
            Picked = index;
            IsChoosing = false;
            choiceGroup.blocksRaycasts = choiceGroup.interactable = false;
            GameAudio.Sfx("ui_click");
        }

        // ---------- Cincin renungan dan genggaman ----------

        public void Ring(bool on, float fill, string text)
        {
            ringGroup.alpha = Mathf.MoveTowards(ringGroup.alpha, on ? 1f : 0f, Time.deltaTime * 5f);
            ringFill.fillAmount = fill;
            if (on) ringText.text = text;
        }

        // Cincin besar dan nipis mengelilingi wajahnya, cincin kecil untuk genggaman tangan.
        public void RingAroundFace(bool around)
        {
            foreach (Image i in new[] { ringTrack, ringFill })
            {
                i.sprite = around ? ringLarge : ringSmall;
                i.rectTransform.sizeDelta = Vector2.one * (around ? 470f : 170f);
            }
            ringText.rectTransform.anchoredPosition = new Vector2(0f, around ? -262f : 252f);
        }

        // pulse: 0 (besar) hingga 1 (tepat pada cincin). Negatif bermakna disembunyikan.
        public void Pulse(float pulse)
        {
            ringPulse.gameObject.SetActive(pulse >= 0f);
            if (pulse >= 0f) ringPulse.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, pulse);
        }

        // ---------- Gambar ----------

        public void CameraFrame(bool on, string text = "") { cameraFrame.alpha = on ? 1f : 0f; if (on) cameraText.text = text; }
        public void Flash() { flash.color = Color.white; }

        public void ShowPolaroid(Texture photo, string caption)
        {
            polaroid.gameObject.SetActive(true);
            polaroidPhoto.texture = photo;
            polaroidText.text = caption;
            _polaroidTime = 0f;
        }

        // ---------- Kenangan ----------

        public void ShowMemory(string ending, string letter, string stats, Texture photo, CharacterId id)
        {
            memoryScreen.SetActive(true);
            memoryEnding.text = ending;
            memoryEnding.color = id == CharacterId.Karuko ? karukoColor : rukaColor;
            // Jarak antara perenggan dirapatkan supaya surat muat di atas butang.
            memoryLetter.text = letter.Replace("\n\n", "\n<size=17>\n</size>");
            memoryStats.text = stats;
            memoryPhoto.texture = photo;
            memoryPhoto.gameObject.SetActive(photo != null);
            memoryNoPhoto.SetActive(photo == null);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _shown = Mathf.MoveTowards(_shown, Hearts, dt * 14f);
            heartFill.anchorMax = new Vector2(_shown / 100f, 1f);
            bpmText.text = Bpm + " bpm";

            // Jantung berdenyut mengikut bpm sebenar, dua degupan seperti jantung manusia.
            _beat = Mathf.Repeat(_beat + dt * Bpm / 60f, 1f);
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 1.6f);
            float thump = Mathf.Exp(-_beat * 9f) + 0.6f * Mathf.Exp(-Mathf.Repeat(_beat - 0.22f, 1f) * 9f);
            heart.localScale = Vector3.one * (1f + 0.16f * thump + 0.35f * _pop);

            objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, _objective != "" ? 1f : 0f, dt * 3f);
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, _prompt != "" ? 1f : 0f, dt * 6f);
            choiceGroup.alpha = Mathf.MoveTowards(choiceGroup.alpha, IsChoosing ? 1f : 0f, dt * 5f);
            flash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(flash.color.a, 0f, dt * 1.9f));

            if (IsChoosing && !pauseScreen.activeSelf)
                for (int i = 0; i < choiceButtons.Length; i++)
                    if (Keys.Down(KeyCode.Alpha1 + i) || Keys.Down(KeyCode.Keypad1 + i)) Pick(i);

            if (_polaroidTime < 5f)
            {
                _polaroidTime += dt;
                float show = 1f - Mathf.Pow(1f - Mathf.Clamp01(_polaroidTime / 0.5f), 3f), hide = Mathf.Clamp01((_polaroidTime - 4.4f) / 0.5f);
                polaroid.anchoredPosition = new Vector2(-70f, Mathf.Lerp(-560f, 250f, show) - 830f * hide * hide);
                polaroid.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-16f, -5f, show));
                // Gambar timbul perlahan-lahan seperti filem segera.
                float c = Mathf.Clamp01(_polaroidTime / 1.6f);
                polaroidPhoto.color = new Color(c, c, Mathf.Lerp(0.2f, 1f, c), 1f);
                if (_polaroidTime >= 5f) polaroid.gameObject.SetActive(false);
            }
        }
    }
}
