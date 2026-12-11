using UnityEngine;
using TMPro;

// 이 스크립트를 붙인 글자에 체험 시간이 표시됨
[RequireComponent(typeof(TMP_Text))]
public class PlayTimeLabel : MonoBehaviour
{
    [Tooltip("{0} 자리에 시간이 들어감")]
    public string format = "Time  {0}";

    [Tooltip("끝나기 전에는 숨길지")]
    public bool hideUntilFinished = true;

    TMP_Text label;

    void Awake()
    {
        label = GetComponent<TMP_Text>();
        if (hideUntilFinished) label.text = "";
    }

    void Update()
    {
        var timer = PlayTimer.Instance;
        if (timer == null) return;

        if (timer.IsFinished || (!hideUntilFinished && timer.IsRunning))
            label.text = string.Format(format, timer.Formatted);
    }
}