using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 곡 선택 하단 바 편집 버튼 (12/1, 와이어프레임 24). Canvas_SongSelect/Img_BottomBar/Btn_Edit, 시작 버튼 왼쪽 간격 18 · 폭 188 · 시작 버튼과 같은 높이.
/// - 흰 바탕 + CUSTOM 보라 테두리(Img_Border) · 모서리 10, 안에 [E] 키 칩(Img_EditKey · Txt_EditKey, 키 이름은 바인딩) + "편집"(Txt_Edit) + "EDIT"(Txt_EditEn).
/// - 나만의 채보 탭에서 채보 줄을 골랐을 때만 보인다 (곡 선택이 SetShown으로 정한다).
/// - 클릭은 곡 선택이 넘긴 함수(E 키와 같은 Canvas_SongSelect.EditChosenChart)를 부른다. 새 진입 경로를 만들지 않는다.
/// - 색은 UITheme 한 곳에서 Init 때 칠한다 (씬에 색을 저장하지 않는다).
/// </summary>
[RequireComponent(typeof(Button))]
public class Btn_Edit : MonoBehaviour
{
    [Tooltip("CUSTOM 보라 테두리 (Img_Border)")]
    [SerializeField] private Image border;
    [Tooltip("키 칩 테두리 (Img_EditKey)")]
    [SerializeField] private Image keyCap;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private TMP_Text labelEnText;

    private Button button;
    private Action onClick;

    /// <summary>버튼 (확인용)</summary>
    public Button Button => button;

    /// <summary>키 칩 글자 (확인용)</summary>
    public TMP_Text KeyText => keyText;

    /// <summary>"편집" 글자 (확인용)</summary>
    public TMP_Text LabelText => labelText;

    /// <summary>"EDIT" 글자 (확인용)</summary>
    public TMP_Text LabelEnText => labelEnText;

    private void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        if (button == null) button = GetComponent<Button>();
    }

    /// <summary>글자 · 색을 정하고 클릭 때 부를 함수를 연결한다</summary>
    /// <param name="key">키 칩 글자 (입력 에셋 SongSelect/EditChart 바인딩 이름)</param>
    public void Init(string key, Action onClick)
    {
        CacheComponents();
        this.onClick = onClick;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.RemoveListener(OnClick);
        button.onClick.AddListener(OnClick);

        if (keyText != null) keyText.text = key;
        if (labelText != null) labelText.text = GameConstants.SongSelect.EditLabel;
        if (labelEnText != null) labelEnText.text = GameConstants.SongSelect.EditLabelEn;

        UITheme theme = UITheme.Current;
        Color custom = theme.difficultyCustom;
        if (button.targetGraphic != null) button.targetGraphic.color = theme.editButtonFill;
        if (border != null) border.color = custom;
        if (keyCap != null) keyCap.color = custom;
        if (keyText != null) keyText.color = custom;
        if (labelText != null) labelText.color = theme.textPrimary;
        if (labelEnText != null) labelEnText.color = custom;
    }

    /// <summary>보이거나 숨긴다 (같은 상태면 그대로)</summary>
    public void SetShown(bool shown)
    {
        if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
    }

    /// <summary>누를 수 있는지 (곡 선택을 떠나는 중이면 끈다)</summary>
    public void SetInteractable(bool interactable)
    {
        CacheComponents();
        button.interactable = interactable;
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
