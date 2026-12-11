using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: Suhyeon > Dress Artifacts (Jikji + Metal Type)
// Suhyeon_Gallery 프리팹을 열어둔 상태에서 실행.
// - Artifact_Jikji      : 한지색 책 + 윗면에 직지 마지막 장(간기) 텍스처
// - Artifact_MetalType  : 청동 블록 + 윗면에 거울 글자 '直' 텍스처
// - Station_3 패널 제목/설명을 '청동 금강령'으로 수정
public static class ArtifactDresser
{
    const string TexFolder = "Assets/Suhyeon/Textures";
    const string MatFolder = "Assets/Suhyeon/Materials";

    [MenuItem("Suhyeon/Dress Artifacts (Jikji + Metal Type)")]
    static void Dress()
    {
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage == null)
        {
            EditorUtility.DisplayDialog("Artifact Dresser",
                "Suhyeon_Gallery 프리팹을 먼저 열어주세요 (Hierarchy에서 > 클릭).", "OK");
            return;
        }
        var root = stage.prefabContentsRoot.transform;

        var hanji = GetMat("Hanji", new Color(0.86f, 0.80f, 0.66f), null, 0f, 0.15f);
        var jikjiPage = GetMat("Jikji_Page", Color.white, LoadTex("Jikji_Page.png"), 0f, 0.1f);
        var bronze = GetMat("Bronze", new Color(0.42f, 0.34f, 0.20f), null, 0.85f, 0.45f);
        var typeTop = GetMat("MetalType_Top", Color.white, LoadTex("MetalType_Top.png"), 0.7f, 0.4f);

        var jikji = Find(root, "Artifact_Jikji");
        if (jikji != null) Dress(jikji, hanji, jikjiPage);
        else Debug.LogWarning("Artifact_Jikji를 찾지 못했어요.");

        var type = Find(root, "Artifact_MetalType");
        if (type != null)
        {
            // 활자 블록 비율로 (가로세로 같고 조금 납작하게)
            type.localScale = new Vector3(0.08f, 0.05f, 0.08f);
            var p = type.localPosition; p.y = 1f + 0.05f / 2f + 0.02f; type.localPosition = p;
            Dress(type, bronze, typeTop);
        }
        else Debug.LogWarning("Artifact_MetalType을 찾지 못했어요.");

        var st3 = Find(root, "Station_3");
        if (st3 != null)
        {
            var title = Find(st3, "Title")?.GetComponent<TextMeshProUGUI>();
            var body = Find(st3, "Body")?.GetComponent<TextMeshProUGUI>();
            if (title != null) { Undo.RecordObject(title, "Edit title"); title.text = "고려 청동 금강령"; }
            if (body != null)
            {
                Undo.RecordObject(body, "Edit body");
                body.text = "14세기 고려시대에 만든 청동 불교 의식용 종입니다. " +
                            "손잡이 끝이 다섯 갈래의 금강저 모양이라 '오고령'이라고도 부르며, 의식에서 울려 사용했습니다. " +
                            "직지가 인쇄된 1377년과 같은 시대의 고려 불교 유물입니다. (클리블랜드 미술관 소장)";
            }
        }

        EditorSceneManager.MarkSceneDirty(stage.scene);
        Debug.Log("유물 꾸미기 완료. Cmd+S로 저장하세요.");
    }

    static void Dress(Transform artifact, Material body, Material top)
    {
        var r = artifact.GetComponent<MeshRenderer>();
        Undo.RecordObject(r, "Body material");
        r.sharedMaterial = body;

        var old = artifact.Find("TopFace");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "TopFace";
        Undo.RegisterCreatedObjectUndo(quad, "Top face");
        quad.transform.SetParent(artifact, false);
        quad.transform.localPosition = new Vector3(0f, 0.501f, 0f);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = Vector3.one;
        quad.GetComponent<MeshRenderer>().sharedMaterial = top;
    }

    static Transform Find(Transform parent, string name)
    {
        return parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    }

    static Texture2D LoadTex(string file)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexFolder + "/" + file);
        if (t == null) Debug.LogWarning(TexFolder + "/" + file + " 텍스처가 없어요. Textures 폴더를 Suhyeon 안에 넣었는지 확인하세요.");
        return t;
    }

    static Material GetMat(string name, Color color, Texture2D tex, float metallic, float smooth)
    {
        if (!AssetDatabase.IsValidFolder(MatFolder))
            AssetDatabase.CreateFolder("Assets/Suhyeon", "Materials");
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }
}
