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
/// - 클릭 소리: Button.onClick에 SoundManager.PlayUiClick을 연결한다 (마우스 클릭 · Enter 모두 onClick을 거쳐 한 번).
///   Awake에서 연결해 화면 쪽 클릭 처리(씬 이동 · 팝업 열기)보다 먼저 울린다. SoundManager가 DontDestroy라 씬이 바뀌어도 끊기지 않는다.
///   버튼이 interactable이 아니면 내지 않는다.
///   playClick을 끄면 클릭 소리는 내지 않는다 (화면 코드가 실행이 실제로 됐을 때만 내는 버튼: 새 채보 팝업 만들기 · 취소 등). Button이 아닌 Selectable(입력칸 등)은 이동 소리만 낸다.
/// - 팝업이 열려 있으면(HasOpenPopup) 맨 위 팝업 밖의 버튼은 이동 · 클릭 소리를 모두 내지 않는다 (팝업 안 버튼은 낸다).
/// </summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonSound : MonoBehaviour, ISelectHandler
{
    [Tooltip("Button.onClick에 클릭 소리를 낸다. 끄면 이동 소리만 내고, 클릭 소리는 화면 코드가 낸다")]
    [SerializeField] private bool playClick = true;

    private Selectable selectable;
    private Button button;

    /// <summary>클릭 소리를 내는지 (확인용)</summary>
    public bool PlayClick => playClick;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        button = GetComponent<Button>();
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

    /// <summary>이동 소리를 낼지 (순수 함수)</summary>
    /// <param name="eventData">OnSelect로 온 이벤트</param>
    /// <param name="isLoading">씬 로딩 중</param>
    /// <param name="blockedByPopup">팝업에 막힌 뒤 화면 버튼</param>
    public static bool ShouldPlayMove(BaseEventData eventData, bool isLoading, bool blockedByPopup)
    {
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
        if (!ShouldPlayMove(eventData, isLoading, IsBlockedByPopup())) return;
        if (SoundManager.HasInstance) GameManager.Sound.PlayUiMove();
    }

    private void OnClick()
    {
        if (!playClick) return;
        if (!ShouldPlayClick(selectable != null && selectable.IsInteractable(), IsBlockedByPopup())) return;
        if (SoundManager.HasInstance) GameManager.Sound.PlayUiClick();
    }

    /// <summary>팝업이 열려 있고 이 버튼이 맨 위 팝업 안에 있지 않으면 true</summary>
    private bool IsBlockedByPopup()
    {
        if (!UIManager.HasInstance || !GameManager.UI.HasOpenPopup) return false;

        UIPopup top = GameManager.UI.TopPopup;
        return top == null || !transform.IsChildOf(top.transform);
    }
}
