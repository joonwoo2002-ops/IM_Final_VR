using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 메뉴: Suhyeon > Build Lobby Title Under Selected
// Suhyeon_map 프리팹을 열고 Hierarchy에서 Lobby(hall)을 선택한 뒤 실행.
public static class LobbyTitleBuilder
{
    const string Title = "직지심체요절 박물관";
    const string Subtitle = "고려 금속활자 인쇄 체험";
    const string Hint = "컨트롤러로 START를 가리키고 잡기(Grip) 버튼을 누르세요";

    [MenuItem("Suhyeon/Build Lobby Title Under Selected")]
    static void Build()
    {
        var hall = Selection.activeGameObject;
        if (hall == null)
        {
            EditorUtility.DisplayDialog("Lobby Title", "Hierarchy에서 Lobby(hall)을 먼저 선택하세요.", "OK");
            return;
        }

        // 로비 건물 크기 계산 → 가운데, 바닥에서 2.4m 위
        var rs = hall.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(hall.transform.position, Vector3.one);
        foreach (var r in rs) b.Encapsulate(r.bounds);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Suhyeon/NotoSansKR-Bold SDF.asset");
        if (font == null)
            foreach (var g in AssetDatabase.FindAssets("NotoSansKR t:TMP_FontAsset"))
            { font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)); break; }

        var root = new GameObject("LobbyTitle");
        StageUtility.PlaceGameObjectInCurrentStage(root);
        Undo.RegisterCreatedObjectUndo(root, "Lobby Title");
        root.transform.SetParent(hall.transform.parent, true);
        root.transform.position = new Vector3(b.center.x, b.min.y + 2.4f, b.center.z);
        root.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // 글자 앞면이 -X(문 쪽)를 봄

        // ── 패널 (World Space Canvas)
        var canvasGO = new GameObject("TitlePanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        canvasGO.transform.SetParent(root.transform, false);
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var crt = (RectTransform)canvasGO.transform;
        crt.sizeDelta = new Vector2(1600f, 900f);
        crt.localScale = Vector3.one * 0.002f;     // 3.2m x 1.8m

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgrt = (RectTransform)bg.transform;
        bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
        bgrt.offsetMin = bgrt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.07f, 0.06f, 0.05f, 0.85f);

        MakeText(canvasGO.transform, "Title", Title, 130f, FontStyles.Bold, font, new Color(0.97f, 0.9f, 0.7f), 0.62f, 0.95f);
        MakeText(canvasGO.transform, "Subtitle", Subtitle, 62f, FontStyles.Normal, font, new Color(0.95f, 0.93f, 0.88f), 0.42f, 0.6f);
        MakeText(canvasGO.transform, "Hint", Hint, 36f, FontStyles.Normal, font, new Color(0.8f, 0.78f, 0.72f), 0.05f, 0.2f);

        // ── START 버튼 (3D, 유리장과 같은 방식으로 선택)
        var btn = new GameObject("StartButton");
        btn.transform.SetParent(root.transform, false);
        btn.transform.localPosition = new Vector3(0f, -0.25f, -0.05f);

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "ButtonBody";
        body.transform.SetParent(btn.transform, false);
        body.transform.localScale = new Vector3(0.9f, 0.3f, 0.06f);
        body.GetComponent<MeshRenderer>().sharedMaterial = ButtonMaterial();

        var label = new GameObject("Label", typeof(TextMeshPro));
        label.transform.SetParent(btn.transform, false);
        label.transform.localPosition = new Vector3(0f, 0f, -0.04f);
        var tmp = label.GetComponent<TextMeshPro>();
        if (font != null) tmp.font = font;
        tmp.text = "START";
        tmp.fontSize = 3f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(0.9f, 0.3f);

        var inter = btn.AddComponent<XRSimpleInteractable>();

        var lt = root.AddComponent<LobbyTitle>();
        lt.panel = canvasGO.GetComponent<CanvasGroup>();
        lt.startButton = inter;

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("LobbyTitle 생성 완료. 글자가 거꾸로 보이면 LobbyTitle의 Rotation Y를 -90으로 바꾸세요. Cmd+S로 저장!");
    }

    static void MakeText(Transform parent, string name, string text, float size, FontStyles style,
                         TMP_FontAsset font, Color color, float yMin, float yMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.05f, yMin); rt.anchorMax = new Vector2(0.95f, yMax);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
    }

    static Material ButtonMaterial()
    {
        const string path = "Assets/Suhyeon/Materials/StartButton.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Suhyeon/Materials"))
            AssetDatabase.CreateFolder("Assets/Suhyeon", "Materials");
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.62f, 0.12f, 0.1f));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
