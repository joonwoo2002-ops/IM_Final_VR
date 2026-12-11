using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class TypePiece : MonoBehaviour
{
    [Tooltip("이 활자의 글자. 예: 直")]
    public string character;

    [Tooltip("칸이 아닌 곳에 놓아도 처음 자리로 돌아가게 할지")]
    public bool returnHomeWhenDropped = true;

    [Tooltip("돌아가는 데 걸리는 시간(초)")]
    public float returnDuration = 0.35f;

    [Tooltip("돌아갈 때 위로 솟는 높이(미터)")]
    public float arcHeight = 0.08f;

    XRGrabInteractable grab;
    Rigidbody rb;
    Vector3 homePosition;
    Quaternion homeRotation;
    bool returning;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        homePosition = transform.position;
        homeRotation = transform.rotation;
    }

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    // 손으로 처음 집는 순간 타이머 시작
    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (args.interactorObject is TypeSocket) return;
        if (PlayTimer.Instance != null) PlayTimer.Instance.Begin();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        // 소켓에서 빠져나온 경우(손이 집어 간 경우)는 무시
        if (args.interactorObject is TypeSocket) return;
        if (returning) return;

        bool overSocket = false;
        bool willFit = false;
        foreach (var interactor in grab.interactorsHovering)
        {
            if (interactor is TypeSocket socket)
            {
                overSocket = true;
                if (socket.Accepts(this) && !socket.IsFilled) willFit = true;
            }
        }

        if (willFit) return; // 맞는 칸: 소켓이 알아서 끼움

        if (overSocket)
        {
            TypeSfx.PlayWrong(transform.position);
            StartCoroutine(ReturnHome());
        }
        else if (returnHomeWhenDropped)
        {
            StartCoroutine(ReturnHome());
        }
    }

    IEnumerator ReturnHome()
    {
        returning = true;
        yield return new WaitForFixedUpdate(); // 놓는 처리가 끝난 뒤 시작

        if (grab.isSelected) { returning = false; yield break; }

        // 날아가는 동안은 잡을 수 없고 물리도 멈춤
        grab.enabled = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        bool wasKinematic = rb.isKinematic;
        rb.isKinematic = true;

        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, returnDuration);
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

            Vector3 p = Vector3.Lerp(startPosition, homePosition, e);
            p.y += Mathf.Sin(e * Mathf.PI) * arcHeight; // 살짝 포물선

            transform.SetPositionAndRotation(p, Quaternion.Slerp(startRotation, homeRotation, e));
            yield return null;
        }

        transform.SetPositionAndRotation(homePosition, homeRotation);
        rb.isKinematic = wasKinematic;
        grab.enabled = true;
        returning = false;
    }
}