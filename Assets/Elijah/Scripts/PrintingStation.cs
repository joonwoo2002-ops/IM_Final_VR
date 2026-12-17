using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ElijahPrinting
{
    // One printing desk at one of Suhyeon's workspaces (WORKSPACE 2, 4 or 8).
    // Ties that desk's inking, pressing, result panel and message together, times the level
    // from when the player first picks up one of that workspace's type pieces, and floats a
    // small marker over the tool to use next. PrintingTour moves the player between desks.
    // Built by Tools > Elijah > Build Printing Stations; nothing here needs setting by hand.
    public class PrintingStation : MonoBehaviour
    {
        [Header("Links")]
        public InkingStation inking;
        public PressingStation pressing;
        public ResultPanel result;
        public StepMessage message;
        [Tooltip("Set by PrintingTour")]
        public PrintingTour tour;

        [Header("Workspace")]
        [Tooltip("The workspace holding this desk's type pieces (e.g. WORKSPACE 4). The level clock starts when one is first picked up")]
        public Transform typeRoot;
        [Tooltip("Where the player stands for this desk, facing it (for Next station)")]
        public Transform standPoint;

        [Header("Next-tool marker (all optional)")]
        public Transform marker;
        public Transform inkBallTool;
        public Transform paperTool;
        public Transform padTool;
        [Tooltip("How high above a tool the marker floats, in meters")]
        public float markerHeight = 0.14f;
        public float bobHeight = 0.02f;
        public float bobSpeed = 2.5f;

        [Header("Events")]
        [Tooltip("The first time a print is revealed at this desk")]
        public UnityEvent onPrinted;

        public bool Printed { get; private set; }

        Transform markerTarget;
        bool clockStarted;
        XRGrabInteractable[] typeGrabs = new XRGrabInteractable[0];

        void Awake()
        {
            if (typeRoot != null)
            {
                var pieces = typeRoot.GetComponentsInChildren<TypePiece>(true);
                typeGrabs = new XRGrabInteractable[pieces.Length];
                for (int i = 0; i < pieces.Length; i++) typeGrabs[i] = pieces[i].GetComponent<XRGrabInteractable>();
            }
            SetMarker(null);
        }

        void OnEnable()
        {
            foreach (var g in typeGrabs)
                if (g != null) g.selectEntered.AddListener(OnTypeGrabbed);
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
            }
            if (result != null)
            {
                result.onRetry.AddListener(OnRetry);
                result.onNextLevel.AddListener(OnNext);
            }
        }

        void OnDisable()
        {
            foreach (var g in typeGrabs)
                if (g != null) g.selectEntered.RemoveListener(OnTypeGrabbed);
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
            }
            if (result != null)
            {
                result.onRetry.RemoveListener(OnRetry);
                result.onNextLevel.RemoveListener(OnNext);
            }
        }

        // The level clock starts the first time the player picks up this workspace's type
        void OnTypeGrabbed(SelectEnterEventArgs args)
        {
            if (clockStarted || args.interactorObject is XRSocketInteractor) return;
            clockStarted = true;
            if (result != null) result.RestartTimer();
        }

        void OnInkingStarted() => SetMarker(inkBallTool);
        void OnAllInked() => SetMarker(paperTool);
        void OnPressingStarted() => SetMarker(padTool);
        void OnPressingDone() => SetMarker(pressing != null && pressing.ActivePaper != null ? pressing.ActivePaper.transform : paperTool);

        void OnRevealed()
        {
            SetMarker(null);
            if (result != null && tour != null)
            {
                bool printedBefore = Printed;
                Printed = true;
                tour.StationPrinted(this);
                result.SetNextButton(tour.NextButtonLabel(this));
                if (!printedBefore) onPrinted.Invoke();
            }
            else if (!Printed)
            {
                Printed = true;
                onPrinted.Invoke();
            }
        }

        void OnRetry() => SetMarker(inking != null && inking.IsActive ? inkBallTool : null);

        void OnNext()
        {
            if (tour != null) tour.GoOnFrom(this);
        }

        void SetMarker(Transform target)
        {
            markerTarget = target;
            if (marker != null) marker.gameObject.SetActive(target != null);
        }

        void LateUpdate()
        {
            if (marker == null || markerTarget == null) return;
            if (!markerTarget.gameObject.activeInHierarchy)
            {
                marker.gameObject.SetActive(false);
                return;
            }
            if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);

            // Hide it while that tool is in the player's hand
            var grab = markerTarget.GetComponent<XRGrabInteractable>();
            bool held = grab != null && grab.isSelected && !(grab.firstInteractorSelecting is XRSocketInteractor);
            var r = marker.GetComponentInChildren<Renderer>();
            if (r != null) r.enabled = !held;

            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            marker.position = markerTarget.position + Vector3.up * (markerHeight + bob);
            marker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }
    }
}
