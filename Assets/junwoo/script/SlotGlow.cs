using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

// 활자가 가까이 오면 칸이 부드럽게 빛나고, 끼워지면 한 번 반짝임
[RequireComponent(typeof(TypeSocket))]
public class SlotGlow : MonoBehaviour
{
    public Renderer glowRenderer;
    public Color glowColor = new Color(1f, 0.78f, 0.4f);
    [Range(0f, 1f)] public float maxAlpha = 0.8f;
    public float fadeSpeed = 4f;      // 켜지고 꺼지는 빠르기
    public float pulseSpeed = 2.5f;   // 숨 쉬는 빠르기
    [Range(0f, 1f)] public float pulseAmount = 0.25f;
    public float flashTime = 0.35f;   // 끼워질 때 반짝이는 시간

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    TypeSocket socket;
    MaterialPropertyBlock block;
    float current;
    float flash;

    void Awake()
    {
        socket = GetComponent<TypeSocket>();
        block = new MaterialPropertyBlock();
        Apply(0f);
    }

    void OnEnable()  { socket.selectEntered.AddListener(OnFilled); }
    void OnDisable() { socket.selectEntered.RemoveListener(OnFilled); }

    void OnFilled(SelectEnterEventArgs args) { flash = 1f; }

    void Update()
    {
        bool hovering = socket.hasHover && !socket.hasSelection;
        float target = hovering ? maxAlpha : 0f;
        current = Mathf.MoveTowards(current, target, fadeSpeed * Time.deltaTime);

        float pulse = 1f - pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / flashTime);

        Apply(Mathf.Max(current * pulse, flash));
    }

    void Apply(float alpha)
    {
        if (glowRenderer == null) return;
        Color c = glowColor;
        c.a = alpha;
        glowRenderer.GetPropertyBlock(block);
        block.SetColor(BaseColor, c);
        glowRenderer.SetPropertyBlock(block);
        glowRenderer.enabled = alpha > 0.001f;
    }
}