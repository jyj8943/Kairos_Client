using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 곡 선택 오른쪽 위 설정 톱니 버튼 (12/1, 와이어프레임 24). Canvas_SongSelect/Btn_Settings, 중심 (1840, 70) · 지름 48.
/// - 흰 유리 원(버튼 Image) + 톱니 아이콘(Img_Icon). 마우스를 올리거나 선택되면 하늘색 링(Img_Ring).
/// - 색은 UITheme 한 곳에서 Init 때 칠한다 (씬에 색을 저장하지 않는다).
/// - 클릭은 곡 선택이 넘긴 함수(F1과 같은 Canvas_SongSelect.OpenSettings)를 부른다.
/// - 키보드 이동 대상이 아니다 (Navigation None). 곡 선택이 키보드 선택을 고른 줄로 되돌린다.
/// </summary>
[RequireComponent(typeof(Button))]
public class Btn_Settings : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [Tooltip("톱니 아이콘 (Img_Icon)")]
    [SerializeField] private Image icon;
    [Tooltip("마우스 올림 · 선택 링 (Img_Ring, 포인트색)")]
    [SerializeField] private Image ring;

    private Button button;
    private Action onClick;
    private bool isHovered;
    private bool isSelected;

    /// <summary>버튼 (확인용)</summary>
    public Button Button => button;

    /// <summary>링이 보이면 true (확인용)</summary>
    public bool IsRingShown => ring != null && ring.gameObject.activeSelf;

    private void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        if (button == null) button = GetComponent<Button>();
    }

    /// <summary>색을 칠하고 클릭 때 부를 함수를 연결한다</summary>
    public void Init(Action onClick)
    {
        CacheComponents();
        this.onClick = onClick;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.RemoveListener(OnClick);
        button.onClick.AddListener(OnClick);

        UITheme theme = UITheme.Current;
        if (button.targetGraphic != null) button.targetGraphic.color = theme.iconButtonFill;
        if (icon != null) icon.color = theme.iconButtonGlyph;
        if (ring != null) ring.color = theme.accent;
        isHovered = false;
        isSelected = false;
        RefreshRing();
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
        RefreshRing();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        RefreshRing();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        RefreshRing();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        RefreshRing();
    }

    private void RefreshRing()
    {
        bool show = (isHovered || isSelected) && button != null && button.interactable;
        if (ring != null && ring.gameObject.activeSelf != show) ring.gameObject.SetActive(show);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        onClick?.Invoke();
    }
}
