using System.Collections;
using UnityEngine;

// 판이 다 채워지면 소리가 남 (후광 판을 넣으면 빛도 남)
[RequireComponent(typeof(ComposingFrame))]
public class FrameCompleteEffect : MonoBehaviour
{
    [Header("소리")]
    public AudioClip completeClip;
    [Range(0f, 1f)] public float volume = 0.7f;
    [Tooltip("마지막 활자 소리와 겹치지 않게 늦추는 시간(초)")]
    public float soundDelay = 0.2f;

    [Header("후광 (비워 두면 빛나지 않음)")]
    public Renderer halo;
    public Color haloColor = new Color(1f, 0.8f, 0.4f);
    [Range(0f, 1f)] public float maxAlpha = 0.9f;
    public float duration = 1.4f;
    public int pulses = 2;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    ComposingFrame frame;
    MaterialPropertyBlock block;

    void Awake()
    {
        frame = GetComponent<ComposingFrame>();
        block = new MaterialPropertyBlock();
        SetAlpha(0f);
    }

    void OnEnable()  { frame.onCompleted.AddListener(Play); }
    void OnDisable() { frame.onCompleted.RemoveListener(Play); }

    public void Play()
    {
        StopAllCoroutines();
        StartCoroutine(PlaySound());
        if (halo != null) StartCoroutine(Pulse());
    }

    IEnumerator PlaySound()
    {
        if (completeClip == null) yield break;
        if (soundDelay > 0f) yield return new WaitForSeconds(soundDelay);
        AudioSource.PlayClipAtPoint(completeClip, transform.position, volume);
    }

    IEnumerator Pulse()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float wave = Mathf.Abs(Mathf.Sin(t * Mathf.PI * pulses));
            float fade = 1f - t * 0.5f;
            SetAlpha(maxAlpha * wave * fade);
            yield return null;
        }
        SetAlpha(0f);
    }

    void SetAlpha(float alpha)
    {
        if (halo == null) return;
        Color c = haloColor;
        c.a = alpha;
        halo.GetPropertyBlock(block);
        block.SetColor(BaseColor, c);
        halo.SetPropertyBlock(block);
        halo.enabled = alpha > 0.001f;
    }
}