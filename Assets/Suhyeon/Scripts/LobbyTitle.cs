using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 로비 타이틀: 플레이어가 로비 근처에 오면 제목 패널과 START 버튼이 나타나고,
// START 버튼을 컨트롤러로 선택(Grip)하면 패널이 사라지며 다음 단계로 진행.
public class LobbyTitle : MonoBehaviour
{
    public CanvasGroup panel;
    public XRSimpleInteractable startButton;

    [Tooltip("이 거리 안으로 들어오면 타이틀이 나타남 (m)")]
    public float showDistance = 9f;
    public float fadeTime = 0.8f;

    [Header("START 후 이동 (선택)")]
    [Tooltip("START를 누르면 이 이름의 오브젝트 위치로 이동. 비워두면 이동하지 않음.")]
    public string teleportTargetName = "GalleryStartPoint";
    public UnityEvent onStart;

    private bool shown, started;
    private Transform cam;

    void Awake()
    {
        if (panel != null) { panel.alpha = 0f; panel.gameObject.SetActive(false); }
        if (startButton != null) startButton.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        if (startButton != null) startButton.selectEntered.AddListener(OnSelect);
    }

    void OnDisable()
    {
        if (startButton != null) startButton.selectEntered.RemoveListener(OnSelect);
    }

    void Update()
    {
        if (shown) return;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        Vector3 a = cam.position; a.y = 0f;
        Vector3 b = transform.position; b.y = 0f;
        if (Vector3.Distance(a, b) <= showDistance) Show();
    }

    public void Show()
    {
        if (shown) return;
        shown = true;
        if (panel != null) { panel.gameObject.SetActive(true); StartCoroutine(Fade(0f, 1f, null)); }
        if (startButton != null) startButton.gameObject.SetActive(true);
    }

    private void OnSelect(SelectEnterEventArgs args) { StartExperience(); }

    public void StartExperience()
    {
        if (started) return;
        started = true;
        if (startButton != null) startButton.gameObject.SetActive(false);
        StartCoroutine(Fade(1f, 0f, () =>
        {
            if (panel != null) panel.gameObject.SetActive(false);
            TeleportIfNeeded();
            onStart.Invoke();
        }));
    }

    private void TeleportIfNeeded()
    {
        if (string.IsNullOrEmpty(teleportTargetName)) return;
        var target = GameObject.Find(teleportTargetName);
        if (target == null) { Debug.Log($"[LobbyTitle] '{teleportTargetName}' 오브젝트가 없어 이동하지 않았어요."); return; }
        var origin = FindFirstObjectByType<XROrigin>();
        if (origin == null) return;
        origin.MoveCameraToWorldLocation(target.transform.position + Vector3.up * origin.CameraInOriginSpaceHeight);
        origin.MatchOriginUpCameraForward(Vector3.up, target.transform.forward);
    }

    private IEnumerator Fade(float from, float to, System.Action done)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, fadeTime);
            if (panel != null) panel.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        done?.Invoke();
    }
}
