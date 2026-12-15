using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ElijahPrinting
{
    [Serializable]
    public class PrintLevel
    {
        [Tooltip("Just a label for the Inspector, e.g. Tutorial")]
        public string label = "Level";
        [Tooltip("Parent object holding this level's frame and type pieces. Only the current level's is shown")]
        public GameObject root;
        [Tooltip("This level's frame (Frame_2, Frame_4 or Frame_8)")]
        public ComposingFrame frame;
        [Tooltip("Name, meaning, knowledge card and par time for the result panel")]
        public LevelInfo info;

        // This level's type pieces, found before any are picked up. A piece sitting in a slot
        // is taken out of its parent by the XR toolkit, so hiding the root alone misses it.
        [NonSerialized] public TypePiece[] pieces;
    }

    // Runs the list of levels: shows one level's frame and type at a time, points the
    // inking, pressing and result panel at it, and moves on when Next level is pressed.
    // The paper size follows the frame by itself (2 slots = Small, 4 = Medium, 8 = Large).
    public class PrintingLevels : MonoBehaviour
    {
        [Header("Links")]
        public InkingStation inking;
        public PressingStation pressing;
        public ResultPanel result;
        [Tooltip("(Optional) Shows which level is starting")]
        public StepMessage message;

        [Header("Levels, in order")]
        public PrintLevel[] levels;
        [Tooltip("Which level to start on (0 = the first)")]
        public int startLevel = 0;

        [Header("Messages")]
        [Tooltip("{0} = the level name")]
        public string levelStartMessage = "{0}:  set the type in the frame";
        public string allDoneMessage = "All levels printed!";

        [Header("Events")]
        public UnityEvent onLevelStarted;
        public UnityEvent onAllLevelsDone;

        public int Current { get; private set; } = -1;
        public PrintLevel CurrentLevel => Current >= 0 && Current < levels.Length ? levels[Current] : null;

        void OnEnable()
        {
            if (result != null) result.onNextLevel.AddListener(Next);
        }

        void OnDisable()
        {
            if (result != null) result.onNextLevel.RemoveListener(Next);
        }

        void Awake()
        {
            if (levels == null) return;
            foreach (var level in levels)
            {
                level.pieces = level.root != null ? level.root.GetComponentsInChildren<TypePiece>(true) : new TypePiece[0];
            }
        }

        void Start()
        {
            if (levels == null || levels.Length == 0)
            {
                Debug.LogWarning(name + ": PrintingLevels has no levels");
                return;
            }
            Load(Mathf.Clamp(startLevel, 0, levels.Length - 1));
        }

        public void Load(int index)
        {
            if (levels == null || index < 0 || index >= levels.Length) return;
            Current = index;
            var level = levels[index];

            // Clear the bench first
            if (pressing != null) pressing.ResetStation();
            if (result != null) result.Hide();

            // Hide the other levels' type first. Switching a piece off lets go of it, so it
            // goes back into its level's parent before that parent is hidden.
            for (int i = 0; i < levels.Length; i++)
            {
                if (i == index || levels[i].pieces == null) continue;
                foreach (var piece in levels[i].pieces)
                {
                    if (piece != null) piece.gameObject.SetActive(false);
                }
            }

            // Show only this level's frame and type
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i].root != null) levels[i].root.SetActive(i == index);
            }
            if (level.pieces != null)
            {
                foreach (var piece in level.pieces)
                {
                    if (piece != null) piece.gameObject.SetActive(true);
                }
            }

            if (inking != null) inking.SetFrame(level.frame);
            if (result != null)
            {
                result.level = level.info;
                result.RestartTimer();
            }

            string levelName = level.info != null && level.info.levelName != "" ? level.info.levelName : level.label;
            Debug.Log(name + ": level " + (index + 1) + "/" + levels.Length + " (" + levelName + "), needs "
                      + (pressing != null ? pressing.RequiredSize.ToString() : "?") + " paper");
            if (message != null) message.Show(string.Format(levelStartMessage, levelName), false);
            onLevelStarted.Invoke();
        }

        public void Next()
        {
            if (Current + 1 < levels.Length)
            {
                Load(Current + 1);
            }
            else
            {
                Debug.Log(name + ": all levels done");
                if (message != null) message.Show(allDoneMessage);
                onAllLevelsDone.Invoke();
            }
        }
    }
}
