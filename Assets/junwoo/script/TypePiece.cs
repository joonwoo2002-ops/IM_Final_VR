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

    XRGrabInteractable grab;
    Rigidbody rb;
    Vector3 homePosition;
    Quaternion homeRotation;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        homePosition = transform.position;
        homeRotation = transform.rotation;
    }

    void OnEnable()  { grab.selectExited.AddListener(OnReleased); }
    void OnDisable() { grab.selectExited.RemoveListener(OnReleased); }

    void OnReleased(SelectExitEventArgs args)
    {
        // 소켓에서 빠져나온 경우(손이 집어 간 경우)는 무시
        if (args.interactorObject is TypeSocket) return;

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
        yield return new WaitForFixedUpdate(); // 놓는 처리가 끝난 뒤 이동
        if (grab.isSelected) yield break;      // 그 사이 다시 잡혔으면 취소

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(homePosition, homeRotation);
    }
}