using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

// 칸이 전부 채워졌는지 확인하고 완료 신호를 보냄
public class ComposingFrame : MonoBehaviour
{
    [Tooltip("이 판의 소켓들. 끼우게 할 순서대로 넣기")]
    public TypeSocket[] sockets;

    [Tooltip("(선택) 다음에 끼울 칸을 알려 주는 표시. sockets와 같은 순서")]
    public GameObject[] highlights;

    [Tooltip("모든 칸이 채워졌을 때 실행")]
    public UnityEvent onCompleted;

    public bool IsCompleted { get; private set; }

    void OnEnable()
    {
        foreach (var s in sockets)
        {
            s.selectEntered.AddListener(OnPlaced);
            s.selectExited.AddListener(OnRemoved);
        }
        Refresh();
    }

    void OnDisable()
    {
        foreach (var s in sockets)
        {
            s.selectEntered.RemoveListener(OnPlaced);
            s.selectExited.RemoveListener(OnRemoved);
        }
    }

    void OnPlaced(SelectEnterEventArgs args) => Refresh();
    void OnRemoved(SelectExitEventArgs args) => Refresh();

    void Refresh()
    {
        int next = -1;
        for (int i = 0; i < sockets.Length; i++)
        {
            if (!sockets[i].IsFilled) { next = i; break; }
        }

        if (highlights != null)
        {
            for (int i = 0; i < highlights.Length; i++)
            {
                if (highlights[i] != null) highlights[i].SetActive(i == next);
            }
        }

        bool allFilled = next == -1 && sockets.Length > 0;
        if (allFilled && !IsCompleted)
        {
            IsCompleted = true;
            Debug.Log(name + ": 조판 완료");
            onCompleted.Invoke();
        }
        else if (!allFilled)
        {
            IsCompleted = false;
        }
    }
}