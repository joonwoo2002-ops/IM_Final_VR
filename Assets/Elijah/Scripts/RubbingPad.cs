using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElijahPrinting
{
    // The rubbing pad the player holds to press the paper onto the type.
    // PressingStation watches where the tip is and how far it moves over each slot.
    [RequireComponent(typeof(XRGrabInteractable))]
    public class RubbingPad : MonoBehaviour
    {
        [Tooltip("The point that touches the paper, e.g. an empty child at the bottom of the pad")]
        public Transform tip;

        public bool IsHeld => grab != null && grab.isSelected;
        public Vector3 TipPosition => tip != null ? tip.position : transform.position;

        XRGrabInteractable grab;
        HapticImpulsePlayer haptics;

        HomePose home;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            home = new HomePose(transform);
        }

        // For Retry: puts the pad back where it started
        public void ReturnHome()
        {
            if (home != null) home.Restore();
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

        public void Buzz(float amplitude, float duration)
        {
            if (haptics != null) haptics.SendHapticImpulse(amplitude, duration);
        }
    }
}
