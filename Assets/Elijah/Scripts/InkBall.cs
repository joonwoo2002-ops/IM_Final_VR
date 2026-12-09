using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElijahPrinting
{
    // The ink ball the player holds. Dip it in the ink bowl, then dab the type in the frame.
    // Each dab adds ink to that piece and uses up some of the ball's ink.
    [RequireComponent(typeof(XRGrabInteractable))]
    public class InkBall : MonoBehaviour
    {
        [Header("Ink")]
        [Tooltip("Ink in the ball right now (0 = empty, 1 = full)")]
        [Range(0f, 1f)] public float load = 0f;
        [Tooltip("Ink one dab puts on a piece. About 3 dabs fully ink a piece at 0.35")]
        [Range(0f, 1f)] public float inkPerDab = 0.35f;
        [Tooltip("Ink one dab uses up from the ball. About 6 dabs per dip at 0.15")]
        [Range(0f, 1f)] public float loadPerDab = 0.15f;
        [Tooltip("Seconds before the same piece can be dabbed again (stops one touch counting twice)")]
        public float dabCooldown = 0.2f;

        [Header("Links")]
        [Tooltip("(Optional) Only type in this station's frame can be inked, and only while inking is on")]
        public InkingStation station;

        [Header("Look and feel")]
        [Tooltip("(Optional) The ball's renderer. It darkens as it holds more ink")]
        public Renderer ballRenderer;
        public Color emptyColor = new Color(0.85f, 0.8f, 0.7f);
        public AudioClip dabClip;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 1f)] public float hapticAmplitude = 0.3f;
        public float hapticDuration = 0.05f;

        public bool IsHeld => grab != null && grab.isSelected;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        XRGrabInteractable grab;
        HapticImpulsePlayer haptics;
        MaterialPropertyBlock block;
        readonly Dictionary<TypePiece, float> lastDabTime = new Dictionary<TypePiece, float>();

        HomePose home;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            block = new MaterialPropertyBlock();
            home = new HomePose(transform);
            UpdateLook();
        }

        // For Retry: empties the ball and puts it back where it started
        public void ResetBall()
        {
            if (home == null) return; // never shown yet, so it never moved
            load = 0f;
            lastDabTime.Clear();
            home.Restore();
            UpdateLook();
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            haptics = args.interactorObject.transform.GetComponentInParent<HapticImpulsePlayer>();
        }

        void OnReleased(SelectExitEventArgs args)
        {
            haptics = null;
        }

        public void Refill(InkBowl bowl)
        {
            if (!IsHeld) return;
            load = Mathf.Clamp01(load + bowl.refillAmount);
            UpdateLook();
            Buzz(hapticAmplitude * 0.5f);
            if (bowl.dipClip != null) AudioSource.PlayClipAtPoint(bowl.dipClip, bowl.transform.position, bowl.volume);
        }

        public void TryDab(TypePiece piece)
        {
            if (!IsHeld) return;
            if (station != null && !station.AcceptsInk(piece)) return;
            if (load <= 0f) return;

            if (lastDabTime.TryGetValue(piece, out float last) && Time.time - last < dabCooldown) return;
            lastDabTime[piece] = Time.time;

            // An almost-empty ball still inks a little
            float strength = loadPerDab > 0f ? Mathf.Clamp01(load / loadPerDab) : 1f;
            load = Mathf.Max(0f, load - loadPerDab);

            InkableType.For(piece).AddInk(inkPerDab * strength);

            UpdateLook();
            Buzz(hapticAmplitude);
            if (dabClip != null) AudioSource.PlayClipAtPoint(dabClip, piece.transform.position, volume);
        }

        void Buzz(float amplitude)
        {
            if (haptics != null) haptics.SendHapticImpulse(amplitude, hapticDuration);
        }

        void UpdateLook()
        {
            if (ballRenderer == null) return;
            ballRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColor, Color.Lerp(emptyColor, InkableType.InkColor, load));
            ballRenderer.SetPropertyBlock(block);
        }
    }
}
