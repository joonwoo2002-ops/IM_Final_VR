using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ElijahPrinting
{
    // Runs the inking step for one frame.
    // Starts when Junwoo's ComposingFrame says every slot is filled, and fires onAllInked
    // once every piece in the frame has enough ink. Later steps (pressing, scoring) read the
    // ink per slot from here with GetInk().
    public class InkingStation : MonoBehaviour
    {
        [Tooltip("The frame whose type gets inked (Junwoo's Frame_2 / Frame_4 / Frame_8)")]
        public ComposingFrame frame;

        [Tooltip("Start inking by itself when the frame is completed. Turn off if a state manager calls Begin()")]
        public bool startWhenFrameCompleted = true;

        [Tooltip("Ink each piece needs before inking counts as done. The design only asks for more than 0; too little ink is marked on the result panel")]
        [Range(0.01f, 1f)] public float minInkPerPiece = 0.01f;

        [Tooltip("Objects shown only during inking, e.g. the ink ball, the bowl, a hint panel. Leave empty to keep them on the desk all the time")]
        public GameObject[] showWhileInking;

        [Tooltip("(Optional) The ink brush, so Retry empties it and puts it back even when it is not in the list above")]
        public InkBall inkBall;

        public UnityEvent onInkingStarted;
        public UnityEvent onAllInked;

        public bool IsActive { get; private set; }
        public bool AllInked { get; private set; }

        // One entry per frame socket, in the same order as frame.sockets
        readonly List<InkableType> pieces = new List<InkableType>();
        public IReadOnlyList<InkableType> Pieces => pieces;

        void Awake()
        {
            SetVisible(false);
        }

        void OnEnable()
        {
            if (frame != null && startWhenFrameCompleted) frame.onCompleted.AddListener(Begin);
        }

        void OnDisable()
        {
            if (frame != null) frame.onCompleted.RemoveListener(Begin);
            Unsubscribe();
        }

        // Switches to another frame (for a new level). Clears ink and waits for that frame to be filled.
        public void SetFrame(ComposingFrame newFrame)
        {
            if (frame != null) frame.onCompleted.RemoveListener(Begin);
            ResetStation();
            frame = newFrame;
            if (frame == null) return;
            if (isActiveAndEnabled && startWhenFrameCompleted) frame.onCompleted.AddListener(Begin);
            if (startWhenFrameCompleted && frame.IsCompleted) Begin();
        }

        // Starts inking. If inking is already on (a piece was swapped and the frame filled again),
        // it only re-reads which pieces are in the frame; ink already on a piece stays on it.
        public void Begin()
        {
            if (frame == null)
            {
                Debug.LogWarning(name + ": InkingStation has no frame");
                return;
            }

            bool wasActive = IsActive;
            Unsubscribe();
            pieces.Clear();
            foreach (var socket in frame.sockets)
            {
                TypePiece piece = null;
                if (socket != null && socket.hasSelection)
                    piece = socket.interactablesSelected[0].transform.GetComponent<TypePiece>();

                var inkable = InkableType.For(piece);
                if (inkable != null) inkable.InkChanged += OnInkChanged;
                pieces.Add(inkable);
            }

            if (wasActive)
            {
                Check();
                return;
            }

            IsActive = true;
            AllInked = false;
            SetVisible(true);
            Debug.Log(name + ": inking started (" + pieces.Count + " pieces)");
            onInkingStarted.Invoke();
            Check();
        }

        // Stops inking but keeps the ink, so pressing can still read it
        public void End()
        {
            IsActive = false;
            SetVisible(false);
        }

        // For Retry: wipes the ink and goes back to waiting for the frame
        public void ResetStation()
        {
            foreach (var p in pieces)
            {
                if (p != null) p.ClearInk();
            }
            End();
            Unsubscribe();
            pieces.Clear();
            AllInked = false;

            // Empty the ink ball and put it back where it started
            if (showWhileInking != null)
            {
                foreach (var go in showWhileInking)
                {
                    var ball = go != null ? go.GetComponent<InkBall>() : null;
                    if (ball != null && ball != inkBall) ball.ResetBall();
                }
            }
            if (inkBall != null) inkBall.ResetBall();
        }

        public bool AcceptsInk(TypePiece piece)
        {
            if (!IsActive || piece == null) return false;
            foreach (var p in pieces)
            {
                if (p != null && p.Piece == piece) return true;
            }
            return false;
        }

        // Ink on the piece in this slot (0 to 1), or 0 if the slot is empty
        public float GetInk(int slot)
        {
            if (slot < 0 || slot >= pieces.Count || pieces[slot] == null) return 0f;
            return pieces[slot].Ink;
        }

        void OnInkChanged(InkableType changed) => Check();

        void Check()
        {
            if (!IsActive || pieces.Count == 0) return;

            foreach (var p in pieces)
            {
                if (p == null || p.Ink < minInkPerPiece)
                {
                    AllInked = false; // e.g. a fresh, dry piece was swapped in
                    return;
                }
            }

            if (AllInked) return;
            AllInked = true;
            Debug.Log(name + ": all type inked");
            onAllInked.Invoke();
        }

        void Unsubscribe()
        {
            foreach (var p in pieces)
            {
                if (p != null) p.InkChanged -= OnInkChanged;
            }
        }

        void SetVisible(bool visible)
        {
            if (showWhileInking == null) return;
            foreach (var go in showWhileInking)
            {
                if (go != null) go.SetActive(visible);
            }
        }
    }
}
