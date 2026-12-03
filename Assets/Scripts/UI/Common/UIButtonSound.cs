using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 버튼 UI 효과음 (11/29, 타이틀부터). Selectable(Button 등)에 붙이는 공용 컴포넌트.
/// - 이동 소리: 사용자가 옮긴 선택에만 낸다 (ISelectHandler.OnSelect → SoundManager.PlayUiMove).
///   사용자 선택인지는 OnSelect로 오는 eventData 종류로 가린다:
///   · ↑↓ 키 내비게이션 = AxisEventData (Selectable.OnMove가 eventData.selectedObject로 선택을 옮긴다)
///   · 마우스를 올려 선택 = PointerEventData (UISelectOnHover가 SetSelectedGameObject에 포인터 이벤트를 넘긴다)
///   · 코드가 바꾼 선택(EventSystem First Selected, Init · OnEnter의 선택, UIPopup · UISelectionKeeper의 선택 되돌리기)은
///     SetSelectedGameObject(오브젝트)만 불러 기본 BaseEventData가 오므로 소리를 내지 않는다.
///   · 로딩 중(GameSceneManager.IsLoading)에도 내지 않는다.
///   · 이미 선택된 버튼에 마우스를 다시 올리면 선택이 바뀌지 않아 OnSelect가 오지 않는다.
///   · 마우스로 눌러 선택이 바뀐 클릭 소리 버튼(Button + playClick, 누름 = PointerEventData.eligibleForClick)은 이동 소리를 내지 않는다.
///     뗄 때 클릭 소리 하나만 난다 (한 동작 한 소리, 12/3: UISelectOnHover가 없는 타이틀 메뉴는 누르는 순간 선택이 바뀐다).
/// - 클릭 소리: Button.onClick에 SoundManager.PlayUiClick을 연결한다 (마우스 클릭 · Enter 모두 onClick을 거쳐 한 번).
///   Awake에서 연결해 화면 쪽 클릭 처리(씬 이동 · 팝업 열기)보다 먼저 울린다. SoundManager가 DontDestroy라 씬이 바뀌어도 끊기지 않는다.
///   버튼이 interactable이 아니면 onClick이 오지 않아 소리가 나지 않는다. onClick 안에서는 interactable을 다시 보지 않는다
///   (팝업 버튼은 화면 코드의 리스너가 먼저 팝업을 닫아 이미 interactable이 꺼져 있을 수 있다).
///   playClick을 끄면 클릭 소리는 내지 않는다 (화면 코드가 실행이 실제로 됐을 때만 내는 버튼: 새 채보 팝업 만들기 · 취소 등). Button이 아닌 Selectable(입력칸 등)은 이동 소리만 낸다.
/// - 컴포넌트 종류별 클릭 소리 (이동 소리는 Selectable 모두 OnSelect로 같다):
///   · Button: onClick (위)
///   · TMP_Dropdown: 목록을 여는 클릭 · Enter(IPointerClickHandler · ISubmitHandler, 드롭다운과 같은 오브젝트에서 같이 받는다).
///     목록이 열려 있으면 화면 전체를 막는 판(blocker)이 클릭을 받아 드롭다운까지 오지 않으므로, 여기로 오는 클릭 · Enter는 모두 여는 동작이다.
///     항목을 골라 값이 바뀔 때의 클릭 소리는 화면 코드(onValueChanged)가 낸다.
///   · Slider · Toggle · TMP_InputField 등: 클릭 소리 없음 (값이 바뀌는 소리는 화면 코드가 값 처리 함수에서 낸다)
/// - 팝업에 막힌 버튼은 이동 · 클릭 소리를 모두 내지 않는다 (IsBlockedByPopup). 화면 코드의 onClick 리스너가 이 컴포넌트보다 먼저 불려
///   팝업을 닫거나 열 수 있으므로 (팝업 버튼은 Init이 Awake보다 먼저라 그렇다) 판정은 그 결과에도 맞게 한다:
///   · 팝업 안 버튼: 그 팝업이 열려 있고 위에 다른 팝업이 있을 때만 막는다 (이 클릭이 그 팝업을 닫았으면 막지 않는다).
///   · 화면(팝업 밖) 버튼: 팝업이 열려 있으면 막는다.
///   · 둘 다 맨 위 팝업이 이번 프레임에 열렸으면(이 클릭이 연 팝업: 일시정지 메뉴 → 설정 창 · 확인 팝업 등) 막지 않는다.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonSound : MonoBehaviour, ISelectHandler, IPointerClickHandler, ISubmitHandler
{
    [Tooltip("Button.onClick에 클릭 소리를 낸다. 끄면 이동 소리만 내고, 클릭 소리는 화면 코드가 낸다")]
    [SerializeField] private bool playClick = true;

    private Button button;
    private TMP_Dropdown dropdown;

    /// <summary>클릭 소리를 내는지 (확인용)</summary>
    public bool PlayClick => playClick;

    private void Awake()
    {
        button = GetComponent<Button>();
        dropdown = GetComponent<TMP_Dropdown>();
        if (button != null) button.onClick.AddListener(OnClick);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    /// <summary>
    /// 사용자가 옮긴 선택인지 (순수 함수). 키 내비게이션(AxisEventData) · 포인터(PointerEventData)만 true.
    /// </summary>
    public static bool IsUserSelection(BaseEventData eventData)
    {
        return eventData is AxisEventData || eventData is PointerEventData;
    }

    /// <summary>마우스 버튼을 눌러 바뀐 선택인지 (순수 함수). 누르는 동안의 포인터 이벤트는 eligibleForClick이 켜져 있다 (마우스를 올리기만 한 이벤트는 꺼져 있다)</summary>
    public static bool IsPressSelection(BaseEventData eventData)
    {
        return eventData is PointerEventData pointer && pointer.eligibleForClick;
    }

    /// <summary>이동 소리를 낼지 (순수 함수)</summary>
    /// <param name="eventData">OnSelect로 온 이벤트</param>
    /// <param name="isLoading">씬 로딩 중</param>
    /// <param name="blockedByPopup">팝업에 막힌 뒤 화면 버튼</param>
    /// <param name="playsClick">이 버튼이 뗄 때 클릭 소리를 내는지 (Button + playClick). 눌러 바뀐 선택이면 이동 소리 대신 클릭 소리 하나만</param>
    public static bool ShouldPlayMove(BaseEventData eventData, bool isLoading, bool blockedByPopup, bool playsClick = false)
    {
        if (playsClick && IsPressSelection(eventData)) return false;
        return IsUserSelection(eventData) && !isLoading && !blockedByPopup;
    }

    /// <summary>클릭 소리를 낼지 (순수 함수)</summary>
    public static bool ShouldPlayClick(bool interactable, bool blockedByPopup)
    {
        return interactable && !blockedByPopup;
    }

    /// <summary>
    /// 선택이 이 버튼으로 바뀌었을 때. 사용자가 옮긴 선택이면 이동 소리를 낸다.
    /// </summary>
    public void OnSelect(BaseEventData eventData)
    {
        bool isLoading = GameSceneManager.HasInstance && GameManager.Scene.IsLoading;
        if (!ShouldPlayMove(eventData, isLoading, IsBlockedByPopup(), button != null && playClick)) return;
        if (SoundManager.HasInstance) GameManager.Sound.PlayUiMove();
    }

    /// <summary>드롭다운: 마우스 왼쪽 클릭으로 목록을 연다 (TMP_Dropdown.OnPointerClick과 같은 조건)</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (dropdown == null || eventData.button != PointerEventData.InputButton.Left) return;
        PlayClickIfAllowed(dropdown.IsInteractable());
    }

    /// <summary>드롭다운: Enter로 목록을 연다</summary>
    public void OnSubmit(BaseEventData eventData)
    {
        if (dropdown == null) return;
        PlayClickIfAllowed(dropdown.IsInteractable());
    }

    /// <summary>Button.onClick (onClick은 interactable일 때만 온다)</summary>
    private void OnClick()
    {
        PlayClickIfAllowed(true);
    }

    private void PlayClickIfAllowed(bool interactable)
    {
        if (!playClick) return;
        if (!ShouldPlayClick(interactable, IsBlockedByPopup())) return;
        if (SoundManager.HasInstance) GameManager.Sound.PlayUiClick();
    }

    /// <summary>팝업에 막혔으면 true (팝업 안 버튼: 그 팝업 위에 다른 팝업이 있을 때, 화면 버튼: 이번 프레임 전에 열린 팝업이 있을 때)</summary>
    private bool IsBlockedByPopup()
    {
        if (!UIManager.HasInstance || !GameManager.UI.HasOpenPopup) return false;

        UIPopup top = GameManager.UI.TopPopup;
        // 소속 팝업은 쓸 때 찾는다 (드롭다운 목록 항목은 부모 없이 만들어진 뒤 드롭다운 아래로 옮겨져 Awake 때는 부모가 없다)
        UIPopup ownerPopup = GetComponentInParent<UIPopup>(true);
        bool topOpenedNow = top != null && top.OpenedFrame == Time.frameCount;
        if (ownerPopup != null) return ownerPopup.IsOpen && top != ownerPopup && !topOpenedNow;
        return !topOpenedNow;
    }
}
