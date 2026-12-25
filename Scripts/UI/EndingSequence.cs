using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TwoHearts
{
    // Pengakhiran sebenar: kamera bergerak perlahan sambil teks bertukar.
    public class EndingSequence : MonoBehaviour
    {
        public Transform cameraTransform;
        public Vector3 cameraStart;
        public Vector3 cameraEnd;
        public float moveSeconds = 24f;
        public Text body;
        public Text hint;
        [TextArea(2, 5)] public string[] pages;

        private int _page;
        private float _time;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Kredit suara VOICEVOX wajib dipaparkan.
            if (GameAudio.VoiceCredit != "") pages[pages.Length - 1] += "\n" + GameAudio.VoiceCredit;
            Show();
        }

        private void Update()
        {
            _time += Time.deltaTime;
            cameraTransform.position = Vector3.Lerp(cameraStart, cameraEnd, Mathf.SmoothStep(0f, 1f, _time / moveSeconds));

            if (SceneFader.Busy) return;
            if (Keys.Down(KeyCode.Escape)) { ToTitle(); return; }
            if (!Keys.Confirm && !Keys.Click) return;
            if (_page < pages.Length - 1) { _page++; Show(); GameAudio.Sfx("page"); }
            else ToTitle();
        }

        private static void ToTitle()
        {
            GameAudio.StopSpeech();
            GameProgress.TitleSeen = false;
            SceneFader.Load(GameManager.HouseScene);
        }

        // Baris yang bermula dengan nama gadis disebut satu demi satu.
        private static IEnumerator ReadAloud(string page)
        {
            GameAudio.StopSpeech();
            yield return new WaitForSeconds(0.35f);
            foreach (string line in page.Split('\n'))
            {
                int quote = line.IndexOf(": \"");
                if (quote < 0) continue;
                CharacterId id = line.StartsWith("Karuko") ? CharacterId.Karuko : CharacterId.Ruka;
                float length = GameAudio.Speak(id, line.Substring(quote + 3).TrimEnd('"'));
                yield return new WaitForSeconds(length + 0.35f);
            }
        }

        private void Show()
        {
            body.text = pages[_page];
            StopAllCoroutines();
            StartCoroutine(ReadAloud(pages[_page]));
            hint.text = _page < pages.Length - 1 ? "SPACE  Continue" : "SPACE  Back to title";
        }
    }
}
