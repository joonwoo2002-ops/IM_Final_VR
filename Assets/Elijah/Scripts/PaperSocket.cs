using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ElijahPrinting
{
    // The spot on top of the frame where the paper snaps.
    // Only accepts the paper, and only once all type is inked (no Interaction Layers needed).
    public class PaperSocket : XRSocketInteractor
    {
        [Tooltip("The pressing station this socket belongs to")]
        public PressingStation station;

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return base.CanHover(interactable) && Accepts(interactable.transform);
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            return base.CanSelect(interactable) && Accepts(interactable.transform);
        }

        bool Accepts(Transform t)
        {
            if (t.GetComponent<PrintPaper>() == null) return false;
            return station == null || station.CanAcceptPaper;
        }
    }
}
