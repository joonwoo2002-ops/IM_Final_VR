using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// 내 프리팹 안의 빈 오브젝트에 붙이기.
// 유물 3개를 모두 보면 onAllViewed 이벤트 실행.
// (팀 프로젝트가 mainScene 하나로 진행되므로 씬을 바꾸지 않고,
//  다음 구역으로 이동하는 동작은 Inspector에서 이벤트로 연결)
public class EntranceManager : MonoBehaviour
{
    public static EntranceManager Instance;

    public int requiredCount = 3;

    [Tooltip("선택: 다 봤을 때 켜질 안내 문구나 문 오브젝트")]
    public GameObject completePrompt;

    [Tooltip("다 봤을 때 실행할 동작 (예: 문 열기, 다음 구역 활성화)")]
    public UnityEvent onAllViewed;

    private readonly HashSet<ArtifactInfo> viewed = new HashSet<ArtifactInfo>();
    private bool done = false;

    void Awake()
    {
        Instance = this;
        if (completePrompt != null) completePrompt.SetActive(false);
    }

    public void MarkViewed(ArtifactInfo artifact)
    {
        viewed.Add(artifact);
        Debug.Log($"유물 확인: {viewed.Count}/{requiredCount}");

        if (!done && viewed.Count >= requiredCount)
        {
            done = true;
            if (completePrompt != null) completePrompt.SetActive(true);
            onAllViewed.Invoke();
        }
    }
}
