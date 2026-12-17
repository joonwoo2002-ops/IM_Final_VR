using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ElijahPrinting
{
    // The three printing desks together (2, 4 and 8 characters).
    // - "Next station" on a result panel moves the player to the next desk not printed yet.
    // - Once every desk has a print, it stops the shared stopwatch (PlayTimer.Finish), rings
    //   the all-done bell and shows the total time.
    public class PrintingTour : MonoBehaviour
    {
        [Tooltip("The desks in play order")]
        public PrintingStation[] stations;

        [Tooltip("Moves the player. Uses the shared TeleportPlayer; its target is set for each move")]
        public TeleportPlayer teleporter;

        [Header("Finish")]
        [Tooltip("Stop the shared stopwatch when every desk has a print")]
        public bool finishStopwatch = true;
        public AudioClip allDoneClip;
        [Range(0f, 1f)] public float volume = 0.9f;
        [Tooltip("Seconds after the last print appears before the bell and the total time")]
        public float allDoneDelay = 2.5f;
        [Tooltip("{0} = total time, e.g. 04:12")]
        public string allDoneMessage = "All three prints are done!  Total time {0}";

        [Header("Button labels")]
        public string nextLabel = "Next station";
        public string doneLabel = "All done";

        public UnityEvent onAllPrinted;

        public bool AllPrinted { get; private set; }

        void Awake()
        {
            if (stations == null) return;
            foreach (var s in stations)
                if (s != null) s.tour = this;
        }

        // Called by a desk each time its print is revealed
        public void StationPrinted(PrintingStation station)
        {
            if (AllPrinted || stations == null) return;
            foreach (var s in stations)
                if (s != null && !s.Printed) return;

            AllPrinted = true;
            var timer = PlayTimer.Instance;
            if (finishStopwatch && timer != null) timer.Finish(); // stop the clock right away
            StartCoroutine(Celebrate(station));
        }

        // Waits for the last print's own message and sound, then rings the bell and shows the time
        IEnumerator Celebrate(PrintingStation station)
        {
            if (allDoneDelay > 0f) yield return new WaitForSeconds(allDoneDelay);
            if (allDoneClip != null) AudioSource.PlayClipAtPoint(allDoneClip, station.transform.position, volume);

            var timer = PlayTimer.Instance;
            string time = timer != null ? timer.Formatted : "";
            if (station.message != null) station.message.Show(string.Format(allDoneMessage, time));
            Debug.Log(name + ": every desk has a print" + (time != "" ? " (" + time + ")" : ""));
            onAllPrinted.Invoke();
        }

        // The next desk after this one that has no print yet, or null
        public PrintingStation NextFor(PrintingStation from)
        {
            if (stations == null) return null;
            int start = System.Array.IndexOf(stations, from);
            for (int k = 1; k <= stations.Length; k++)
            {
                var s = stations[(start + k + stations.Length) % stations.Length];
                if (s != null && s != from && !s.Printed) return s;
            }
            return null;
        }

        public string NextButtonLabel(PrintingStation from) => NextFor(from) != null ? nextLabel : doneLabel;

        // "Next station" was pressed at this desk
        public void GoOnFrom(PrintingStation from)
        {
            var next = NextFor(from);
            if (next == null)
            {
                if (from.message != null) from.message.Show(AllPrinted
                    ? string.Format(allDoneMessage, PlayTimer.Instance != null ? PlayTimer.Instance.Formatted : "")
                    : "Every desk is printed!", false);
                return;
            }
            if (teleporter == null || next.standPoint == null)
            {
                Debug.LogWarning(name + ": can't move the player to " + next.name + " (no teleporter or stand point)");
                return;
            }
            teleporter.target = next.standPoint;
            teleporter.Go();
        }
    }
}
