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
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PrintPaper : MonoBehaviour
    {
        [Tooltip("Font for the printed characters. Use NotoSerifKR-Bold SDF in Assets/shared/font")]
        public TMP_FontAsset font;

        [Tooltip("Width and height of one printed character, in meters")]
        public float glyphSize = 0.05f;

        [Tooltip("Height of the paper's top surface above this object's pivot, in meters")]
        public float surfaceHeight = 0.0025f;

        [Tooltip("Flip the layout left-right, because type is set mirrored. Turn off if the print comes out backwards")]
        public bool mirrorLayout = true;

        [Tooltip("Rotation of each printed character. (90, 0, 0) lies flat and faces up")]
        public Vector3 glyphRotation = new Vector3(90f, 0f, 0f);

        readonly List<TextMeshPro> glyphs = new List<TextMeshPro>();
        HomePose home;

        void Awake()
        {
            home = new HomePose(transform);
        }

        // For Retry: puts the paper back where it started
        public void ReturnHome()
        {
            if (home != null) home.Restore();
        }

        // Builds one hidden character per slot. Positions are in this object's local space.
        public void Prepare(Vector3[] localSlotPositions, string[] characters)
        {
            Clear();
            for (int i = 0; i < localSlotPositions.Length; i++)
            {
                Vector3 p = localSlotPositions[i];
                if (mirrorLayout) p.x = -p.x;
                p.y = surfaceHeight;

                var go = new GameObject("Print_" + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = p;
                go.transform.localRotation = Quaternion.Euler(glyphRotation);

                var tmp = go.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.text = i < characters.Length ? characters[i] : "";
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.rectTransform.sizeDelta = new Vector2(glyphSize, glyphSize);
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 0.01f;
                tmp.fontSizeMax = 100f;
                tmp.color = Transparent();
                glyphs.Add(tmp);
            }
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
            done?.Invoke();
        }

        public void Clear()
        {
            foreach (var g in glyphs)
            {
                if (g != null) Destroy(g.gameObject);
            }
            glyphs.Clear();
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
