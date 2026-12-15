using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElijahPrinting
{
    // A drying line behind the bench. When the player presses Hang print, a copy of the
    // revealed print flies up and hangs on the line, so cleared levels stay visible.
    // Put this on an empty object where the rope is: the rope runs along this object's X axis,
    // and the prints face the same way as this object (rotation 0 = facing a player at lower Z).
    // Each level keeps one spot; hanging the same level again replaces its print.
    public class DryingLine : MonoBehaviour
    {
        [Header("Links")]
        public PressingStation pressing;
        public ResultPanel result;
        [Tooltip("(Optional) Says the print was hung")]
        public StepMessage message;

        [Header("Layout")]
        [Tooltip("Length of the rope in meters")]
        public float length = 1.6f;
        [Tooltip("How many prints fit on the rope")]
        public int spots = 4;
        [Tooltip("How far below the rope the middle of a print hangs, in meters")]
        public float hangDrop = 0.12f;
        [Tooltip("Tilt of a hung print. (-90, 0, 0) stands it up, facing the player and reading upright")]
        public Vector3 printRotation = new Vector3(-90f, 0f, 0f);

        [Header("Motion and sound")]
        public float flyTime = 1.0f;
        [Tooltip("How high the print arcs on its way, in meters")]
        public float arcHeight = 0.25f;
        [Tooltip("(Optional) Played when the print reaches the line")]
        public AudioClip hangClip;
        [Range(0f, 1f)] public float volume = 0.8f;
        public string hungMessage = "Print hung on the drying line!";

        // Which level's print hangs in which spot
        readonly List<Object> keys = new List<Object>();
        readonly List<GameObject> prints = new List<GameObject>();

        void OnEnable()
        {
            if (result != null) result.onHangPrint.AddListener(HangCurrent);
        }

        void OnDisable()
        {
            if (result != null) result.onHangPrint.RemoveListener(HangCurrent);
        }

        // Hangs the print that was just revealed
        public void HangCurrent()
        {
            if (pressing == null || pressing.ActivePaper == null)
            {
                Debug.LogWarning(name + ": nothing to hang");
                return;
            }

            Object key = result != null && result.level != null ? (Object)result.level : pressing.ActivePaper;
            int spot = keys.IndexOf(key);
            if (spot < 0)
            {
                spot = keys.Count;
                keys.Add(key);
                prints.Add(null);
            }
            if (spot >= spots)
            {
                Debug.LogWarning(name + ": the drying line is full. Raise Spots to fit more prints");
                return;
            }

            if (prints[spot] != null) Destroy(prints[spot]); // replace this level's earlier print
            prints[spot] = CopyPrint(pressing.ActivePaper, spot);
            StartCoroutine(Fly(prints[spot].transform, SpotPosition(spot), transform.rotation * Quaternion.Euler(printRotation)));
        }

        // Takes all prints down (e.g. when starting over)
        public void Clear()
        {
            foreach (var p in prints)
            {
                if (p != null) Destroy(p);
            }
            prints.Clear();
            keys.Clear();
        }

        // A still copy of the sheet and its printed characters, with nothing grabbable or solid
        GameObject CopyPrint(PrintPaper paper, int spot)
        {
            var copy = new GameObject("HungPrint_" + (spot + 1));
            copy.transform.SetParent(transform, true);
            copy.transform.SetPositionAndRotation(paper.transform.position, paper.transform.rotation);
            copy.transform.localScale = Vector3.one;

            foreach (Transform child in paper.transform)
            {
                if (!child.gameObject.activeSelf) continue;
                var part = Instantiate(child.gameObject, copy.transform, false);
                part.name = child.name;
                foreach (var col in part.GetComponentsInChildren<Collider>()) Destroy(col);
            }
            return copy;
        }

        Vector3 SpotPosition(int spot)
        {
            float x = -length * 0.5f + length * (spot + 0.5f) / Mathf.Max(1, spots);
            return transform.TransformPoint(new Vector3(x, -hangDrop, 0f));
        }

        IEnumerator Fly(Transform print, Vector3 target, Quaternion targetRotation)
        {
            Vector3 start = print.position;
            Quaternion startRotation = print.rotation;
            float t = 0f;
            while (t < 1f && print != null)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, flyTime);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                Vector3 p = Vector3.Lerp(start, target, e);
                p.y += Mathf.Sin(e * Mathf.PI) * arcHeight;
                print.SetPositionAndRotation(p, Quaternion.Slerp(startRotation, targetRotation, e));
                yield return null;
            }
            if (print == null) yield break;

            print.SetPositionAndRotation(target, targetRotation);
            if (hangClip != null) AudioSource.PlayClipAtPoint(hangClip, target, volume);
            if (message != null) message.Show(hungMessage);
        }
    }
}
