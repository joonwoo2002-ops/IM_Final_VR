using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: Suhyeon > Block Lobby Side Rooms
// Suhyeon_map 프리팹을 열고 Lobby(hall)을 선택한 뒤 실행.
// 로비 양쪽 방 자리에 보이지 않는 벽(콜라이더)을 세워 들어가지 못하게 함.
public static class LobbyRoomBlocker
{
    [MenuItem("Suhyeon/Block Lobby Side Rooms")]
    static void Block()
    {
        var hall = Selection.activeGameObject;
        if (hall == null)
        {
            EditorUtility.DisplayDialog("Block Rooms", "Hierarchy에서 Lobby(hall)을 먼저 선택하세요.", "OK");
            return;
        }

        var rs = hall.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);

        bool wideOnZ = b.size.z >= b.size.x;
        float length = wideOnZ ? b.size.z : b.size.x;
        float depth = wideOnZ ? b.size.x : b.size.z;
        float roomLen = length * 0.27f;   // 양쪽 방이 차지하는 비율 (필요하면 Scale로 조절)
        float height = 3.5f;

        var root = new GameObject("RoomBlockers");
        StageUtility.PlaceGameObjectInCurrentStage(root);
        Undo.RegisterCreatedObjectUndo(root, "Room Blockers");
        root.transform.SetParent(hall.transform.parent, true);
        root.transform.position = b.center;

        for (int side = -1; side <= 1; side += 2)
        {
            var w = new GameObject(side < 0 ? "Blocker_RoomA" : "Blocker_RoomB");
            w.transform.SetParent(root.transform, false);
            float offset = side * (length * 0.5f - roomLen * 0.5f);
            w.transform.position = b.center + (wideOnZ ? Vector3.forward : Vector3.right) * offset
                                   + Vector3.up * (b.min.y + height * 0.5f - b.center.y);
            var col = w.AddComponent<BoxCollider>();
            col.size = wideOnZ ? new Vector3(depth, height, roomLen) : new Vector3(roomLen, height, depth);
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("양쪽 방에 보이지 않는 벽 생성 완료 (Scene에서 초록 상자 테두리로 보임). Cmd+S로 저장!");
    }
}
