using System.Collections;
using UnityEngine;

// 문(게이트) 루트에 붙이는 스크립트.
// Leaves 목록에 문짝들을 넣기만 하면:
//  - 문짝의 가로 방향을 자동으로 찾고
//  - 짝(옆 문짝)과 맞닿은 쪽의 반대편 가장자리에 경첩을 만들고
//  - 열 때 플레이어(카메라) 반대쪽으로 열린다.
// 플레이어가 가까이 오면 자동으로 열리거나(openWhenNear), Open()을 호출해 연다.
public class DoorOpener : MonoBehaviour
{
    public Transform[] leaves;

    [Header("열림 설정")]
    public float openAngle = 95f;
    public float duration = 1.6f;

    [Header("자동 열기")]
    public bool openWhenNear = true;
    public float nearDistance = 4f;

    [Header("선택")]
    public AudioSource openSound;

    private Transform[] hinges;
    private Quaternion[] closedRot;
    private float[] signs;
    private bool opened;
    private Transform cam;

    void Start()
    {
        int n = leaves == null ? 0 : leaves.Length;
        hinges = new Transform[n];
        closedRot = new Quaternion[n];
        signs = new float[n];

        var mins = new Vector3[n];
        var maxs = new Vector3[n];
        var ok = new bool[n];
        for (int i = 0; i < n; i++) ok[i] = LocalBounds(leaves[i], out mins[i], out maxs[i]);

        for (int i = 0; i < n; i++)
        {
            if (!ok[i]) continue;
            Vector3 size = maxs[i] - mins[i];
            int axis = size.x >= size.z ? 0 : 2;      // 문짝 가로 방향 (로컬 X 또는 Z)
            float center = (mins[i][axis] + maxs[i][axis]) * 0.5f;

            // 짝 문짝 찾기: 가로 방향으로 가장 가까이 맞닿은 문짝
            float partnerCenter = 0f; bool hasPartner = false; float best = 0.2f;
            for (int j = 0; j < n; j++)
            {
                if (j == i || !ok[j]) continue;
                float gap = Mathf.Max(mins[j][axis] - maxs[i][axis], mins[i][axis] - maxs[j][axis]);
                if (gap < best) { best = gap; partnerCenter = (mins[j][axis] + maxs[j][axis]) * 0.5f; hasPartner = true; }
            }

            // 경첩: 짝과 먼 쪽 가장자리 (짝이 없으면 게이트 중심에서 먼 쪽)
            float refCenter = hasPartner ? partnerCenter : 0f;
            float edge = center < refCenter ? mins[i][axis] : maxs[i][axis];

            Vector3 local = (mins[i] + maxs[i]) * 0.5f;
            local[axis] = edge;
            Vector3 hingePos = transform.TransformPoint(local);

            var hinge = new GameObject("Hinge_" + leaves[i].name).transform;
            hinge.SetPositionAndRotation(hingePos, transform.rotation);
            hinge.SetParent(leaves[i].parent, true);
            leaves[i].SetParent(hinge, true);

            hinges[i] = hinge;
            closedRot[i] = hinge.localRotation;
        }

        if (Camera.main != null) cam = Camera.main.transform;
    }

    void Update()
    {
        if (opened || !openWhenNear) return;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        Vector3 a = cam.position; a.y = 0f;
        Vector3 g = transform.position; g.y = 0f;
        if (Vector3.Distance(a, g) <= nearDistance) Open();
    }

    public void Open()
    {
        if (opened) return;
        opened = true;

        // 각 문짝이 카메라 반대쪽으로 열리도록 방향 결정
        Vector3 viewer = cam != null ? cam.position : transform.position - transform.forward * 10f;
        for (int i = 0; i < hinges.Length; i++)
        {
            if (hinges[i] == null) continue;
            Vector3 c = LeafCenter(leaves[i]);
            Vector3 p = hinges[i].position;
            Vector3 plus = p + Quaternion.AngleAxis(openAngle, transform.up) * (c - p);
            Vector3 minus = p + Quaternion.AngleAxis(-openAngle, transform.up) * (c - p);
            signs[i] = Vector3.Distance(plus, viewer) > Vector3.Distance(minus, viewer) ? 1f : -1f;
        }

        if (openSound != null) openSound.Play();
        StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            for (int i = 0; i < hinges.Length; i++)
                if (hinges[i] != null)
                    hinges[i].localRotation = closedRot[i] * Quaternion.Euler(0f, signs[i] * openAngle * k, 0f);
            yield return null;
        }
    }

    private bool LocalBounds(Transform leaf, out Vector3 min, out Vector3 max)
    {
        min = Vector3.positiveInfinity; max = Vector3.negativeInfinity;
        if (leaf == null) return false;
        var rs = leaf.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return false;
        foreach (var r in rs)
        {
            Bounds b = r.bounds;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 w = b.center + Vector3.Scale(b.extents, new Vector3(x, y, z));
                Vector3 l = transform.InverseTransformPoint(w);
                min = Vector3.Min(min, l); max = Vector3.Max(max, l);
            }
        }
        return true;
    }

    private Vector3 LeafCenter(Transform leaf)
    {
        var rs = leaf.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return leaf.position;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b.center;
    }
}
