using System.Collections;
using TMPro;
using UnityEngine;

namespace ElijahPrinting
{
    // A floating text banner that tells the player when they finished a printing step
    // and what to do next. Put it on an empty object above the bench, facing the same way
    // as the player. It builds its own text when the game starts.
    public class StepMessage : MonoBehaviour
    {
        [Header("Links")]
        public InkingStation inking;
        public PressingStation pressing;
        public ResultPanel result;

        [Header("Messages (English only: the shared font has no Hangul yet)")]
        public string inkingStarted = "Type set!  Dip the ink ball in the bowl, then dab every piece";
        public string allInked = "All type inked!  Lay the paper on the frame";
        public string pressingStarted = "Paper placed!  Rub over every character with the pad";
        public string pressingDone = "Pressing done!  Lift the paper to see your print";
        public string revealed = "Your print is ready!";
        public string retry = "Try again!  Ink the type";
        [Tooltip("{0} = the size that fits: small, medium or large")]
        public string wrongPaper = "Wrong paper size!  This frame needs the {0} paper";

        [Header("Look")]
        [Tooltip("(Optional) Empty = TextMesh Pro's default font")]
        public TMP_FontAsset font;
        public float fontSize = 0.6f;
        [Tooltip("Banner width in meters")]
        public float width = 0.9f;
        public Color color = new Color(0.15f, 0.12f, 0.10f);
        public Color flashColor = new Color(0.85f, 0.55f, 0.10f);
        [Tooltip("Seconds the text glows after a step is finished")]
        public float flashTime = 0.6f;
        [Tooltip("Hide the message after this many seconds. 0 = keep it until the next step")]
        public float hideAfter = 0f;

        [Header("Sound")]
        [Tooltip("(Optional) Played when a step is finished")]
        public AudioClip stepClip;
        [Range(0f, 1f)] public float volume = 0.8f;

        TextMeshPro text;
        Coroutine running;

        void Awake()
        {
            var go = new GameObject("StepMessageText");
            go.transform.SetParent(transform, false);
            text = go.AddComponent<TextMeshPro>();
            text.font = font != null ? font : TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.sizeDelta = new Vector2(width, 0.3f);
            text.text = "";
        }

        void OnEnable()
        {
            if (inking != null)
            {
                inking.onInkingStarted.AddListener(OnInkingStarted);
                inking.onAllInked.AddListener(OnAllInked);
            }
            if (pressing != null)
            {
                pressing.onPressingStarted.AddListener(OnPressingStarted);
                pressing.onPressingDone.AddListener(OnPressingDone);
                pressing.onRevealed.AddListener(OnRevealed);
                pressing.onWrongPaper.AddListener(OnWrongPaper);
            }
            if (result != null) result.onRetry.AddListener(OnRetry);
        }

        void OnDisable()
        {
            if (inking != null)
            {
                inking.onInkingStarted.RemoveListener(OnInkingStarted);
                inking.onAllInked.RemoveListener(OnAllInked);
            }
            if (pressing != null)
            {
                pressing.onPressingStarted.RemoveListener(OnPressingStarted);
                pressing.onPressingDone.RemoveListener(OnPressingDone);
                pressing.onRevealed.RemoveListener(OnRevealed);
                pressing.onWrongPaper.RemoveListener(OnWrongPaper);
            }
            if (result != null) result.onRetry.RemoveListener(OnRetry);
        }

        void OnInkingStarted() => Show(inkingStarted);
        void OnAllInked() => Show(allInked);
        void OnPressingStarted() => Show(pressingStarted);
        void OnPressingDone() => Show(pressingDone);
        void OnRevealed() => Show(revealed);
        void OnRetry() => Show(retry, false);
        void OnWrongPaper() => Show(string.Format(wrongPaper, pressing.RequiredSize.ToString().ToLower()), false);

        // Shows a message. Other scripts can call this too
        public void Show(string message, bool finishedStep = true)
        {
            if (text == null || string.IsNullOrEmpty(message)) return;
            Debug.Log("[Step] " + message);
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(Play(message, finishedStep));
        }

        public void Hide()
        {
            if (running != null) StopCoroutine(running);
            if (text != null) text.text = "";
        }

        IEnumerator Play(string message, bool finishedStep)
        {
            text.text = message;

            if (finishedStep && stepClip != null)
                AudioSource.PlayClipAtPoint(stepClip, transform.position, volume);

            // Glow, then settle back, and pop in slightly bigger
            float t = 0f;
            while (t < flashTime)
            {
                t += Time.deltaTime;
                float k = flashTime > 0f ? Mathf.Clamp01(t / flashTime) : 1f;
                text.color = Color.Lerp(finishedStep ? flashColor : color, color, k);
                text.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, k);
                yield return null;
            }
            text.color = color;
            text.transform.localScale = Vector3.one;

            if (hideAfter > 0f)
            {
                yield return new WaitForSeconds(hideAfter);
                text.text = "";
            }
            running = null;
        }
    }
}
