using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ElijahPrinting
{
    // The spot on top of the frame where the paper snaps.
    // Any paper shows the preview once all type is inked, but only the size that fits
    // the current frame snaps in (no Interaction Layers needed). A wrong size shows the
    // socket's "can't place" preview, and PressingStation tells the player which size to use.
    // The paper rests on top of the type in the frame: when a sheet comes near, the socket
    // measures how far the placed pieces stick up and lifts its snap point above them.
    public class PaperSocket : XRSocketInteractor
    {
        [Tooltip("The pressing station this socket belongs to")]
        public PressingStation station;

        [Tooltip("Lift the paper so it lies on top of the type pieces instead of inside them")]
        public bool restOnType = true;
        [Tooltip("Gap between the tops of the pieces and the paper, in meters")]
        public float clearance = 0.003f;
        [Tooltip("How far above this object the paper can be held and still snap, in meters")]
        public float snapReach = 0.18f;

        Transform paperPoint;

        protected override void Awake()
        {
            // Our own snap point, so it can move up without moving the socket itself
            if (attachTransform == null || attachTransform == transform)
            {
                paperPoint = new GameObject("PaperPoint").transform;
                paperPoint.SetParent(transform, false);
                attachTransform = paperPoint;
            }
            else paperPoint = attachTransform;

            // Reach high enough to catch a sheet held above the pieces
            if (restOnType && TryGetComponent(out BoxCollider box) && box.isTrigger && box.size.y < snapReach)
            {
                box.center = new Vector3(box.center.x, snapReach * 0.5f - 0.02f, box.center.z);
                box.size = new Vector3(box.size.x, snapReach, box.size.z);
            }
            base.Awake();
        }

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return base.CanHover(interactable) && IsPaper(interactable.transform, out _);
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            if (!base.CanSelect(interactable) || !IsPaper(interactable.transform, out var paper)) return false;
            // A sheet already in the socket stays; a new one must be the right size and must have
            // been brought here by the player (not just lying close by)
            if (IsSelecting(interactable)) return true;
            return paper.PickedUp && (station == null || station.Fits(paper));
        }

        protected override void OnHoverEntering(HoverEnterEventArgs args)
        {
            if (!hasSelection) FitAboveType(); // so the preview shows above the type
            base.OnHoverEntering(args);
        }

        protected override void OnSelectEntering(SelectEnterEventArgs args)
        {
            FitAboveType(); // measure again right as the sheet snaps, however it got here
            base.OnSelectEntering(args);
        }

        // Moves the snap point to just above the highest piece in the frame
        public void FitAboveType()
        {
            if (!restOnType || paperPoint == null) return;
            var frame = station != null && station.inking != null ? station.inking.frame : null;
            if (frame == null || frame.sockets == null) return;

            Vector3 up = transform.up, origin = transform.position;
            float top = 0f;
            foreach (var slot in frame.sockets)
            {
                if (slot == null || !slot.hasSelection) continue;
                foreach (var r in slot.interactablesSelected[0].transform.GetComponentsInChildren<Renderer>())
                    top = Mathf.Max(top, HeightAbove(r, origin, up));
            }
            float lift = top > 0f ? top + clearance : 0f;
            paperPoint.position = origin + up * lift;
            Debug.Log(name + ": paper rests " + lift.ToString("0.000") + " m above the frame, over the type");
        }

        // How far a renderer reaches above a point, measured along "up"
        static float HeightAbove(Renderer r, Vector3 origin, Vector3 up)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) return 0f;
            float max = float.MinValue;
            if (r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
            {
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    max = Mathf.Max(max, Vector3.Dot(r.transform.TransformPoint(c) - origin, up));
                }
            }
            else
            {
                Bounds b = r.bounds; // world box: a little generous, but never too low
                max = Vector3.Dot(b.center - origin, up) + Vector3.Dot(b.extents, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
            }
            return max;
        }

        bool IsPaper(Transform t, out PrintPaper paper)
        {
            paper = t.GetComponent<PrintPaper>();
            if (paper == null) return false;
            return station == null || station.CanAcceptPaper;
        }
    }
}
