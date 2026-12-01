using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 곡 선택 나만의 채보 탭 휴지통 버튼 (12/1, 와이어프레임 24). Canvas_SongSelect/MyChartPanel/Btn_DeleteChart, 38×38 · 모서리 9.
/// - 흰 유리 + 회색 휴지통(Img_Icon). 마우스 올림 · 누름이면 연빨강 바탕 + 빨강 휴지통 (UITheme 위험 색).
/// - 하나만 두고 곡 선택이 대상 채보 줄(마우스를 올린 줄, 없으면 고른 줄) 옆으로 옮긴다: 중심 x 1876, y는 그 줄 가운데 (스크롤되면 따라간다).
/// - 누르기 칸을 줄 쪽(왼쪽)으로 넓혀(raycastPadding) 줄 → 버튼으로 마우스를 옮기는 사이에도 버튼 위로 본다.
/// - 클릭은 곡 선택이 넘긴 함수(Del과 같은 삭제 확인, 대상 줄을 넘긴다)를 부른다. 키보드 이동 대상이 아니다.
/// </summary>
[RequireComponent(typeof(Button))]
public class Btn_DeleteChart : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Tooltip("휴지통 아이콘 (Img_Icon)")]
    [SerializeField] private Image icon;

    private Button button;
    private Action onClick;
    private bool isHovered;
    private bool isPressed;

    /// <summary>버튼 (확인용)</summary>
    public Button Button => button;

    /// <summary>마우스가 버튼(넓힌 누르기 칸 포함) 위에 있으면 true</summary>
    public bool IsPointerOver => isHovered;

    /// <summary>휴지통 아이콘 (확인용)</summary>
    public Image Icon => icon;

    private void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        if (button == null) button = GetComponent<Button>();
    }

    /// <summary>색을 칠하고 클릭 때 부를 함수를 연결한다. 처음에는 숨긴다</summary>
    public void Init(Action onClick)
    {
        CacheComponents();
        this.onClick = onClick;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.RemoveListener(OnClick);
        button.onClick.AddListener(OnClick);
        if (button.targetGraphic is Image fill)
            fill.raycastPadding = new Vector4(-GameConstants.SongSelect.DeleteButtonHitPadding, 0f, 0f, 0f);

        isHovered = false;
        isPressed = false;
        Paint();
        SetShown(false);
    }

    /// <summary>보이거나 숨긴다. 숨기면 마우스 올림 · 누름 상태를 지운다</summary>
    public void SetShown(bool shown)
    {
        if (!shown)
        {
            isHovered = false;
            isPressed = false;
        }
        if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
        Paint();
    }

    /// <summary>누를 수 있는지 (곡 선택을 떠나는 중이면 끈다)</summary>
    public void SetInteractable(bool interactable)
    {
        CacheComponents();
        button.interactable = interactable;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        Paint();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        Paint();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        Paint();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        Paint();
    }

    /// <summary>평소 = 흰 유리 + 회색 휴지통, 마우스 올림 · 누름 = 연빨강 바탕 + 빨강 휴지통</summary>
    private void Paint()
    {
        if (button == null) return;
        UITheme theme = UITheme.Current;
        bool hot = (isHovered || isPressed) && button.interactable;
        if (button.targetGraphic != null) button.targetGraphic.color = hot ? theme.DangerSelectedBackground : theme.iconButtonFill;
        if (icon != null) icon.color = hot ? theme.danger : theme.textMuted;
    }

    /// <summary>지금 바탕 · 아이콘 색 (확인용)</summary>
    public Color FillColor => button != null && button.targetGraphic != null ? button.targetGraphic.color : Color.clear;
    public Color IconColor => icon != null ? icon.color : Color.clear;

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        onClick?.Invoke();
    }
}
