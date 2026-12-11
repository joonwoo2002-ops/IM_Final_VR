using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 모든 활자에 똑같이 반응하지만, 글자가 맞는 활자만 끼워지는 소켓
public class TypeSocket : XRSocketInteractor
{
    [Tooltip("이 칸에 들어가야 하는 글자. 예: 直")]
    public string expectedCharacter;

    [Tooltip("활자 중심이 칸 중심에서 이 거리(미터) 안에 들어와야 반응. 작을수록 정확히 놓아야 함")]
    public float snapDistance = 0.05f;

    public bool IsFilled => hasSelection;

    public bool Accepts(TypePiece piece)
    {
        return piece != null && piece.character == expectedCharacter;
    }

    bool IsCloseEnough(IXRInteractable interactable)
    {
        // 이미 끼워진 활자는 거리와 상관없이 유지
        if (interactable is IXRSelectInteractable s && IsSelecting(s)) return true;

        Vector3 slotCenter = attachTransform != null ? attachTransform.position : transform.position;
        return Vector3.Distance(interactable.transform.position, slotCenter) <= snapDistance;
    }

    // 표시(빛남)는 어떤 활자든 똑같이, 단 충분히 가까울 때만
    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable)
            && interactable.transform.GetComponent<TypePiece>() != null
            && IsCloseEnough(interactable);
    }

    // 끼워지는 것은 글자가 맞고 충분히 가까울 때만
    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable)
            && Accepts(interactable.transform.GetComponent<TypePiece>())
            && IsCloseEnough(interactable);
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        TypeSfx.PlayCorrect(transform.position);
    }
}