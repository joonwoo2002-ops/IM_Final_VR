using System;
using TMPro;
using UnityEngine;

namespace ElijahPrinting
{
    // Ink on one type piece, from 0 (dry) to 1 (fully inked).
    // The ink ball adds this component while the game runs, so Junwoo's type prefabs never change.
    [DisallowMultipleComponent]
    public class InkableType : MonoBehaviour
    {
        public static readonly Color InkColor = new Color(0.08f, 0.07f, 0.07f);

        [Tooltip("How dark the metal body gets at full ink (the glyph always goes fully black)")]
        [Range(0f, 1f)] public float bodyDarkening = 0.35f;

        public float Ink { get; private set; }
        public TypePiece Piece { get; private set; }

        // Called every time the ink amount changes
        public event Action<InkableType> InkChanged;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        TMP_Text glyph;
        Color glyphOriginal;
        Renderer[] bodies;
        Color[] bodyOriginals;
        MaterialPropertyBlock block;

        // Returns the ink data for a piece, adding it the first time
        public static InkableType For(TypePiece piece)
        {
            if (piece == null) return null;
            var inkable = piece.GetComponent<InkableType>();
            if (inkable == null) inkable = piece.gameObject.AddComponent<InkableType>();
            return inkable;
        }

        void Awake()
        {
            Piece = GetComponent<TypePiece>();
            block = new MaterialPropertyBlock();

            glyph = GetComponentInChildren<TMP_Text>(true);
            if (glyph != null) glyphOriginal = glyph.color;

            // Every mesh except the glyph's own text mesh counts as the metal body
            var all = GetComponentsInChildren<MeshRenderer>(true);
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var r in all)
            {
                if (r.GetComponent<TMP_Text>() == null) list.Add(r);
            }
            bodies = list.ToArray();

            bodyOriginals = new Color[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                var mat = bodies[i].sharedMaterial;
                bodyOriginals[i] = mat != null && mat.HasProperty(BaseColor) ? mat.GetColor(BaseColor) : Color.white;
            }
        }

        public void AddInk(float amount)
        {
            float before = Ink;
            Ink = Mathf.Clamp01(Ink + amount);
            if (!Mathf.Approximately(before, Ink)) Changed();
        }

        public void ClearInk()
        {
            Ink = 0f;
            Changed();
        }

        void Changed()
        {
            Apply();
            InkChanged?.Invoke(this);
        }

        void Apply()
        {
            if (glyph != null) glyph.color = Color.Lerp(glyphOriginal, InkColor, Ink);

            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i].GetPropertyBlock(block);
                block.SetColor(BaseColor, Color.Lerp(bodyOriginals[i], InkColor, Ink * bodyDarkening));
                bodies[i].SetPropertyBlock(block);
            }
        }
    }
}
