using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ElijahPrinting.EditorTools
{
    // Makes the printing tools' 3D models in code and saves them under Assets/Elijah/Models:
    // a celadon ink bowl, a wooden ink brush, a horsehair rubbing pad, hanji paper, an inkstone
    // with an ink stick, a brush rest, and turned wooden posts for the drying rack.
    // Sizes are in meters. Round parts are "turned" (a side profile spun around the Y axis).
    public static class PrintingModels
    {
        public const string Folder = "Assets/Elijah/Models";
        const string MatFolder = Folder + "/Materials";
        const string TexFolder = Folder + "/Textures";

        // ---------- meshes ----------

        // Spins a side profile (x = radius, y = height) around the Y axis
        public static Mesh Lathe(string name, Vector2[] profile, int segments = 32)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float total = 0f;
            var along = new float[profile.Length];
            for (int i = 1; i < profile.Length; i++)
            {
                total += Vector2.Distance(profile[i - 1], profile[i]);
                along[i] = total;
            }

            int ring = profile.Length;
            for (int s = 0; s <= segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2f;
                float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                for (int i = 0; i < ring; i++)
                {
                    verts.Add(new Vector3(profile[i].x * c, profile[i].y, profile[i].x * sn));
                    uvs.Add(new Vector2(s / (float)segments, total > 0f ? along[i] / total : 0f));
                }
            }
            for (int s = 0; s < segments; s++)
            {
                for (int i = 0; i < ring - 1; i++)
                {
                    int a0 = s * ring + i, a1 = a0 + 1, b0 = a0 + ring, b1 = b0 + 1;
                    tris.Add(a0); tris.Add(a1); tris.Add(b0);
                    tris.Add(b0); tris.Add(a1); tris.Add(b1);
                }
            }

            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // A box with slightly rounded (bevelled) edges, centered on the origin
        public static Mesh Box(string name, Vector3 size, float bevel = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var src = go.GetComponent<MeshFilter>().sharedMesh;
            var m = Object.Instantiate(src);
            Object.DestroyImmediate(go);
            m.name = name;

            var v = m.vertices;
            var uv = m.uv;
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = Vector3.Scale(v[i], size);
                // world-size UVs, so textures keep their scale on every box
                var n = m.normals[i];
                uv[i] = Mathf.Abs(n.y) > 0.5f ? new Vector2(v[i].x, v[i].z) * 4f
                      : Mathf.Abs(n.x) > 0.5f ? new Vector2(v[i].z, v[i].y) * 4f
                      : new Vector2(v[i].x, v[i].y) * 4f;
            }
            m.vertices = v;
            m.uv = uv;
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        // A diamond for the "use this next" marker
        public static Mesh Diamond(string name, float radius, float height)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var top = new Vector3(0, height * 0.35f, 0);
            var bottom = new Vector3(0, -height * 0.65f, 0);
            const int sides = 4;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                int b = verts.Count;
                verts.AddRange(new[] { top, p1, p0 }); tris.AddRange(new[] { b, b + 1, b + 2 });
                b = verts.Count;
                verts.AddRange(new[] { bottom, p0, p1 }); tris.AddRange(new[] { b, b + 1, b + 2 });
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------- the tools ----------

        // Celadon bowl, about 13 cm across and 5.5 cm tall, bottom at y = 0
        public static Mesh BowlMesh() => Lathe("InkBowl", new[]
        {
            new Vector2(0.000f, 0.000f), new Vector2(0.030f, 0.000f), new Vector2(0.032f, 0.004f), // foot ring
            new Vector2(0.036f, 0.006f), new Vector2(0.050f, 0.016f), new Vector2(0.060f, 0.032f),
            new Vector2(0.065f, 0.048f), new Vector2(0.066f, 0.055f),                                // rim
            new Vector2(0.061f, 0.055f), new Vector2(0.059f, 0.046f), new Vector2(0.053f, 0.030f),  // inside
            new Vector2(0.040f, 0.016f), new Vector2(0.020f, 0.010f), new Vector2(0.000f, 0.009f)
        }, 40);

        // The ink inside the bowl (a flat disc). Its top is at y = 0.
        // The profile runs from the edge to the middle so the top faces up
        public static Mesh InkSurfaceMesh() => Lathe("InkSurface", new[]
        {
            new Vector2(0.052f, -0.002f), new Vector2(0.050f, 0.000f), new Vector2(0.000f, 0.000f)
        }, 40);

        // Brush handle, turned wood. Lies along Y here; the builder turns it to point forward
        public static Mesh BrushHandleMesh() => Lathe("BrushHandle", new[]
        {
            new Vector2(0.000f, -0.130f), new Vector2(0.007f, -0.129f), new Vector2(0.009f, -0.124f),
            new Vector2(0.010f, -0.100f), new Vector2(0.011f, -0.040f), new Vector2(0.012f, 0.000f),
            new Vector2(0.013f, 0.030f), new Vector2(0.014f, 0.038f), new Vector2(0.000f, 0.038f)
        }, 24);

        // Brass band where the bristles meet the handle
        public static Mesh BrushFerruleMesh() => Lathe("BrushFerrule", new[]
        {
            new Vector2(0.000f, 0.036f), new Vector2(0.0155f, 0.036f), new Vector2(0.0160f, 0.040f),
            new Vector2(0.0160f, 0.050f), new Vector2(0.0150f, 0.052f), new Vector2(0.000f, 0.052f)
        }, 24);

        // Bristles: a full round head that ends in a soft point
        public static Mesh BrushBristlesMesh() => Lathe("BrushBristles", new[]
        {
            new Vector2(0.000f, 0.050f), new Vector2(0.016f, 0.050f), new Vector2(0.021f, 0.062f),
            new Vector2(0.022f, 0.074f), new Vector2(0.019f, 0.088f), new Vector2(0.012f, 0.100f),
            new Vector2(0.004f, 0.108f), new Vector2(0.000f, 0.110f)
        }, 28);

        // Rubbing pad: a flat round pad (horsehair wrapped in cloth), bottom at y = 0
        public static Mesh PadBaseMesh() => Lathe("PadBase", new[]
        {
            new Vector2(0.000f, 0.000f), new Vector2(0.044f, 0.000f), new Vector2(0.048f, 0.003f),
            new Vector2(0.049f, 0.008f), new Vector2(0.046f, 0.014f), new Vector2(0.036f, 0.018f),
            new Vector2(0.000f, 0.019f)
        }, 36);

        // Wooden knob on top of the pad
        public static Mesh PadKnobMesh() => Lathe("PadKnob", new[]
        {
            new Vector2(0.000f, 0.017f), new Vector2(0.024f, 0.017f), new Vector2(0.020f, 0.022f),
            new Vector2(0.011f, 0.030f), new Vector2(0.010f, 0.040f), new Vector2(0.015f, 0.050f),
            new Vector2(0.016f, 0.056f), new Vector2(0.011f, 0.062f), new Vector2(0.000f, 0.063f)
        }, 24);

        // A turned wooden post, bottom at y = 0
        public static Mesh PostMesh(float height) => Lathe("Post_" + Mathf.RoundToInt(height * 100f), new[]
        {
            new Vector2(0.000f, 0.000f), new Vector2(0.090f, 0.000f), new Vector2(0.090f, 0.030f),
            new Vector2(0.060f, 0.045f), new Vector2(0.022f, 0.060f), new Vector2(0.020f, height - 0.06f),
            new Vector2(0.028f, height - 0.045f), new Vector2(0.028f, height - 0.025f),
            new Vector2(0.015f, height), new Vector2(0.000f, height)
        }, 20);

        // A hemp rope along X, one unit long and centered on the origin (scale X to the length)
        public static Mesh RopeMesh()
        {
            var m = Lathe("Rope", new[]
            {
                new Vector2(0.000f, -0.5f), new Vector2(0.004f, -0.5f), new Vector2(0.004f, 0.5f), new Vector2(0.000f, 0.5f)
            }, 10);
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = new Vector3(v[i].y, v[i].x, v[i].z); // Y axis -> X axis
            m.vertices = v;
            // Swapping two axes mirrors the mesh, so turn every triangle around to keep it facing out
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------- textures and materials ----------

        // Hanji: warm off-white with long soft fibres
        static Texture2D HanjiTexture()
        {
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGB24, true);
            var rnd = new System.Random(1377);
            var px = new Color[N * N];
            var baseCol = new Color(0.93f, 0.90f, 0.82f);
            for (int i = 0; i < px.Length; i++)
            {
                float n = (float)rnd.NextDouble() * 0.035f;
                px[i] = baseCol * (0.98f + n);
            }
            // fibres: short random curved strokes, slightly lighter or darker
            for (int f = 0; f < 900; f++)
            {
                float x = rnd.Next(N), y = rnd.Next(N);
                float a = (float)(rnd.NextDouble() * Mathf.PI * 2f);
                int len = 8 + rnd.Next(30);
                float shade = rnd.NextDouble() < 0.5 ? 0.94f : 1.04f;
                for (int s = 0; s < len; s++)
                {
                    a += (float)(rnd.NextDouble() - 0.5) * 0.3f;
                    x += Mathf.Cos(a); y += Mathf.Sin(a);
                    int ix = ((int)x % N + N) % N, iy = ((int)y % N + N) % N;
                    px[iy * N + ix] *= shade;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // Wood: warm brown with long grain lines
        static Texture2D WoodTexture()
        {
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGB24, true);
            var rnd = new System.Random(7);
            var px = new Color[N * N];
            var a = new Color(0.36f, 0.22f, 0.12f);
            var b = new Color(0.25f, 0.14f, 0.07f);
            float phase = (float)rnd.NextDouble() * 10f;
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float wob = Mathf.Sin(v * 6.28f * 2f + phase) * 0.03f + Mathf.PerlinNoise(u * 3f, v * 12f) * 0.06f;
                    float g = Mathf.Sin((u + wob) * 6.28f * 9f) * 0.5f + 0.5f;
                    g = Mathf.Pow(g, 3f);
                    float n = Mathf.PerlinNoise(u * 40f, v * 4f) * 0.15f;
                    px[y * N + x] = Color.Lerp(a, b, g * 0.8f + n);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D SaveTexture(string name, Texture2D tex)
        {
            Directory.CreateDirectory(TexFolder);
            string path = TexFolder + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string name, Color color, float smoothness, float metallic = 0f, Texture2D map = null, Color? emission = null)
        {
            Directory.CreateDirectory(MatFolder);
            string path = MatFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null) mat.shader = shader;

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (map != null) mat.SetTexture("_BaseMap", map);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh SaveMesh(Mesh mesh)
        {
            Directory.CreateDirectory(Folder);
            string path = Folder + "/" + mesh.name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null)
            {
                EditorUtility.CopySerialized(mesh, old);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(old);
                return old;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // Everything the builder needs, made (or remade) as assets
        public class Kit
        {
            public Mesh bowl, inkSurface, brushHandle, brushFerrule, brushBristles, padBase, padKnob, post, rope, diamond;
            public Mesh inkstone, inkWell, inkStick, brushRest, paperSheet;
            public Material celadon, ink, wood, darkWood, brass, bristle, padCloth, hanji, stone, hemp, gold;
        }

        public static Kit Make(float postHeight)
        {
            var k = new Kit();
            k.bowl = SaveMesh(BowlMesh());
            k.inkSurface = SaveMesh(InkSurfaceMesh());
            k.brushHandle = SaveMesh(BrushHandleMesh());
            k.brushFerrule = SaveMesh(BrushFerruleMesh());
            k.brushBristles = SaveMesh(BrushBristlesMesh());
            k.padBase = SaveMesh(PadBaseMesh());
            k.padKnob = SaveMesh(PadKnobMesh());
            k.post = SaveMesh(PostMesh(postHeight));
            k.rope = SaveMesh(RopeMesh());
            k.diamond = SaveMesh(Diamond("Marker", 0.5f, 1.4f));
            k.inkstone = SaveMesh(Box("Inkstone", new Vector3(0.10f, 0.022f, 0.15f)));
            k.inkWell = SaveMesh(Box("InkstoneWell", new Vector3(0.07f, 0.002f, 0.045f)));
            k.inkStick = SaveMesh(Box("InkStick", new Vector3(0.016f, 0.012f, 0.075f)));
            k.brushRest = SaveMesh(Box("BrushRest", new Vector3(0.05f, 0.018f, 0.03f)));
            k.paperSheet = SaveMesh(Box("PaperSheet", Vector3.one)); // scaled per frame size

            var woodTex = SaveTexture("Wood", WoodTexture());
            var hanjiTex = SaveTexture("Hanji", HanjiTexture());

            k.celadon = Mat("Celadon", new Color(0.56f, 0.68f, 0.60f), 0.85f);
            k.ink = Mat("Ink", new Color(0.03f, 0.03f, 0.035f), 0.95f);
            k.wood = Mat("Wood", Color.white, 0.45f, 0f, woodTex);
            k.darkWood = Mat("DarkWood", new Color(0.55f, 0.45f, 0.40f), 0.5f, 0f, woodTex);
            k.brass = Mat("Brass", new Color(0.72f, 0.56f, 0.30f), 0.7f, 0.9f);
            k.bristle = Mat("Bristle", new Color(0.85f, 0.80f, 0.70f), 0.25f);
            k.padCloth = Mat("PadCloth", new Color(0.26f, 0.20f, 0.15f), 0.2f);
            k.hanji = Mat("Hanji", Color.white, 0.15f, 0f, hanjiTex);
            k.stone = Mat("Inkstone", new Color(0.16f, 0.17f, 0.18f), 0.55f);
            k.hemp = Mat("Hemp", new Color(0.62f, 0.52f, 0.36f), 0.2f);
            k.gold = Mat("Marker", new Color(0.95f, 0.72f, 0.25f), 0.6f, 0.3f, null, new Color(1.2f, 0.75f, 0.2f));

            AssetDatabase.SaveAssets();
            return k;
        }
    }
}
