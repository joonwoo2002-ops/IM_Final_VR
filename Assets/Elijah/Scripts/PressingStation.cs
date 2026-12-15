using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

namespace ElijahPrinting
{
    // Runs pressing and the reveal, after InkingStation is done.
    // 1. All type inked: the paper and rubbing pad appear.
    // 2. Paper snapped onto the frame: pressing starts, and the ink ball and bowl hide.
    // 3. Rubbing over each slot builds that slot's pressure (0 to 1).
    // 4. Every slot pressed enough, then the paper lifted: the print fades in on the paper.
    // Later steps (scoring) read GetPressure() and GetPrintStrength() per slot.
    public class PressingStation : MonoBehaviour
    {
        [Header("Links")]
        public InkingStation inking;
        public PaperSocket paperSocket;
        public PrintPaper paper;
        public RubbingPad pad;

        [Tooltip("Objects shown once all type is inked, e.g. the paper, the rubbing pad, a hint panel")]
        public GameObject[] showAfterInking;

        [Header("Pressing")]
        [Tooltip("Meters of rubbing over one slot to reach full pressure")]
        public float rubDistanceForFull = 0.25f;
        [Tooltip("Pressure every slot needs before the paper can be lifted to reveal the print. Too little shows on the result panel")]
        [Range(0.01f, 1f)] public float minPressurePerSlot = 0.3f;
        [Tooltip("How far above a slot the pad tip still counts as touching, in meters")]
        public float contactHeight = 0.06f;
        [Tooltip("How far sideways from a slot's center the pad still counts, in meters. 0 = half the distance between slots")]
        public float slotRadius = 0f;

        [Header("Reveal")]
        public float revealTime = 1.5f;

        [Header("Sound (all optional)")]
        [Tooltip("When the paper snaps onto the frame")]
        public AudioClip paperPlaceClip;
        [Tooltip("Loops while the pad rubs over a character")]
        public AudioClip rubLoopClip;
        [Tooltip("When every character is pressed enough")]
        public AudioClip pressingDoneClip;
        [Tooltip("When the paper is lifted and the print appears")]
        public AudioClip revealClip;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0f, 1f)] public float rubVolume = 0.5f;

        [Header("Events")]
        public UnityEvent onPressingStarted;
        public UnityEvent onPressingDone;
        public UnityEvent onRevealed;

        public bool IsActive { get; private set; }
        public bool IsDone { get; private set; }
        public bool IsRevealed { get; private set; }
        public bool CanAcceptPaper => inking != null && inking.AllInked && !IsRevealed;

        Transform[] slots = new Transform[0];
        float[] pressure = new float[0];
        Vector3 lastTip;
        bool hadTip;
        float buzzDistance;
        float radius;
        AudioSource rubSource;
        float lastRubTime = -1f;

        void Awake()
        {
            SetVisible(false);
        }

        void OnEnable()
        {
            if (inking != null) inking.onAllInked.AddListener(OnAllInked);
            if (paperSocket != null)
            {
                paperSocket.selectEntered.AddListener(OnPaperPlaced);
                paperSocket.selectExited.AddListener(OnPaperLifted);
            }
        }

        void OnDisable()
        {
            if (inking != null) inking.onAllInked.RemoveListener(OnAllInked);
            if (paperSocket != null)
            {
                paperSocket.selectEntered.RemoveListener(OnPaperPlaced);
                paperSocket.selectExited.RemoveListener(OnPaperLifted);
            }
        }

        void OnAllInked() => SetVisible(true);

        void OnPaperPlaced(SelectEnterEventArgs args)
        {
            if (IsActive || IsRevealed || inking == null || inking.frame == null) return;

            var sockets = inking.frame.sockets;
            Transform attach = paperSocket.attachTransform != null ? paperSocket.attachTransform : paperSocket.transform;
            slots = new Transform[sockets.Length];
            pressure = new float[sockets.Length];
            var local = new Vector3[sockets.Length];
            var chars = new string[sockets.Length];

            for (int i = 0; i < sockets.Length; i++)
            {
                slots[i] = sockets[i] != null ? sockets[i].transform : null;
                // Where this slot is relative to the paper once it sits in the socket
                local[i] = slots[i] != null ? attach.InverseTransformPoint(slots[i].position) : Vector3.zero;

                var inked = i < inking.Pieces.Count ? inking.Pieces[i] : null;
                chars[i] = inked != null && inked.Piece != null ? inked.Piece.character.Trim() : "";
            }

            if (paper != null) paper.Prepare(local, chars);
            radius = slotRadius > 0f ? slotRadius : AutoRadius();

            inking.End();
            IsActive = true;
            hadTip = false;
            Debug.Log(name + ": pressing started");
            PlayAt(paperPlaceClip, paperSocket.transform.position);
            onPressingStarted.Invoke();
        }

        void OnPaperLifted(SelectExitEventArgs args)
        {
            if (!IsDone || IsRevealed) return;

            IsRevealed = true;
            IsActive = false;
            if (pad != null) pad.gameObject.SetActive(false);
            if (paper != null) PlayAt(revealClip, paper.transform.position);

            var strengths = new float[slots.Length];
            for (int i = 0; i < slots.Length; i++) strengths[i] = GetPrintStrength(i);

            if (paper != null)
            {
                StartCoroutine(paper.Reveal(strengths, revealTime, () =>
                {
                    Debug.Log(name + ": print revealed");
                    onRevealed.Invoke();
                }));
            }
            else
            {
                onRevealed.Invoke();
            }
        }

        void Update()
        {
            UpdateRubSound();
            if (!IsActive || IsDone || pad == null || paperSocket == null) return;
            if (!pad.IsHeld || !paperSocket.hasSelection)
            {
                hadTip = false;
                return;
            }

            Vector3 tip = pad.TipPosition;
            Vector3 up = paperSocket.transform.up;
            Vector3 move = hadTip ? Vector3.ProjectOnPlane(tip - lastTip, up) : Vector3.zero;
            lastTip = tip;
            hadTip = true;

            float step = move.magnitude;
            if (step <= 0f || step > 0.1f) return; // ignore standing still and sudden jumps

            bool rubbing = false;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                Vector3 offset = tip - slots[i].position;
                float height = Vector3.Dot(offset, up);
                if (height < -0.01f || height > contactHeight) continue;
                if (Vector3.ProjectOnPlane(offset, up).magnitude > radius) continue;

                pressure[i] = Mathf.Clamp01(pressure[i] + step / rubDistanceForFull);
                rubbing = true;
            }

            if (rubbing)
            {
                lastRubTime = Time.time;
                buzzDistance += step;
                if (buzzDistance > 0.02f)
                {
                    buzzDistance = 0f;
                    pad.Buzz(0.15f, 0.03f);
                }
                CheckDone();
            }
        }

        void CheckDone()
        {
            foreach (float p in pressure)
            {
                if (p < minPressurePerSlot) return;
            }
            IsDone = true;
            pad.Buzz(0.5f, 0.15f);
            lastRubTime = -1f; // stop the rubbing sound now
            PlayAt(pressingDoneClip, paperSocket.transform.position);
            Debug.Log(name + ": pressing done, lift the paper");
            onPressingDone.Invoke();
        }

        void PlayAt(AudioClip clip, Vector3 position)
        {
            if (clip != null) AudioSource.PlayClipAtPoint(clip, position, volume);
        }

        // Plays the rubbing loop while the pad is moving over a character, stops shortly after
        void UpdateRubSound()
        {
            if (rubLoopClip == null || pad == null) return;

            bool rubbingNow = lastRubTime >= 0f && Time.time - lastRubTime < 0.15f;
            if (rubbingNow)
            {
                if (rubSource == null)
                {
                    rubSource = pad.gameObject.AddComponent<AudioSource>();
                    rubSource.clip = rubLoopClip;
                    rubSource.loop = true;
                    rubSource.playOnAwake = false;
                    rubSource.spatialBlend = 1f; // comes from the pad
                }
                rubSource.volume = rubVolume;
                if (!rubSource.isPlaying) rubSource.Play();
            }
            else if (rubSource != null && rubSource.isPlaying)
            {
                rubSource.Stop();
            }
        }

        // Pressure on this slot (0 to 1)
        public float GetPressure(int slot)
        {
            return slot >= 0 && slot < pressure.Length ? pressure[slot] : 0f;
        }

        // How dark this slot printed (ink x pressure, 0 to 1)
        public float GetPrintStrength(int slot)
        {
            return inking != null ? inking.GetInk(slot) * GetPressure(slot) : 0f;
        }

        // For Retry: clears pressure and the print, and hides the paper and pad
        public void ResetStation()
        {
            IsActive = false;
            IsDone = false;
            IsRevealed = false;
            pressure = new float[0];
            slots = new Transform[0];
            SetVisible(false); // hide first, so a held paper or pad is let go
            if (paper != null)
            {
                paper.Clear();
                paper.ReturnHome();
            }
            if (pad != null) pad.ReturnHome();
        }

        float AutoRadius()
        {
            float min = float.MaxValue;
            for (int i = 0; i < slots.Length; i++)
                for (int j = i + 1; j < slots.Length; j++)
                    if (slots[i] != null && slots[j] != null)
                        min = Mathf.Min(min, Vector3.Distance(slots[i].position, slots[j].position));
            return min < float.MaxValue ? min * 0.5f : 0.04f;
        }

        void SetVisible(bool visible)
        {
            if (showAfterInking == null) return;
            foreach (var go in showAfterInking)
            {
                if (go != null) go.SetActive(visible);
            }
        }
    }
}
