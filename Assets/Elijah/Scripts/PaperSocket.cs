using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ElijahPrinting
{
    // The spot on top of the frame where the paper snaps.
    // Any paper shows the preview once all type is inked, but only the size that fits
    // the current frame snaps in (no Interaction Layers needed). A wrong size shows the
    // socket's "can't place" preview, and PressingStation tells the player which size to use.
    public class PaperSocket : XRSocketInteractor
    {
        [Tooltip("The pressing station this socket belongs to")]
        public PressingStation station;

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return base.CanHover(interactable) && IsPaper(interactable.transform, out _);
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            if (!base.CanSelect(interactable) || !IsPaper(interactable.transform, out var paper)) return false;
            // A sheet already in the socket stays; a new one must be the right size
            return IsSelecting(interactable) || station == null || station.Fits(paper);
        }

        bool IsPaper(Transform t, out PrintPaper paper)
        {
            paper = t.GetComponent<PrintPaper>();
            if (paper == null) return false;
            return station == null || station.CanAcceptPaper;
        }
    }
}
