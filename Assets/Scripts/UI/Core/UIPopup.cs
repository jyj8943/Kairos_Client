using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 팝업(Popup_)의 기반 클래스. UIBase를 상속한다.
/// - 열면 UIManager 팝업 스택 맨 위에 올라가고, 같은 Canvas 안에서 맨 앞에 그린다 (SetAsLastSibling).
/// - 뒤 화면을 덮는 배경은 팝업 맨 아래 PopupBackdrop에 둔다 (기획서 3-7 팝업 공통 톤): 열 때 지금 화면을 캡처해 흐리고 그 위에 덮개(Img_Dim, 클릭을 막음 = dimBackground).
/// - 공통 톤 색(덮개·패널·그림자·제목 등 UIThemeColor 역할)은 각 팝업 Init에서 InitPopupTone()으로 칠한다.
/// - 키보드 선택: 열 때 EventSystem의 지금 선택을 기억하고 firstSelected로 옮긴다. 닫으면 기억한 선택으로 되돌린다
///   (그 오브젝트가 사라졌거나 꺼졌으면 그대로 둔다).
/// - ESC는 UIManager가 받아 맨 위 팝업의 OnCancelRequested()를 부른다. 기본은 Close()이고 팝업마다 바꿀 수 있다.
/// - 바깥(어두운 배경) 클릭: closeOnOutsideClick이 켜져 있으면 OnCancelRequested(), 아니면 무시한다.
///   배경 Image의 클릭이 부모인 이 오브젝트까지 올라오므로 여기서 받는다.
/// </summary>
public abstract class UIPopup : UIBase, IPointerClickHandler
{
    [Header("팝업")]
    [Tooltip("바깥(어두운 배경)을 클릭하면 OnCancelRequested()를 부른다")]
    [SerializeField] private bool closeOnOutsideClick;
    [Tooltip("열 때 처음 선택할 Selectable")]
    [SerializeField] private Selectable firstSelected;
    [Tooltip("뒤 화면을 덮는 덮개 (PopupBackdrop/Img_Dim). 바깥 클릭 판정에 쓴다")]
    [SerializeField] private GameObject dimBackground;
    [Tooltip("뒤 화면 블러 + 덮개 (PopupBackdrop, 팝업 맨 아래). 열 때 화면을 캡처해 흐린다")]
    [SerializeField] private PopupBackdrop backdrop;

    private GameObject previousSelected;

    /// <summary>마지막으로 연 프레임 (Time.frameCount). 같은 프레임에 연 팝업은 그 팝업을 연 버튼의 클릭 소리를 막지 않는다 (UIButtonSound)</summary>
    public int OpenedFrame { get; private set; } = -1;

    public override UILayer Layer => UILayer.Popup;

    /// <summary>뒤 화면 블러 + 덮개 (확인용)</summary>
    public PopupBackdrop Backdrop => backdrop;

    /// <summary>
    /// 팝업 공통 톤 색을 칠한다: 팝업 아래 모든 UIThemeColor(덮개·패널·그림자·제목·구분선 등)와 뒤 화면 블러 설정. 각 팝업 Init 처음에 부른다.
    /// </summary>
    protected void InitPopupTone()
    {
        UIThemeColor.ApplyAll(gameObject);
        if (backdrop != null) backdrop.Init();
    }

    /// <summary>
    /// 열고 팝업 스택에 올린다. 지금 선택을 기억하고 firstSelected를 선택한다.
    /// </summary>
    public override void Open()
    {
        if (IsOpen) return;

        EventSystem eventSystem = EventSystem.current;
        previousSelected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;

        OpenedFrame = Time.frameCount;
        transform.SetAsLastSibling();
        base.Open();
        GameManager.UI.PushPopup(this);
        // 이 프레임 끝(팝업은 아직 페이드 0)에 지금 화면을 캡처해 흐린다
        if (backdrop != null) backdrop.Capture();

        if (eventSystem != null && firstSelected != null)
            eventSystem.SetSelectedGameObject(firstSelected.gameObject);
    }

    /// <summary>
    /// 닫고 팝업 스택에서 뺀다. 기억한 선택이 남아 있으면 되돌린다.
    /// </summary>
    public override void Close()
    {
        if (!IsOpen) return;

        base.Close();
        if (UIManager.HasInstance) GameManager.UI.RemovePopup(this);

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && previousSelected != null && previousSelected.activeInHierarchy)
            eventSystem.SetSelectedGameObject(previousSelected);
        previousSelected = null;
    }

    /// <summary>
    /// 선택을 비워 둬야 하는 동안 true (예: 오프셋 측정 중). 맨 위 팝업이 true면 UISelectionKeeper가 선택을 되돌리지 않는다.
    /// </summary>
    public virtual bool KeepsSelectionEmpty => false;

    /// <summary>
    /// ESC가 왔을 때 할 일. 기본은 닫기. 팝업마다 바꾼다 (Popup_Confirm: 취소, Popup_Pause: 계속).
    /// </summary>
    public virtual void OnCancelRequested()
    {
        Close();
    }

    /// <summary>
    /// 어두운 배경을 클릭했을 때만 반응한다 (패널 안 클릭은 무시).
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!closeOnOutsideClick || !IsOpen || dimBackground == null) return;

        if (eventData.pointerCurrentRaycast.gameObject == dimBackground)
            OnCancelRequested();
    }
}
