using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ElijahPrinting
{
    // The result panel after the print is revealed: your print beside the target,
    // a mark per character, 1 to 3 stars, the time and hints, a knowledge card,
    // and Retry / Next level / Hang print buttons.
    // The panel builds itself when the game starts, so there is no UI to set up by hand.
    // Put this on an empty object where the panel should float, facing the same way as the player.
    public class ResultPanel : MonoBehaviour
    {
        [Header("Links")]
        public InkingStation inking;
        public PressingStation pressing;
        [Tooltip("(Optional) Level name, meaning, knowledge card and par time")]
        public LevelInfo level;

        [Header("Fonts")]
        [Tooltip("Font for the hanja. Use NotoSerifKR-Bold SDF in Assets/shared/font")]
        public TMP_FontAsset hanjaFont;
        [Tooltip("(Optional) Font for English text. Empty = TextMesh Pro's default font")]
        public TMP_FontAsset textFont;

        [Header("Scoring")]
        [Tooltip("A correct character printed lighter than this (ink x pressure) is marked 'needs more ink or pressure'")]
        [Range(0f, 1f)] public float faintBelow = 0.25f;
        [Tooltip("Time the level with the shared stopwatch (PlayTimer in Junwoo_Typesetting), which starts when a type piece is first picked up. Off, or no stopwatch in the scene = time from when the level starts")]
        public bool useSharedStopwatch = true;

        [Header("Size and look")]
        [Tooltip("Panel width in meters")]
        public float width = 0.63f;
        [Tooltip("Button color")]
        public Color buttonColor = new Color(0.25f, 0.35f, 0.60f);
        [Tooltip("Text on the middle button")]
        public string nextButtonLabel = "Next level";

        [Header("Sound (all optional)")]
        [Tooltip("When the panel appears")]
        public AudioClip resultClip;
        [Tooltip("When the panel appears with 3 stars. Empty = use Result Clip")]
        public AudioClip perfectClip;
        [Tooltip("When a button is pressed")]
        public AudioClip buttonClip;
        [Range(0f, 1f)] public float volume = 0.8f;

        [Header("Events")]
        public UnityEvent onRetry;
        public UnityEvent onNextLevel;
        public UnityEvent onHangPrint;

        public PrintResult LastResult { get; private set; }
        public int HintsUsed { get; private set; }

        const float CanvasW = 900f, CanvasH = 600f, Row = 44f;
        const int MaxSlots = 8;

        static readonly Color Paper = new Color(0.96f, 0.93f, 0.86f);
        static readonly Color Ink = new Color(0.15f, 0.12f, 0.10f);
        static readonly Color Green = new Color(0.20f, 0.55f, 0.25f);
        static readonly Color Red = new Color(0.75f, 0.20f, 0.15f);
        static readonly Color Orange = new Color(0.85f, 0.50f, 0.10f);
        static readonly Color Grey = new Color(0.50f, 0.50f, 0.50f);
        static readonly Color Gold = new Color(0.90f, 0.70f, 0.20f);
        static readonly Color StarOff = new Color(0.80f, 0.78f, 0.72f);

        GameObject root;
        TextMeshProUGUI title, subtitle, stats, knowledge;
        readonly List<TextMeshProUGUI> printCells = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> targetCells = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> markChars = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> markTexts = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> markTargets = new List<TextMeshProUGUI>();
        readonly Image[] stars = new Image[3];
        Button hangButton;
        TextMeshProUGUI nextLabel;
        float startTime;
        float sharedStart;

        void Awake()
        {
            if (textFont == null) textFont = TMP_Settings.defaultFontAsset;
            Build();
            root.SetActive(false);
        }

        void Start()
        {
            EnsureEventSystem();
            RestartTimer();
        }

        void OnEnable()
        {
            if (pressing != null) pressing.onRevealed.AddListener(Show);
        }

        void OnDisable()
        {
            if (pressing != null) pressing.onRevealed.RemoveListener(Show);
        }

        public void RestartTimer()
        {
            startTime = Time.time;
            sharedStart = PlayTimer.Instance != null ? PlayTimer.Instance.Elapsed : 0f;
            HintsUsed = 0;
        }

        // Call this whenever the player uses a hint (costs a star)
        public void AddHint() => HintsUsed++;

        public void Show()
        {
            if (inking == null || pressing == null || inking.frame == null) return;

            var sockets = inking.frame.sockets;
            int n = Mathf.Min(sockets.Length, MaxSlots);
            var expected = new string[n];
            var actual = new string[n];
            var strength = new float[n];

            for (int i = 0; i < n; i++)
            {
                expected[i] = sockets[i] != null ? sockets[i].expectedCharacter.Trim() : "";
                var inked = i < inking.Pieces.Count ? inking.Pieces[i] : null;
                actual[i] = inked != null && inked.Piece != null ? inked.Piece.character.Trim() : "";
                strength[i] = pressing.GetPrintStrength(i);
            }

            float par = level != null ? level.parTimeSeconds : 0f;
            LastResult = PrintScorer.Score(expected, actual, strength, faintBelow, LevelSeconds(), par, HintsUsed);
            Fill(LastResult);
            root.SetActive(true);
            Play(LastResult.stars == 3 && perfectClip != null ? perfectClip : resultClip);
            Debug.Log(name + ": result " + LastResult.stars + " stars, accuracy " + Mathf.RoundToInt(LastResult.accuracy * 100f) + "%");
        }

        public void Hide() => root.SetActive(false);

        // Changes the middle button's text, e.g. "Next station" or "All done"
        public void SetNextButton(string label)
        {
            nextButtonLabel = label;
            if (nextLabel != null) nextLabel.text = label;
        }

        // Seconds spent on this level. With the shared stopwatch, counts from the first time
        // a type piece was picked up; it never stops or resets the stopwatch itself.
        float LevelSeconds()
        {
            var timer = PlayTimer.Instance;
            if (useSharedStopwatch && timer != null && (timer.IsRunning || timer.IsFinished))
                return Mathf.Max(0f, timer.Elapsed - sharedStart);
            return Time.time - startTime;
        }

        void Play(AudioClip clip)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }

        void Retry()
        {
            Play(buttonClip);
            Hide();
            pressing.ResetStation();
            inking.ResetStation();
            if (inking.frame != null && inking.frame.IsCompleted) inking.Begin();
            RestartTimer();
            onRetry.Invoke();
        }

        void NextLevel()
        {
            Play(buttonClip);
            Hide();
            onNextLevel.Invoke();
        }

        void HangPrint()
        {
            Play(buttonClip);
            hangButton.interactable = false;
            onHangPrint.Invoke();
        }

        // ---------- Filling in the panel ----------

        void Fill(PrintResult r)
        {
            title.text = "Result - " + (level != null && level.levelName != "" ? level.levelName : "Print");

            string sub = "";
            if (level != null)
            {
                sub = level.reading;
                if (level.meaning != "") sub += (sub != "" ? "  -  " : "") + level.meaning;
            }
            subtitle.text = sub;

            for (int i = 0; i < MaxSlots; i++)
            {
                bool used = i < r.expected.Length;
                printCells[i].gameObject.SetActive(used);
                targetCells[i].gameObject.SetActive(used);
                markChars[i].gameObject.SetActive(used);
                markTexts[i].gameObject.SetActive(used);
                markTargets[i].gameObject.SetActive(false);
                if (!used) continue;

                Color printed = Ink;
                printed.a = Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(r.strength[i]));
                printCells[i].text = r.actual[i];
                printCells[i].color = printed;
                targetCells[i].text = r.expected[i];
                markChars[i].text = r.actual[i];

                switch (r.marks[i])
                {
                    case SlotMark.Correct:
                        SetMark(i, "correct", Green);
                        break;
                    case SlotMark.Faint:
                        SetMark(i, "needs more ink or pressure", Grey);
                        break;
                    case SlotMark.WrongPosition:
                        SetMark(i, "wrong position", Orange);
                        break;
                    case SlotMark.WrongCharacter:
                        SetMark(i, "wrong character - should be", Red);
                        markTargets[i].text = r.expected[i];
                        markTargets[i].gameObject.SetActive(true);
                        break;
                    default:
                        SetMark(i, "empty slot", Red);
                        break;
                }
            }

            for (int s = 0; s < 3; s++) stars[s].color = s < r.stars ? Gold : StarOff;

            int secs = Mathf.FloorToInt(r.seconds);
            stats.text = (secs / 60) + ":" + (secs % 60).ToString("00") + "   " + r.hints + (r.hints == 1 ? " hint" : " hints")
                         + "   " + Mathf.RoundToInt(r.accuracy * 100f) + "%";

            knowledge.text = level != null ? level.knowledgeCard : "";
            hangButton.interactable = true;
        }

        void SetMark(int i, string text, Color color)
        {
            markTexts[i].text = text;
            markTexts[i].color = color;
        }

        // ---------- Building the panel ----------

        void Build()
        {
            root = new GameObject("ResultCanvas", typeof(RectTransform));
            root.transform.SetParent(transform, false);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            root.AddComponent<TrackedDeviceGraphicRaycaster>();

            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(CanvasW, CanvasH);
            rt.localScale = Vector3.one * (width / CanvasW);

            var bg = Box("Background", root.transform, 0, 0, CanvasW, CanvasH).gameObject.AddComponent<Image>();
            bg.color = Paper;

            title = Text("Title", 30, 18, 840, 50, 36, Ink, TextAlignmentOptions.Left, textFont);
            title.fontStyle = FontStyles.Bold;
            subtitle = Text("Subtitle", 30, 66, 840, 30, 22, Grey, TextAlignmentOptions.Left, textFont);

            Text("YourPrintLabel", 30, 104, 130, 30, 20, Grey, TextAlignmentOptions.Center, textFont).text = "Your print";
            Text("TargetLabel", 170, 104, 130, 30, 20, Grey, TextAlignmentOptions.Center, textFont).text = "Target";
            Text("MarksLabel", 330, 104, 300, 30, 20, Grey, TextAlignmentOptions.Left, textFont).text = "Marks";

            for (int i = 0; i < MaxSlots; i++)
            {
                float y = 138 + i * Row;
                printCells.Add(Text("Print" + i, 30, y, 130, Row, 36, Ink, TextAlignmentOptions.Center, hanjaFont));
                targetCells.Add(Text("Target" + i, 170, y, 130, Row, 36, Ink, TextAlignmentOptions.Center, hanjaFont));
                markChars.Add(Text("MarkChar" + i, 330, y, 44, Row, 30, Ink, TextAlignmentOptions.Center, hanjaFont));
                markTexts.Add(Text("MarkText" + i, 384, y, 320, Row, 20, Ink, TextAlignmentOptions.Left, textFont));
                markTargets.Add(Text("MarkTarget" + i, 704, y, 44, Row, 30, Red, TextAlignmentOptions.Center, hanjaFont));
            }

            for (int s = 0; s < 3; s++)
            {
                var star = Box("Star" + s, root.transform, 44 + s * 40, 506, 24, 24);
                star.localRotation = Quaternion.Euler(0, 0, 45);
                stars[s] = star.gameObject.AddComponent<Image>();
            }
            stats = Text("Stats", 30, 534, 280, 30, 20, Ink, TextAlignmentOptions.Left, textFont);

            knowledge = Text("Knowledge", 330, 496, 540, 50, 16, Ink, TextAlignmentOptions.TopLeft, textFont);
            knowledge.textWrappingMode = TextWrappingModes.Normal;

            MakeButton("Retry", 330, 550, 160, 40, Retry);
            nextLabel = MakeButton(nextButtonLabel, 505, 550, 180, 40, NextLevel).GetComponentInChildren<TextMeshProUGUI>();
            hangButton = MakeButton("Hang print", 700, 550, 170, 40, HangPrint);
        }

        RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        TextMeshProUGUI Text(string name, float x, float y, float w, float h, float size, Color color,
                             TextAlignmentOptions align, TMP_FontAsset font, Transform parent = null)
        {
            var rt = Box(name, parent != null ? parent : root.transform, x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(string label, float x, float y, float w, float h, UnityAction onClick)
        {
            var rt = Box(label + "Button", root.transform, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = buttonColor;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(onClick);

            var t = Text("Label", 0, 0, w, h, 20, Color.white, TextAlignmentOptions.Center, textFont, rt);
            t.text = label;
            return button;
        }

        // UI buttons need an EventSystem with the XR input module. mainScene has none,
        // so make one while the game runs (this does not change the scene file).
        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem (Elijah Printing)", typeof(EventSystem), typeof(XRUIInputModule));
        }
    }
}
