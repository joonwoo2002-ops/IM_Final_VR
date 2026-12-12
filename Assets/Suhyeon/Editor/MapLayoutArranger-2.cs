// Assets/Suhyeon/Editor/MapLayoutArranger.cs
// 메뉴: Suhyeon > Arrange Map + Gallery
// Suhyeon_map / Suhyeon_Gallery 프리팹 안에 그룹(MapGroup, GalleryGroup)을 만들고
//  - 둘 다 X -100 쪽으로 옮겨 친구들 작업대(원점)와 겹치지 않게
//  - 전시관을 로비 뒤로, 문↔로비 간격과 같은 간격으로 배치 (로비와 일직선)
//  - 바닥 판을 문 앞부터 전시관 뒤까지 덮도록 늘림
// 여러 번 실행해도 같은 결과가 나옵니다.
using UnityEngine;
using UnityEditor;

public static class MapLayoutArranger
{
    const float Offset = -100f;  // 친구들 작업대에서 떨어뜨릴 거리
    const float Margin = 15f;    // 바닥 판 여유분
    const float GalleryYaw = 90f; // 전시관 정면이 로비 쪽을 보도록 회전 (틀리면 -90 또는 0, 180)
    const float MinGap = 3f;

    [MenuItem("Suhyeon/Arrange Map + Gallery")]
    static void Arrange()
    {
        string mapPath = FindPrefab("Suhyeon_map");
        string galPath = FindPrefab("Suhyeon_Gallery");
        if (mapPath == null || galPath == null)
        {
            EditorUtility.DisplayDialog("Arrange", "Suhyeon_map 또는 Suhyeon_Gallery 프리팹을 찾지 못했어요.", "OK");
            return;
        }

        var map = PrefabUtility.LoadPrefabContents(mapPath);
        var gal = PrefabUtility.LoadPrefabContents(galPath);
        try
        {
            map.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            gal.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var mapGroup = GetGroup(map.transform, "MapGroup");
            var galGroup = GetGroup(gal.transform, "GalleryGroup");
            mapGroup.localPosition = Vector3.zero;
            galGroup.localPosition = Vector3.zero;
            galGroup.localRotation = Quaternion.Euler(0, GalleryYaw, 0);

            var gate  = FindChild(mapGroup, "gate");
            var lobby = FindChild(mapGroup, "lobby");
            var plane = FindChild(mapGroup, "plane") ?? FindChild(mapGroup, "ground");
            var hall  = FindChild(galGroup, "hall");

            if (gate == null || lobby == null || hall == null)
            {
                EditorUtility.DisplayDialog("Arrange",
                    "문(gate) / 로비(lobby) / 전시관(hall) 중 하나를 이름으로 찾지 못했어요.\n" +
                    "gate=" + (gate ? gate.name : "없음") + ", lobby=" + (lobby ? lobby.name : "없음") +
                    ", hall=" + (hall ? hall.name : "없음"), "OK");
                return;
            }

            Bounds gB = GetBounds(gate), lB = GetBounds(lobby), hB = GetBounds(hall);

            // 문 → 로비 사이 빈 공간만큼 로비 → 전시관도 띄우기
            float gap = Mathf.Max(MinGap, lB.min.x - gB.max.x);
            float dx = (lB.max.x + gap) - hB.min.x;
            float dz = lB.center.z - hB.center.z;

            mapGroup.localPosition = new Vector3(Offset, 0, 0);
            galGroup.localPosition = new Vector3(Offset + dx, 0, dz);

            // 바닥 판 (MapGroup 기준 좌표)
            if (plane != null)
            {
                float minX = gB.min.x - Margin;
                float maxX = hB.max.x + dx + Margin;
                float minZ = Mathf.Min(gB.min.z, lB.min.z, hB.min.z + dz) - Margin;
                float maxZ = Mathf.Max(gB.max.z, lB.max.z, hB.max.z + dz) + Margin;

                float meshX = 10f, meshZ = 10f;
                var mf = plane.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh)
                {
                    meshX = Mathf.Max(0.01f, mf.sharedMesh.bounds.size.x);
                    meshZ = Mathf.Max(0.01f, mf.sharedMesh.bounds.size.z);
                }
                plane.localRotation = Quaternion.identity;
                plane.localPosition = new Vector3((minX + maxX) / 2f, plane.localPosition.y, (minZ + maxZ) / 2f);
                plane.localScale = new Vector3((maxX - minX) / meshX, 1f, (maxZ - minZ) / meshZ);
            }
            else Debug.LogWarning("[Arrange] 바닥 판(Plane)을 못 찾아서 그대로 뒀어요.");

            PrefabUtility.SaveAsPrefabAsset(map, mapPath);
            PrefabUtility.SaveAsPrefabAsset(gal, galPath);

            Debug.Log($"[Arrange] 완료! MapGroup X={Offset}, GalleryGroup=({Offset + dx:F2}, 0, {dz:F2}), 간격={gap:F2}m");
            EditorUtility.DisplayDialog("Arrange", "배치 완료! mainScene에서 Suhyeon_map Position을 0,0,0으로 두고 확인해 보세요.", "OK");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(map);
            PrefabUtility.UnloadPrefabContents(gal);
        }
    }

    static string FindPrefab(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return p;
        }
        return null;
    }

    // 그룹이 없으면 만들고, 루트 바로 아래 다른 자식들을 전부 그룹 안으로 옮김
    static Transform GetGroup(Transform root, string groupName)
    {
        var g = root.Find(groupName);
        if (g == null)
        {
            g = new GameObject(groupName).transform;
            g.SetParent(root, false);
        }
        g.localRotation = Quaternion.identity;
        g.localScale = Vector3.one;
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            var c = root.GetChild(i);
            if (c != g) c.SetParent(g, true);
        }
        return g;
    }

    static Transform FindChild(Transform parent, string key)
    {
        key = key.ToLower();
        foreach (Transform c in parent)
            if (c.name.ToLower().Contains(key)) return c;
        return null;
    }

    static Bounds GetBounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
