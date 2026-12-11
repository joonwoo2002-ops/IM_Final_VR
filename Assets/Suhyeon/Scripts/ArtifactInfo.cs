using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 유리 진열장(GlassCase)에 붙이는 스크립트.
// 같은 오브젝트의 XR Simple Interactable을 컨트롤러로 선택하면 설명 패널이 켜지고 꺼짐.
// 연결은 코드가 자동으로 하므로 Inspector 이벤트에 따로 연결하지 말 것.
public class ArtifactInfo : MonoBehaviour
{
    [Tooltip("이 유물 위에 뜰 인포메이션 패널 (World Space Canvas)")]
    public GameObject infoPanel;

    private bool viewed = false;
    private XRSimpleInteractable interactable;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
    }

    void OnEnable()
    {
        if (interactable != null) interactable.selectEntered.AddListener(OnSelect);
    }

    void OnDisable()
    {
        if (interactable != null) interactable.selectEntered.RemoveListener(OnSelect);
    }

    void Start()
    {
        if (infoPanel != null) infoPanel.SetActive(false);
    }

    private void OnSelect(SelectEnterEventArgs args)
    {
        ToggleInfo();
    }

    public void ToggleInfo()
    {
        if (infoPanel == null) return;

        bool show = !infoPanel.activeSelf;
        infoPanel.SetActive(show);

        if (show && !viewed)
        {
            viewed = true;
            if (EntranceManager.Instance != null)
                EntranceManager.Instance.MarkViewed(this);
        }
    }
}
