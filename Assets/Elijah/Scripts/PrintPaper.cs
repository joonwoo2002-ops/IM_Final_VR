using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElijahPrinting
{
    // The sheet of paper. Put it on an unscaled parent object, with the visible sheet as a child.
    // While it sits on the frame, PressingStation tells it where each slot is; when it is lifted,
    // the printed characters fade in on top, darker where there was more ink and pressure.
    public enum PaperSize
    {
        Small,  // 2-slot frame
        Medium, // 4-slot frame
        Large   // 8-slot frame
    }

    [RequireComponent(typeof(XRGrabInteractable))]
    public class PrintPaper : MonoBehaviour
    {
        [Tooltip("Which frame this sheet fits: Small = 2 slots, Medium = 4, Large = 8")]
        public PaperSize size = PaperSize.Small;

        [Tooltip("Font for the printed characters. Use NotoSerifKR-Bold SDF in Assets/shared/font")]
        public TMP_FontAsset font;

        [Tooltip("Width and height of one printed character, in meters. Shrinks by itself if the slots are closer together")]
        public float glyphSize = 0.05f;

        [Tooltip("Height of the paper's top surface above this object's pivot, in meters")]
        public float surfaceHeight = 0.0025f;

        [Tooltip("Flip the layout left-right, because type is set mirrored. Turn off if the print comes out backwards")]
        public bool mirrorLayout = true;

        [Tooltip("Shift the whole print so it sits in the middle of the paper, wherever the frame is")]
        public bool centerOnPaper = true;

        [Tooltip("Extra shift of the whole print on the paper (x = right, z = away from you), in meters")]
        public Vector2 printOffset = Vector2.zero;

        [Tooltip("Rotation of each printed character. (90, 0, 0) lies flat and faces up")]
        public Vector3 glyphRotation = new Vector3(90f, 0f, 0f);

        [Header("Seal")]
        [Tooltip("Stamp a small red seal in a corner of the paper when the print appears")]
        public bool sealOnReveal = true;
        [Tooltip("Characters on the seal, top to bottom")]
        public string sealText = "直指";
        public Color sealColor = new Color(0.70f, 0.12f, 0.09f);
        [Tooltip("Size of one seal character, in meters")]
        public float sealSize = 0.014f;

        readonly List<TextMeshPro> glyphs = new List<TextMeshPro>();
        HomePose home;
        TextMeshPro seal;

        // True once a hand (not a socket) has picked this sheet up since it was last put home.
        // The frame only takes a sheet the player has handled, so one lying near it can't snap on by itself.
        public bool PickedUp { get; private set; }

        void Awake()
        {
            home = new HomePose(transform);
            GetComponent<XRGrabInteractable>().selectEntered.AddListener(args =>
            {
                if (!(args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor)) PickedUp = true;
            });
        }

        // For Retry: puts the paper back where it started
        public void ReturnHome()
        {
            if (home != null) home.Restore();
            PickedUp = false;
        }

        // Builds one hidden character per slot. Positions are in this object's local space.
        // slotSpacing: distance between neighbouring slots, so characters never overlap (0 = ignore)
        public void Prepare(Vector3[] localSlotPositions, string[] characters, float slotSpacing = 0f)
        {
            Clear();
            float cell = slotSpacing > 0f ? Mathf.Min(glyphSize, slotSpacing * 0.85f) : glyphSize;

            // Middle of the layout, so it can be moved to the middle of the paper
            Vector3 middle = Vector3.zero;
            if (centerOnPaper && localSlotPositions.Length > 0)
            {
                Vector3 min = localSlotPositions[0], max = localSlotPositions[0];
                foreach (var s in localSlotPositions)
                {
                    min = Vector3.Min(min, s);
                    max = Vector3.Max(max, s);
                }
                middle = (min + max) * 0.5f;
            }

            for (int i = 0; i < localSlotPositions.Length; i++)
            {
                Vector3 p = localSlotPositions[i] - middle;
                if (mirrorLayout) p.x = -p.x;
                p.x += printOffset.x;
                p.z += printOffset.y;
                p.y = surfaceHeight;

                var go = new GameObject("Print_" + i);
                go.transform.SetParent(transform, false);
                var tmp = go.AddComponent<TextMeshPro>();
                go.transform.localPosition = p;
                go.transform.localRotation = Quaternion.Euler(glyphRotation);

                if (font != null) tmp.font = font;
                tmp.text = i < characters.Length ? characters[i] : "";
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.rectTransform.sizeDelta = new Vector2(cell, cell);
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 0.01f;
                tmp.fontSizeMax = 100f;
                tmp.color = Transparent();

                // Move the character so its drawn shape (not its font box) is centered on its spot
                tmp.ForceMeshUpdate();
                Bounds b = tmp.textBounds;
                if (b.size.x > 0f && b.size.y > 0f)
                    go.transform.localPosition -= go.transform.localRotation * new Vector3(b.center.x, b.center.y, 0f);
                glyphs.Add(tmp);
            }
            Debug.Log(name + ": print laid out, " + glyphs.Count + " characters centered on the paper");
        }

        // Fades the characters in. strengths: 0 = no print, 1 = full black, one per slot.
        public IEnumerator Reveal(float[] strengths, float duration, Action done)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                SetStrengths(strengths, duration > 0f ? Mathf.Clamp01(t / duration) : 1f);
                yield return null;
            }
            SetStrengths(strengths, 1f);
            if (sealOnReveal) StampSeal();
            done?.Invoke();
        }

        // A small red seal in the lower right corner of the sheet
        void StampSeal()
        {
            if (seal != null) Destroy(seal.gameObject);
            if (string.IsNullOrEmpty(sealText) || !SheetExtents(out Vector2 half)) return;

            var go = new GameObject("Seal");
            go.transform.SetParent(transform, false);
            seal = go.AddComponent<TextMeshPro>();
            if (font != null) seal.font = font;

            // Red characters on the paper, read top to bottom (a "red text" seal)
            seal.text = string.Join("\n", sealText.ToCharArray());
            seal.color = sealColor;
            seal.fontStyle = FontStyles.Bold;
            seal.alignment = TextAlignmentOptions.Center;
            seal.enableAutoSizing = false;
            seal.fontSize = sealSize * 10f; // TMP size 10 is about 1 m tall
            seal.lineSpacing = -20f;
            seal.rectTransform.sizeDelta = new Vector2(sealSize * 2f, sealSize * sealText.Length * 1.3f);
            go.transform.localRotation = Quaternion.Euler(glyphRotation);

            float margin = sealSize * 1.2f;
            float hx = Mathf.Max(0f, half.x - margin), hz = Mathf.Max(0f, half.y - margin * sealText.Length * 0.8f);
            go.transform.localPosition = new Vector3(hx, surfaceHeight + 0.0005f, -hz);
        }

        // Half the width (x) and depth (z) of the visible sheet, in this object's local space
        bool SheetExtents(out Vector2 half)
        {
            half = Vector2.zero;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (r.GetComponent<TMP_Text>() != null) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                Vector3 size = Vector3.Scale(b.size, r.transform.lossyScale);
                Vector3 local = transform.InverseTransformVector(r.transform.rotation * size);
                half = new Vector2(Mathf.Abs(local.x), Mathf.Abs(local.z)) * 0.5f;
                return half.x > 0f && half.y > 0f;
            }
            return false;
        }

        public void Clear()
        {
            foreach (var g in glyphs)
            {
                if (g != null) Destroy(g.gameObject);
            }
            glyphs.Clear();
            if (seal != null) Destroy(seal.gameObject);
            seal = null;
        }

        void SetStrengths(float[] strengths, float fade)
        {
            for (int i = 0; i < glyphs.Count; i++)
            {
                float s = i < strengths.Length ? Mathf.Clamp01(strengths[i]) : 0f;
                Color c = InkableType.InkColor;
                c.a = s * fade;
                glyphs[i].color = c;
            }
        }

        static Color Transparent()
        {
            Color c = InkableType.InkColor;
            c.a = 0f;
            return c;
        }
    }
}
