using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 크레딧 팝업 (와이어프레임 23_Popup_Credits, 12/1). UIManager 오버레이 Canvas 아래 공용 팝업으로 두고, UIManager가 Init()을 호출한다.
/// 여는 쪽은 GameManager.UI.OpenCredits() (설정 창 게임 탭의 Btn_Credits).
/// - 모양: 화면 가운데 880×660 (1920×1080 기준 x 520~1400, y 190~850). 팝업 공통 톤(테두리 · 그림자 · 제목 "크레딧 CREDITS" + 짧은 선 · 닫기 ×)은 Popup_Settings와 같다.
///   설정 창 위에 뜨면 자기 PopupBackdrop이 한 겹 더 덮어 뒤 설정 창이 한 단계 더 어둡게 보인다.
/// - 본문: 옅은 회보라 상자(PopupCard) 안 ScrollView_Credits/Viewport/Content (VerticalLayoutGroup + ContentSizeFitter), 왼쪽 정렬.
///   KAIROS · 개발 줄 → 서체 구역(제목 · 서체 이름 · 넥슨 안내 원문) → 음악 구역(제목 · 곡 이름 줄 · Suno 문구). 문구는 GameConstants.Credits, 조립은 CreditsRules.
///   곡 이름 줄은 열 때마다 곡 목록(GameManager.Songs) 순서로 다시 만든다 (곡이 늘어도 자동). 줄이 칸보다 길면 TMP가 줄을 바꾼다.
///   본문이 상자보다 길 때만 스크롤된다: 마우스 휠은 ScrollRect, ↑↓는 닫기 버튼의 UINavigateStepper(세로)가 ScrollStep씩.
/// - 조작: 열면 닫기 버튼을 선택한다 → Enter(Submit) · 클릭 · ESC(UIManager → OnCancelRequested) 모두 닫기. 닫으면 UIPopup이 이전 선택(설정 창 Btn_Credits)으로 되돌린다.
///   열린 동안은 맨 위 팝업이라 뒤 설정 창의 Tab 키는 동작하지 않는다 (Popup_Settings가 TopPopup을 확인).
/// - 효과음: 닫기 버튼 클릭 · Enter는 버튼의 UIButtonSound, ESC 닫기는 OnCancelRequested가 클릭 소리 (설정 창과 같은 규칙). 열 때 소리는 연 버튼(Btn_Credits)의 클릭 소리.
/// - 색은 UIThemeColor 역할로 칠한다 (씬 · 프리팹에 색을 남기지 않는다).
/// </summary>
public class Popup_Credits : UIPopup
{
    [Header("위")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("영문 제목 (Txt_TitleEn, CREDITS)")]
    [SerializeField] private TMP_Text titleEnText;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text closeText;

    [Header("본문")]
    [Tooltip("본문 스크롤 (ScrollView_Credits). 본문이 상자보다 길 때만 움직인다")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private TMP_Text gameNameText;
    [SerializeField] private TMP_Text developerText;
    [SerializeField] private TMP_Text fontsHeadingText;
    [SerializeField] private TMP_Text fontsHeadingEnText;
    [SerializeField] private TMP_Text fontNamesText;
    [SerializeField] private TMP_Text nexonNoticeText;
    [SerializeField] private TMP_Text musicHeadingText;
    [SerializeField] private TMP_Text musicHeadingEnText;
    [SerializeField] private TMP_Text musicNamesText;
    [SerializeField] private TMP_Text musicSourceText;

    [Header("아래")]
    [Tooltip("키 안내 줄 (ESC 닫기)")]
    [SerializeField] private KeyGuideBar keyGuideBar;
    [Tooltip("패널 (Img_Panel, 880×660)")]
    [SerializeField] private RectTransform panelRect;

    private UINavigateStepper scrollStepper;

    /// <summary>닫기 버튼 (확인용)</summary>
    public Button CloseButton => closeButton;

    /// <summary>패널 (확인용)</summary>
    public RectTransform Panel => panelRect;

    /// <summary>본문 스크롤 (확인용)</summary>
    public ScrollRect Scroll => scrollRect;

    /// <summary>곡 이름 줄 (확인용)</summary>
    public TMP_Text MusicNamesText => musicNamesText;

    /// <summary>넥슨 안내 원문 (확인용)</summary>
    public TMP_Text NexonNoticeText => nexonNoticeText;

    /// <summary>본문이 상자(Viewport)보다 길어 스크롤되면 true</summary>
    public bool IsScrollable =>
        scrollRect != null && scrollRect.content != null && scrollRect.viewport != null &&
        scrollRect.content.rect.height > scrollRect.viewport.rect.height + 0.5f;

    /// <summary>
    /// 고정 문구 · 키 안내 · 닫기 버튼 연결을 하고 닫힌 상태로 둔다.
    /// </summary>
    public void Init()
    {
        InitPopupTone();
        SetText(titleText, GameConstants.Credits.Title);
        SetText(titleEnText, GameConstants.Credits.TitleEn);
        SetText(closeText, GameConstants.Settings.CloseLabel);
        SetText(gameNameText, GameConstants.Credits.GameName);
        SetText(developerText, CreditsRules.BuildPopupDeveloperLine());
        SetText(fontsHeadingText, GameConstants.Credits.FontsHeading);
        SetText(fontsHeadingEnText, GameConstants.Credits.FontsHeadingEn);
        SetText(fontNamesText, CreditsRules.BuildPopupFontLine());
        SetText(nexonNoticeText, GameConstants.Credits.NexonNotice);
        SetText(musicHeadingText, GameConstants.Credits.MusicHeading);
        SetText(musicHeadingEnText, GameConstants.Credits.MusicHeadingEn);
        SetText(musicSourceText, GameConstants.Credits.MusicSource);
        RefreshMusicNames();

        if (keyGuideBar != null)
        {
            keyGuideBar.Init(new List<KeyGuideEntry>
            {
                new KeyGuideEntry(GameConstants.KeyGuide.CreditsClose, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey))
            });
        }
        else Debug.LogWarning("[Popup_Credits] keyGuideBar가 연결되지 않았습니다.", this);

        RemoveListeners();
        closeButton.onClick.AddListener(Close);
        // 선택할 것이 닫기 버튼 하나뿐: ↑↓는 선택을 옮기지 않고 본문 스크롤(UINavigateStepper 세로)로 쓴다
        closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
        if (scrollStepper == null) scrollStepper = closeButton.GetComponent<UINavigateStepper>();
        if (scrollStepper != null) scrollStepper.Stepped += StepScroll;

        HideImmediate();
    }

    /// <summary>
    /// 연다 (UIManager.OpenCredits). 곡 이름 줄을 지금 곡 목록으로 다시 만들고, 본문을 맨 위로 두고, 닫기 버튼을 선택한다 (UIPopup firstSelected).
    /// </summary>
    public void Show()
    {
        if (IsOpen) return;

        RefreshMusicNames();
        Open();
        if (scrollRect != null && scrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
            scrollRect.vertical = IsScrollable;
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        Debug.Log($"[Popup_Credits] 열림: 곡 이름 줄 \"{musicNamesText?.text.Replace("\n", " / ")}\", 스크롤 {(IsScrollable ? "있음" : "없음")}", this);
    }

    /// <summary>ESC = 닫기. 클릭 소리는 여기서 낸다 (닫기 버튼 클릭 · Enter는 버튼의 UIButtonSound가 낸다)</summary>
    public override void OnCancelRequested()
    {
        if (IsOpen && SoundManager.HasInstance) GameManager.Sound.PlayUiClick();
        Close();
    }

    protected override void OnClosed()
    {
        Debug.Log("[Popup_Credits] 닫힘", this);
    }

    private void OnDestroy()
    {
        RemoveListeners();
    }

    /// <summary>곡 이름 줄: 곡 목록 순서의 곡 제목 + 테마곡 (CreditsRules)</summary>
    private void RefreshMusicNames()
    {
        List<string> titles = new List<string>();
        if (SongManager.HasInstance)
        {
            foreach (SongData song in GameManager.Songs.Songs)
                if (song != null) titles.Add(song.Title);
        }
        SetText(musicNamesText, CreditsRules.BuildPopupMusicLines(titles, GameConstants.Credits.PopupSongsPerLine));
    }

    /// <summary>↑↓ 한 번 (닫기 버튼의 UINavigateStepper): 본문이 길 때만 ScrollStep씩 굴린다 (↑ -1 = 위로)</summary>
    private void StepScroll(int direction)
    {
        if (!IsOpen || !IsScrollable) return;

        RectTransform content = scrollRect.content;
        float max = content.rect.height - scrollRect.viewport.rect.height;
        Vector2 position = content.anchoredPosition;
        position.y = Mathf.Clamp(position.y + direction * GameConstants.Credits.ScrollStep, 0f, max);
        scrollRect.StopMovement();
        content.anchoredPosition = position;
    }

    private void SetText(TMP_Text text, string value)
    {
        if (text == null)
        {
            Debug.LogWarning($"[Popup_Credits] 글자 칸이 연결되지 않았습니다: \"{value}\"", this);
            return;
        }
        text.text = value;
    }

    private void RemoveListeners()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (scrollStepper != null) scrollStepper.Stepped -= StepScroll;
    }
}
