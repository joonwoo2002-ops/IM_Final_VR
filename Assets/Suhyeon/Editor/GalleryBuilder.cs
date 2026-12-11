using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 메뉴: Suhyeon > Build Gallery Under Selected
// Suhyeon_Gallery 프리팹을 열고, Hierarchy에서 루트를 선택한 뒤 실행.
// 전시대 3개 + 유리 진열장 + 임시 유물 + 설명 패널 + EntranceManager를 한 번에 생성.
public static class GalleryBuilder
{
    struct Item
    {
        public string name, title, body;
        public PrimitiveType shape;
        public Vector3 scale;
    }

    static readonly Item[] Items =
    {
        new Item {
            name = "Artifact_Jikji",
            title = "직지심체요절 (하권)",
            body = "1377년(고려 우왕 3년) 청주 흥덕사에서 금속활자로 찍어낸 불교 책입니다. " +
                   "현존하는 세계에서 가장 오래된 금속활자 인쇄본으로, 2001년 유네스코 세계기록유산에 등재되었습니다. " +
                   "지금은 하권 한 권만 남아 프랑스 국립도서관에 보관되어 있습니다.",
            shape = PrimitiveType.Cube,
            scale = new Vector3(0.25f, 0.04f, 0.35f)
        },
        new Item {
            name = "Artifact_MetalType",
            title = "고려 금속활자",
            body = "쇳물을 거푸집에 부어 한 글자씩 만든 활자입니다. " +
                   "필요한 글자를 골라 틀에 짜 맞추고 먹을 묻혀 종이에 찍어냅니다. " +
                   "찍었을 때 바르게 나오도록 글자가 거울처럼 뒤집혀 새겨져 있습니다.",
            shape = PrimitiveType.Cube,
            scale = new Vector3(0.08f, 0.08f, 0.08f)
        },
        new Item {
            name = "Artifact_GoryeoBell",
            title = "고려 청동 오고령 (의식용 종)",
            body = "14세기 고려시대에 만든 청동 불교 의식용 종입니다. " +
                   "손잡이 끝이 다섯 갈래의 금강저 모양이라 '오고령'이라 부르며, 의식에서 울려 사용했습니다. " +
                   "직지가 인쇄된 1377년과 같은 시대의 고려 불교 유물입니다. (클리블랜드 미술관 소장)",
            shape = PrimitiveType.Cylinder,
            scale = new Vector3(0.08f, 0.09f, 0.08f)
        },
    };

    [MenuItem("Suhyeon/Build Gallery Under Selected")]
    static void Build()
    {
        var parent = Selection.activeGameObject;
        if (parent == null)
        {
            EditorUtility.DisplayDialog("Gallery Builder",
                "Hierarchy에서 Suhyeon_Gallery를 먼저 선택하세요.", "OK");
            return;
        }

        var glassMat = GetOrCreateGlassMaterial();
        var font = FindProjectFont();

        var root = new GameObject("Gallery_Entrance");
        StageUtility.PlaceGameObjectInCurrentStage(root);
        Undo.RegisterCreatedObjectUndo(root, "Build Gallery");
        root.transform.SetParent(parent.transform, false);

        var manager = new GameObject("EntranceManager");
        manager.transform.SetParent(root.transform, false);
        manager.AddComponent<EntranceManager>();

        for (int i = 0; i < Items.Length; i++)
        {
            var it = Items[i];

            var station = new GameObject("Station_" + (i + 1));
            station.transform.SetParent(root.transform, false);
            station.transform.localPosition = new Vector3((i - 1) * 1.5f, 0f, 0f);

            // 전시대
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestal.name = "Pedestal";
            pedestal.transform.SetParent(station.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            pedestal.transform.localScale = new Vector3(0.6f, 1f, 0.6f);

            // 임시 유물 (나중에 실제 모델로 교체)
            var artifact = GameObject.CreatePrimitive(it.shape);
            Object.DestroyImmediate(artifact.GetComponent<Collider>());
            artifact.name = it.name;
            artifact.transform.SetParent(station.transform, false);
            float height = it.shape == PrimitiveType.Cylinder ? it.scale.y * 2f : it.scale.y;
            artifact.transform.localPosition = new Vector3(0f, 1f + height / 2f + 0.02f, 0f);
            artifact.transform.localScale = it.scale;

            // 유리 진열장 (여기를 컨트롤러로 선택)
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.name = "GlassCase";
            glass.transform.SetParent(station.transform, false);
            glass.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            glass.transform.localScale = new Vector3(0.55f, 0.6f, 0.55f);
            glass.GetComponent<MeshRenderer>().sharedMaterial = glassMat;

            var panel = CreatePanel(station.transform, it, font);

            glass.AddComponent<XRSimpleInteractable>();
            var info = glass.AddComponent<ArtifactInfo>();
            info.infoPanel = panel;
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Gallery_Entrance 생성 완료. Cmd+S로 저장하세요.");
    }

    static GameObject CreatePanel(Transform parent, Item it, TMP_FontAsset font)
    {
        var canvasGO = new GameObject("InfoPanel", typeof(RectTransform), typeof(Canvas));
        canvasGO.transform.SetParent(parent, false);
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)canvasGO.transform;
        rt.sizeDelta = new Vector2(600f, 380f);
        rt.localPosition = new Vector3(0f, 2.05f, 0f);
        rt.localScale = Vector3.one * 0.001f;

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgrt = (RectTransform)bg.transform;
        bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
        bgrt.offsetMin = Vector2.zero; bgrt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.06f, 0.88f);

        var title = CreateText(canvasGO.transform, "Title", it.title, 44f, FontStyles.Bold, font);
        title.alignment = TextAlignmentOptions.Center;
        var trt = title.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(-60f, 80f);
        trt.anchoredPosition = new Vector2(0f, -25f);

        var body = CreateText(canvasGO.transform, "Body", it.body, 27f, FontStyles.Normal, font);
        body.alignment = TextAlignmentOptions.TopLeft;
        var brt = body.rectTransform;
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(35f, 25f);
        brt.offsetMax = new Vector2(-35f, -115f);

        return canvasGO;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string text,
                                      float size, FontStyles style, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = new Color(0.96f, 0.93f, 0.86f);
        return t;
    }

    // 팀이 넣어둔 한글 폰트를 찾음 (TextMesh Pro 기본 폰트는 한글이 안 나옴)
    static TMP_FontAsset FindProjectFont()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("TextMesh Pro")) continue;
            Debug.Log("설명 패널 폰트: " + path);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }
        Debug.LogWarning("한글 TMP 폰트를 못 찾았어요. 패널 Text의 Font Asset을 직접 지정하세요.");
        return null;
    }

    static Material GetOrCreateGlassMaterial()
    {
        const string folder = "Assets/Suhyeon/Materials";
        const string path = folder + "/Glass.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/Suhyeon"))
            AssetDatabase.CreateFolder("Assets", "Suhyeon");
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Suhyeon", "Materials");

        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.85f, 0.93f, 1f, 0.18f));
        m.SetFloat("_Smoothness", 0.95f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
