using UnityEngine;

// 정답/오답 소리를 한곳에서 관리
public class TypeSfx : MonoBehaviour
{
    public AudioClip correctClip;
    public AudioClip wrongClip;
    [Range(0f, 1f)] public float volume = 1f;

    static TypeSfx instance;

    void Awake() { instance = this; }

    public static void PlayCorrect(Vector3 position)
    {
        if (instance != null && instance.correctClip != null)
            AudioSource.PlayClipAtPoint(instance.correctClip, position, instance.volume);
    }

    public static void PlayWrong(Vector3 position)
    {
        if (instance != null && instance.wrongClip != null)
            AudioSource.PlayClipAtPoint(instance.wrongClip, position, instance.volume);
    }
}