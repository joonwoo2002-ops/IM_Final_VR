using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 모든 활자에 똑같이 반응하지만, 글자가 맞는 활자만 끼워지는 소켓
public class TypeSocket : XRSocketInteractor
{
    [Tooltip("이 칸에 들어가야 하는 글자. 예: 直")]
    public string expectedCharacter;

    public bool IsFilled => hasSelection;

    public bool Accepts(TypePiece piece)
    {
        return piece != null && piece.character == expectedCharacter;
    }

    // 표시(빛남)는 어떤 활자든 똑같이
    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable)
            && interactable.transform.GetComponent<TypePiece>() != null;
    }

    // 끼워지는 것은 글자가 맞을 때만
    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable)
            && Accepts(interactable.transform.GetComponent<TypePiece>());
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        TypeSfx.PlayCorrect(transform.position);
    }
}