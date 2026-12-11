using UnityEngine;
using UnityEngine.Events;

// 체험 시간을 재는 공용 타이머. 씬에 하나만 둠
public class PlayTimer : MonoBehaviour
{
    public static PlayTimer Instance { get; private set; }

    public UnityEvent onFinished;

    public float Elapsed { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }

    float startTime;

    // 예: 02:37
    public string Formatted
    {
        get
        {
            int total = Mathf.FloorToInt(Elapsed);
            return string.Format("{0:00}:{1:00}", total / 60, total % 60);
        }
    }

    void Awake() { Instance = this; }

    void Update()
    {
        if (IsRunning) Elapsed = Time.time - startTime;
    }

    // 시작. 여러 번 불러도 처음 한 번만 동작
    public void Begin()
    {
        if (IsRunning || IsFinished) return;
        startTime = Time.time;
        IsRunning = true;
    }

    // 끝
    public void Finish()
    {
        if (!IsRunning) return;
        Elapsed = Time.time - startTime;
        IsRunning = false;
        IsFinished = true;
        Debug.Log("Play time: " + Formatted);
        onFinished.Invoke();
    }

    // 다시 하기용
    public void ResetTimer()
    {
        Elapsed = 0f;
        IsRunning = false;
        IsFinished = false;
    }
}