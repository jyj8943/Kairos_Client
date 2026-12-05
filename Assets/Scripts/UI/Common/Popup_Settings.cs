using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 어디서든 여는 공용 설정 창 (기획서 3-7 ①). UIManager 오버레이 Canvas 아래에 두고, UIManager가 Init()을 호출한다. 여는 쪽은 GameManager.UI.OpenSettings().
/// - 모양 (11/18 팝업 공통 톤): 화면 가운데 960×540 (탭을 바꿔도 그대로). 위쪽 제목 "설정 SETTINGS" + 짧은 선 → 알약 탭 3개 + Tab 키 표시 → 오른쪽 끝 닫기 ×(44).
///   항목 줄은 높이 84 · 간격 10, 선택하면 왼쪽 포인트색 막대 + 18% 바탕 (UIPopupSelect Row). 아래는 키 안내 줄(KeyGuideBar, 문구는 GameConstants.Settings.HintText와 같다).
///   바뀌지 않는 색(패널·줄 바탕·버튼·글자)은 UIThemeColor 역할로 칠하고, 탭처럼 고를 때 바뀌는 색은 여기서 UIThemePaint로 칠한다.
/// - 사운드 탭: 슬라이더(0~100)를 바꾸는 즉시 SoundManager의 MasterVolume·MusicVolume·SfxVolume(0~1)에 넣는다. 열 때 SoundManager의 지금 값으로 맞춘다.
///   슬라이더 오른쪽 ◀ 값 ▶ 버튼은 마우스 전용으로 VolumeStep(5)씩 바꾼다 (키보드 ←→는 슬라이더 기본 1씩).
/// - 화면 탭: 창 모드·해상도 드롭다운을 바꾸는 즉시 ApplyScreen()으로 Screen.SetResolution을 부른다. 열 때 지금 화면(Screen.width·height·fullScreenMode)으로 맞춘다.
///   창 모드에서는 모니터보다 큰 해상도를 목록에서 뺀다. 에디터 Game 뷰에서는 SetResolution이 적용되지 않아 로그만 남는다 (실제 확인은 빌드).
/// - 게임 탭: 판정 오프셋 줄은 GameManager.Settings.OffsetMs를 읽고 쓴다 (열 때 그 값으로 다시 맞춘다). 인게임은 판이 시작될 때 한 번 읽는다.
///   [오프셋 측정하기](12/5)는 설정 창 위에 오프셋 측정 팝업(Popup_OffsetMeasure, 와이어프레임 27)을 연다. [적용]하면 같은 OffsetMs에 넣고 줄 표시를 바로 바꾼다.
///   인게임(일시정지 메뉴 → 설정)에서 열면 이 버튼만 끈다: 회색 "게임 중 측정 불가" + 설명 "곡 선택 · 타이틀의 설정에서 측정할 수 있어요", ↑↓에서 빠짐
///   (판정 오프셋은 재시작해야 적용돼 판 중간 측정은 의미가 적고, 측정 키 · 박 소리 · 노래 줄임이 인게임 입력 · 효과음 · 노래 상태와 얽혀서). 열 때마다 지금 씬으로 다시 정한다.
///   판정 오프셋 ± 직접 조절은 인게임에서도 그대로다.
///   맨 아래 크레딧 줄(Btn_Credits "크레딧 보기")은 설정 창 위에 크레딧 팝업(Popup_Credits)을 연다 (12/1, 와이어프레임 23_Popup_Credits). ↑↓ 순서: 판정 오프셋 → 오프셋 측정 → 크레딧.
/// - 보여주는 값은 SettingsViewState(임시)에 모아 둔다.
/// - 저장: 닫을 때(닫기 버튼·ESC) GameManager.PlayerData.Save()가 지금 음량·오프셋·화면을 PlayerData.json에 쓴다 (안내 문구의 "자동 저장").
///   불러오기는 PlayerDataManager.Init이 게임 시작 때 SoundManager·SettingsManager·Screen에 적용하고, 이 창은 열 때 그 값을 읽는다.
/// - 닫힐 때 Closed를 알린다 (인게임은 이것을 구독해 오프셋이 바뀌었으면 재시작을 묻는다). 이 창은 누가 열었는지 알지 않는다.
/// - 탭 3개(사운드·게임·화면, 알약 모양): 고른 탭은 포인트색 채움·흰 글자, 나머지는 기본 버튼 톤(흰색 75% + 테두리). 고른 탭의 내용만 보인다. 마지막 탭은 이 실행 동안 기억한다.
/// - 키보드는 EventSystem(UI 맵)의 Navigate·Submit을 그대로 쓴다.
///   ↑↓: 지금 탭 안 항목만 돈다 (마지막에서 ↓ = 첫 항목, 처음에서 ↑ = 마지막 항목). 탭 버튼 · 닫기 버튼으로는 가지 않는다 (12/4). Selectable Navigation을 Explicit으로 연결한다.
///   ←→: 값 조절만. 슬라이더는 기본 동작(값), 오프셋 줄은 UINavigateStepper로 ◀▶와 같게 값을 바꾼다. 탭 줄 · 닫기 버튼에서는 아무 일도 하지 않는다
///   (선택이 옮겨 가지 않아 소리도 없음, 12/4).
///   Tab 키: 다음 탭 (입력 에셋 Settings/NextTab. 열 때 구독하고 닫을 때·OnDestroy에서 끊는다).
///   ESC: UIManager → OnCancelRequested() → 닫기 (닫을 때 자동 저장).
/// - 열 때와 탭을 바꿀 때 선택은 지금 탭의 첫 항목에 둔다. 탭 버튼 · 닫기 버튼은 마우스로만 고른다 (닫기는 ESC도). 바깥(어두운 배경) 클릭으로는 닫히지 않는다.
/// - 일시정지 메뉴 위에서 열면 닫을 때 일시정지 메뉴의 선택으로 돌아간다 (UIPopup이 이전 선택을 되돌린다).
/// - UI 효과음 (11/29): 사용자 동작에만, 한 동작에 한 번.
///   · 선택 이동(항목 사이 ↑↓ · 마우스 올림 · 누름): 각 Selectable의 UIButtonSound (드롭다운 목록 항목 Toggle_Item 포함, 키 이동만).
///   · 닫기 버튼 · 오프셋 측정 버튼 클릭: UIButtonSound의 클릭 소리. ESC로 닫기: OnCancelRequested가 클릭 소리.
///   · 드롭다운 열기: 드롭다운의 UIButtonSound가 클릭 소리. 항목을 골라 값이 바뀌면 OnResolutionChanged · OnWindowModeChanged가 클릭 소리 (같은 값이면 onValueChanged가 오지 않아 소리 없음).
///   · 탭 전환 (탭이 실제로 바뀔 때만 한 번): Tab 키는 ChangeTab이 이동 소리 (첫 항목 선택은 코드라 소리 없음). 클릭은 마우스를 올리거나 누르는 순간 탭 버튼이 선택되며 나는
///     UIButtonSound 이동 소리 하나뿐이다 (ChangeTab은 소리를 내지 않는다, 12/4). 탭 버튼의 UIButtonSound는 클릭 소리를 끈다.
///   · 음량(슬라이더 ←→ · 끌기 · ◀▶): 값 처리 함수가 SoundManager에 음량을 넣은 뒤 PlayUiSliderMove (슬라이더 전용 간격 0.08초) → 바뀐 음량으로 들린다.
///   · 판정 오프셋(◀▶ · 줄에서 ←→): 값이 실제로 바뀔 때만 이동 소리.
///   · 열 때 저장값 표시(SetValueWithoutNotify) · 첫 선택 · 탭 전환 뒤 첫 항목 선택 · 닫힘 뒤 선택 복원 · 창 모드에 따른 해상도 목록 다시 채우기는 소리 없음.
/// </summary>
public class Popup_Settings : UIPopup
{
    [Header("위")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("영문 제목 (Txt_TitleEn, SETTINGS)")]
    [SerializeField] private TMP_Text titleEnText;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text closeText;
    [Tooltip("탭 옆 Tab 키 표시 (Img_TabKey/Txt_TabKey, 입력 에셋 바인딩)")]
    [SerializeField] private TMP_Text tabKeyText;

    [Header("탭")]
    [SerializeField] private Button soundTabButton;
    [SerializeField] private TMP_Text soundTabText;
    [SerializeField] private TMP_Text soundTabEnText;
    [Tooltip("탭 테두리 (Btn_TabSound/Img_Border). 고르지 않은 탭만 보인다")]
    [SerializeField] private Image soundTabBorder;
    [SerializeField] private Button gameTabButton;
    [SerializeField] private TMP_Text gameTabText;
    [SerializeField] private TMP_Text gameTabEnText;
    [SerializeField] private Image gameTabBorder;
    [SerializeField] private Button screenTabButton;
    [SerializeField] private TMP_Text screenTabText;
    [SerializeField] private TMP_Text screenTabEnText;
    [SerializeField] private Image screenTabBorder;
    [Tooltip("탭 내용 (SoundTab · GameTab · ScreenTab, 정렬용 빈 오브젝트)")]
    [SerializeField] private GameObject soundTab;
    [SerializeField] private GameObject gameTab;
    [SerializeField] private GameObject screenTab;

    [Header("사운드 탭")]
    [SerializeField] private TMP_Text masterVolumeLabel;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValueText;
    [SerializeField] private Button masterVolumeDownButton;
    [SerializeField] private Button masterVolumeUpButton;
    [SerializeField] private TMP_Text musicVolumeLabel;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_Text musicVolumeValueText;
    [SerializeField] private Button musicVolumeDownButton;
    [SerializeField] private Button musicVolumeUpButton;
    [SerializeField] private TMP_Text sfxVolumeLabel;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValueText;
    [SerializeField] private Button sfxVolumeDownButton;
    [SerializeField] private Button sfxVolumeUpButton;

    [Header("게임 탭")]
    [SerializeField] private TMP_Text offsetLabel;
    [Tooltip("판정 오프셋 줄 (Btn_Offset). ←→로 값을 바꾸는 선택 대상. + = 노트를 늦게 (소리가 늦게 들리거나 늦게 칠 때), - = 노트를 빠르게")]
    [SerializeField] private Button offsetRow;
    [SerializeField] private Button offsetDownButton;
    [SerializeField] private TMP_Text offsetText;
    [SerializeField] private Button offsetUpButton;
    [SerializeField] private TMP_Text offsetRangeText;
    [SerializeField] private Button measureOffsetButton;
    [SerializeField] private TMP_Text measureOffsetText;
    [Tooltip("오프셋 측정 줄 이름 · 설명 (Img_RowMeasure/Txt_MeasureTitle · Txt_MeasureDescription)")]
    [SerializeField] private TMP_Text measureTitleText;
    [SerializeField] private TMP_Text measureDescriptionText;
    [Tooltip("크레딧 줄 (Img_RowCredits, 오프셋 측정 줄 복제): 이름 · 설명 · Btn_Credits(크레딧 팝업 열기) · 라벨 Txt_Credits")]
    [SerializeField] private TMP_Text creditsTitleText;
    [SerializeField] private TMP_Text creditsDescriptionText;
    [SerializeField] private Button creditsButton;
    [SerializeField] private TMP_Text creditsText;

    [Header("화면 탭")]
    [SerializeField] private TMP_Text resolutionLabel;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Text windowModeLabel;
    [SerializeField] private TMP_Dropdown windowModeDropdown;

    [Header("아래")]
    [Tooltip("키 안내 줄 (↑↓ 항목 · Enter 선택 · ←→ 값 조절 · Tab 탭 전환 · ESC 닫기 (자동 저장))")]
    [SerializeField] private KeyGuideBar keyGuideBar;
    [Tooltip("탭에 따라 크기가 바뀌지 않는지 확인할 패널 (Img_Panel)")]
    [SerializeField] private RectTransform panelRect;

    [Header("입력")]
    [Tooltip("입력 에셋의 Settings/NextTab (Tab 키)")]
    [SerializeField] private InputActionReference nextTabAction;

    /// <summary>보여주는 값 (탭·음량 슬라이더·해상도·창 모드 드롭다운). 저장되는 값은 SoundManager·SettingsManager·Screen에 있다</summary>
    private readonly SettingsViewState state = new SettingsViewState();

    /// <summary>창 모드 드롭다운에 넣은 항목 (드롭다운 번호 = 이 목록의 번호)</summary>
    private readonly List<FullScreenMode> windowModeOptions = new List<FullScreenMode>();

    /// <summary>해상도 드롭다운에 넣은 항목 (드롭다운 번호 = 이 목록의 번호). 창 모드에 따라 다시 만든다</summary>
    private readonly List<Vector2Int> resolutionOptions = new List<Vector2Int>();

    private UINavigateStepper offsetStepper;
    private bool isTabInputEnabled;

    /// <summary>지금 탭 (확인용)</summary>
    public SettingsTab CurrentTab => state.tab;

    /// <summary>보여주는 값 (확인용)</summary>
    public SettingsViewState State => state;

    /// <summary>지금 창 모드 드롭다운 항목 (확인용)</summary>
    public IReadOnlyList<FullScreenMode> WindowModeOptions => windowModeOptions;

    /// <summary>지금 해상도 드롭다운 항목 (확인용)</summary>
    public IReadOnlyList<Vector2Int> ResolutionOptions => resolutionOptions;

    /// <summary>메인 음량 슬라이더 (확인용)</summary>
    public Slider MasterVolumeSlider => masterVolumeSlider;

    /// <summary>음악 음량 슬라이더 (확인용)</summary>
    public Slider MusicVolumeSlider => musicVolumeSlider;

    /// <summary>효과음 음량 슬라이더 (확인용)</summary>
    public Slider SfxVolumeSlider => sfxVolumeSlider;

    /// <summary>해상도 드롭다운 (확인용)</summary>
    public TMP_Dropdown ResolutionDropdown => resolutionDropdown;

    /// <summary>창 모드 드롭다운 (확인용)</summary>
    public TMP_Dropdown WindowModeDropdown => windowModeDropdown;

    /// <summary>패널 (확인용)</summary>
    public RectTransform Panel => panelRect;

    /// <summary>키 안내 줄 (확인용)</summary>
    public KeyGuideBar KeyGuide => keyGuideBar;

    /// <summary>
    /// 문구, 버튼·슬라이더·드롭다운 리스너, 처음 값을 채우고 닫힌 상태로 둔다.
    /// </summary>
    public void Init()
    {
        InitPopupTone();
        titleText.text = GameConstants.Settings.Title;
        if (titleEnText != null) titleEnText.text = GameConstants.Settings.TitleEn;
        if (soundTabEnText != null) soundTabEnText.text = GameConstants.Settings.TabSoundEn;
        if (gameTabEnText != null) gameTabEnText.text = GameConstants.Settings.TabGameEn;
        if (screenTabEnText != null) screenTabEnText.text = GameConstants.Settings.TabScreenEn;
        if (tabKeyText != null)
            tabKeyText.text = KeyGuideBar.GetKeyText(nextTabAction != null ? nextTabAction.action : null, GameConstants.KeyGuide.TabKeyFallback);
        if (measureTitleText != null) measureTitleText.text = GameConstants.Settings.MeasureOffsetRowLabel;
        if (creditsTitleText != null) creditsTitleText.text = GameConstants.Settings.CreditsRowLabel;
        if (creditsDescriptionText != null) creditsDescriptionText.text = GameConstants.Settings.CreditsDescription;
        if (creditsText != null) creditsText.text = GameConstants.Settings.CreditsButtonLabel;
        InitKeyGuide();
        ApplyDropdownTone(resolutionDropdown);
        ApplyDropdownTone(windowModeDropdown);
        closeText.text = GameConstants.Settings.CloseLabel;
        soundTabText.text = GameConstants.Settings.TabSound;
        gameTabText.text = GameConstants.Settings.TabGame;
        screenTabText.text = GameConstants.Settings.TabScreen;
        masterVolumeLabel.text = GameConstants.Settings.MasterVolumeLabel;
        musicVolumeLabel.text = GameConstants.Settings.MusicVolumeLabel;
        sfxVolumeLabel.text = GameConstants.Settings.SfxVolumeLabel;
        offsetLabel.text = GameConstants.Settings.OffsetLabel;
        offsetRangeText.text = GameConstants.Settings.OffsetRangeHint;
        ApplyMeasureOffsetState();
        resolutionLabel.text = GameConstants.Settings.ResolutionLabel;
        windowModeLabel.text = GameConstants.Settings.WindowModeLabel;

        RemoveListeners();
        closeButton.onClick.AddListener(Close);
        soundTabButton.onClick.AddListener(OnClickSoundTab);
        gameTabButton.onClick.AddListener(OnClickGameTab);
        screenTabButton.onClick.AddListener(OnClickScreenTab);

        foreach (Slider slider in new[] { masterVolumeSlider, musicVolumeSlider, sfxVolumeSlider })
        {
            slider.minValue = GameConstants.Settings.MinVolume;
            slider.maxValue = GameConstants.Settings.MaxVolume;
            slider.wholeNumbers = true;
        }
        masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

        offsetDownButton.onClick.AddListener(OnClickOffsetDown);
        offsetUpButton.onClick.AddListener(OnClickOffsetUp);
        measureOffsetButton.onClick.AddListener(OnClickMeasureOffset);
        if (creditsButton != null) creditsButton.onClick.AddListener(OnClickCredits);
        else Debug.LogWarning("[Popup_Settings] creditsButton(Btn_Credits)이 연결되지 않았습니다.", this);
        AddVolumeStepListeners();

        if (offsetStepper == null) offsetStepper = offsetRow.GetComponent<UINavigateStepper>();
        if (offsetStepper != null) offsetStepper.Stepped += StepOffset;

        FillWindowModeDropdown();
        resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        windowModeDropdown.onValueChanged.AddListener(OnWindowModeChanged);

        // 처음 값: 음량은 SoundManager, 해상도·창 모드는 지금 화면, 오프셋 0 · 배속 1.0
        // 저장된 값은 PlayerDataManager.Init이 이미 적용해 두었다
        SyncFromCurrent();
        RefreshAll();

        // 오프셋 줄·음량 줄 안의 ◀▶는 마우스 전용 (키보드는 줄에서 ←→)
        foreach (Button button in new[] { offsetDownButton, offsetUpButton, masterVolumeDownButton, masterVolumeUpButton,
                     musicVolumeDownButton, musicVolumeUpButton, sfxVolumeDownButton, sfxVolumeUpButton })
        {
            if (button != null) button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        // 항목 줄 선택 표시를 지금 선택에 맞춘다 (닫힌 상태라 모두 꺼진다)
        foreach (UIPopupSelect select in GetComponentsInChildren<UIPopupSelect>(true)) select.Sync();

        HideImmediate();
    }

    /// <summary>
    /// 연다 (UIManager.OpenSettings). 마지막으로 연 탭을 보여주고 그 탭의 첫 항목을 선택한다.
    /// </summary>
    public void Show()
    {
        if (IsOpen) return;

        // 열 때마다 지금 음량·화면·오프셋으로 다시 맞춘다 (다른 곳에서 바뀌었을 수 있다)
        SyncFromCurrent();
        // 오프셋 측정은 연 씬에 따라 켜고 끈다 (인게임에서 연 뒤 다른 씬에서 다시 열어도 맞게). ↑↓ 연결(ShowTab)보다 먼저
        isMeasureBlockedHere = Popup_OffsetMeasure.IsBlockedNow;
        ApplyMeasureOffsetState();
        RefreshAll();
        ShowTab(state.tab, false);
        Open();
        SelectFirstItem();
        Debug.Log($"[Popup_Settings] 열림: 탭 {state.tab}", this);
    }

    /// <summary>ESC = 닫기 (닫을 때 자동 저장). 클릭 소리는 여기서 낸다 (닫기 버튼은 버튼의 UIButtonSound가 낸다)</summary>
    public override void OnCancelRequested()
    {
        PlayClickSound();
        Close();
    }

    /// <summary>
    /// 닫히면 알린다 (닫기 버튼·ESC 모두). 팝업 스택에서 빠지고 이전 선택을 되돌린 뒤에 부르므로,
    /// 받는 쪽이 여기서 다른 팝업(확인 팝업)을 열어도 그 팝업의 처음 선택과 닫을 때 돌아갈 선택이 맞다.
    /// </summary>
    public event System.Action Closed;

    /// <summary>
    /// 닫는다. 닫을 때 지금 설정을 PlayerData.json에 저장한다 (GameManager.PlayerData.Save).
    /// UIBase.OnClosed()는 스택에서 빼기 전에 불려 그 안에서 다른 팝업을 열면 선택이 꼬이므로, Closed는 base.Close()가 모두 끝난 뒤에 알린다.
    /// </summary>
    public override void Close()
    {
        if (!IsOpen) return;

        base.Close();
        if (PlayerDataManager.HasInstance) GameManager.PlayerData.Save();
        Closed?.Invoke();
    }

    protected override void OnOpened()
    {
        EnableTabInput();
    }

    protected override void OnClosed()
    {
        DisableTabInput();
        Debug.Log("[Popup_Settings] 닫힘", this);
    }

    private void OnDestroy()
    {
        DisableTabInput();
        RemoveListeners();
    }

    // ───── 탭 ─────

    // 클릭: 마우스를 올리거나 누르는 순간 그 탭 버튼이 선택되며 UIButtonSound가 이동 소리를 이미 냈으므로 탭 전환 소리는 내지 않는다 (한 동작 한 소리)
    private void OnClickSoundTab() => ChangeTab(SettingsTab.Sound, false);
    private void OnClickGameTab() => ChangeTab(SettingsTab.Game, false);
    private void OnClickScreenTab() => ChangeTab(SettingsTab.Screen, false);

    /// <summary>다음 탭으로 (Tab 키). 사운드 → 게임 → 화면 → 사운드. 첫 항목 선택은 코드로 옮겨 소리가 없으므로 여기서 이동 소리를 한 번 낸다</summary>
    public void ShowNextTab()
    {
        ChangeTab((SettingsTab)(((int)state.tab + 1) % 3), true);
    }

    /// <summary>사용자가 탭을 고른다 (클릭 · Tab 키). playSound면 탭이 실제로 바뀔 때 이동 소리를 한 번 낸다 (지금 탭을 다시 누르면 소리 없음)</summary>
    /// <param name="playSound">Tab 키 = true. 클릭 = false (탭 버튼 선택 소리가 그 동작의 소리)</param>
    private void ChangeTab(SettingsTab tab, bool playSound)
    {
        if (playSound && tab != state.tab) PlayMoveSound();
        ShowTab(tab, true);
    }

    /// <summary>값 · 탭이 바뀌었을 때 이동 소리 (열려 있을 때만)</summary>
    private void PlayMoveSound()
    {
        if (IsOpen && SoundManager.HasInstance) GameManager.Sound.PlayUiMove();
    }

    /// <summary>슬라이더 값이 바뀌었을 때 이동 소리 (슬라이더 전용 간격, 열려 있을 때만). 음량을 넣은 뒤 불러 바뀐 음량으로 들린다</summary>
    private void PlaySliderSound()
    {
        if (IsOpen && SoundManager.HasInstance) GameManager.Sound.PlayUiSliderMove();
    }

    /// <summary>드롭다운 값을 골랐을 때 클릭 소리 (열려 있을 때만)</summary>
    private void PlayClickSound()
    {
        if (IsOpen && SoundManager.HasInstance) GameManager.Sound.PlayUiClick();
    }

    /// <summary>
    /// 탭을 바꾼다: 고른 탭 내용만 켜고, 탭 버튼 모양과 ↑↓ 연결을 다시 맞춘다.
    /// </summary>
    /// <param name="selectFirstItem">true면 선택을 지금 탭의 첫 항목에 둔다</param>
    private void ShowTab(SettingsTab tab, bool selectFirstItem)
    {
        state.tab = tab;
        soundTab.SetActive(tab == SettingsTab.Sound);
        gameTab.SetActive(tab == SettingsTab.Game);
        screenTab.SetActive(tab == SettingsTab.Screen);

        ApplyTabStyle(soundTabButton, soundTabBorder, soundTabText, soundTabEnText, tab == SettingsTab.Sound);
        ApplyTabStyle(gameTabButton, gameTabBorder, gameTabText, gameTabEnText, tab == SettingsTab.Game);
        ApplyTabStyle(screenTabButton, screenTabBorder, screenTabText, screenTabEnText, tab == SettingsTab.Screen);
        LinkNavigation();

        if (selectFirstItem) SelectFirstItem();
    }

    /// <summary>탭 모양: 고른 탭 = 포인트색 채움 + 흰 글자, 나머지 = 기본 버튼 톤 (흰색 75% + 테두리 + 기본 글자, 영문은 흐린 글자)</summary>
    private static void ApplyTabStyle(Button button, Image border, TMP_Text text, TMP_Text enText, bool selected)
    {
        UIThemePaint.PopupButton(button.image, border, text, selected ? PopupButtonStyle.Accent : PopupButtonStyle.Normal);
        if (enText != null)
        {
            UITheme theme = UITheme.Current;
            enText.color = selected ? UITheme.WithAlpha(theme.onAccentText, 0.8f) : theme.textMuted;
        }
    }

    /// <summary>키 안내 줄: ↑↓ 항목 · Enter 선택 (해상도 · 창 모드 목록 열기, 버튼 누르기) · ←→ 값 조절 · Tab 탭 전환 · ESC 닫기 (자동 저장). Tab 키 이름은 바인딩에서 읽는다</summary>
    private void InitKeyGuide()
    {
        if (keyGuideBar == null)
        {
            Debug.LogWarning("[Popup_Settings] keyGuideBar가 연결되지 않았습니다.", this);
            return;
        }

        keyGuideBar.Init(new List<KeyGuideEntry>
        {
            new KeyGuideEntry(GameConstants.KeyGuide.SettingsItem, KeyGuideKey.Fixed(GameConstants.KeyGuide.UpDownKeys)),
            new KeyGuideEntry(GameConstants.KeyGuide.SettingsSubmit, KeyGuideKey.Fixed(GameConstants.KeyGuide.EnterKey)),
            new KeyGuideEntry(GameConstants.KeyGuide.SettingsValue, KeyGuideKey.Fixed(GameConstants.KeyGuide.LeftRightKeys)),
            new KeyGuideEntry(GameConstants.KeyGuide.SettingsTab, nextTabAction != null
                ? KeyGuideKey.FromAction(nextTabAction)
                : KeyGuideKey.Fixed(GameConstants.KeyGuide.TabKeyFallback)),
            new KeyGuideEntry(GameConstants.KeyGuide.SettingsClose, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey))
        });
    }

    /// <summary>
    /// 드롭다운 펼친 목록의 항목 색 (팝업 톤): 보통 투명, 마우스·선택 = 포인트색 18% 바탕. 바탕·글자·체크 표시는 UIThemeColor 역할로 칠한다.
    /// </summary>
    private static void ApplyDropdownTone(TMP_Dropdown dropdown)
    {
        if (dropdown == null || dropdown.template == null) return;
        Toggle item = dropdown.template.GetComponentInChildren<Toggle>(true);
        if (item == null) return;

        UITheme theme = UITheme.Current;
        ColorBlock colors = item.colors;
        colors.normalColor = UITheme.WithAlpha(theme.accent, 0f);
        colors.highlightedColor = theme.SelectedBackground;
        colors.selectedColor = theme.SelectedBackground;
        colors.pressedColor = UITheme.WithAlpha(theme.accent, Mathf.Min(1f, theme.selectedAlpha * 2f));
        colors.colorMultiplier = 1f;
        item.colors = colors;
        if (item.targetGraphic != null) item.targetGraphic.color = Color.white;
    }

    // ───── 음량 ◀▶ ─────

    private void AddVolumeStepListeners()
    {
        if (masterVolumeDownButton != null) masterVolumeDownButton.onClick.AddListener(OnClickMasterDown);
        if (masterVolumeUpButton != null) masterVolumeUpButton.onClick.AddListener(OnClickMasterUp);
        if (musicVolumeDownButton != null) musicVolumeDownButton.onClick.AddListener(OnClickMusicDown);
        if (musicVolumeUpButton != null) musicVolumeUpButton.onClick.AddListener(OnClickMusicUp);
        if (sfxVolumeDownButton != null) sfxVolumeDownButton.onClick.AddListener(OnClickSfxDown);
        if (sfxVolumeUpButton != null) sfxVolumeUpButton.onClick.AddListener(OnClickSfxUp);
    }

    private void RemoveVolumeStepListeners()
    {
        if (masterVolumeDownButton != null) masterVolumeDownButton.onClick.RemoveListener(OnClickMasterDown);
        if (masterVolumeUpButton != null) masterVolumeUpButton.onClick.RemoveListener(OnClickMasterUp);
        if (musicVolumeDownButton != null) musicVolumeDownButton.onClick.RemoveListener(OnClickMusicDown);
        if (musicVolumeUpButton != null) musicVolumeUpButton.onClick.RemoveListener(OnClickMusicUp);
        if (sfxVolumeDownButton != null) sfxVolumeDownButton.onClick.RemoveListener(OnClickSfxDown);
        if (sfxVolumeUpButton != null) sfxVolumeUpButton.onClick.RemoveListener(OnClickSfxUp);
    }

    private void OnClickMasterDown() => StepVolume(masterVolumeSlider, -1);
    private void OnClickMasterUp() => StepVolume(masterVolumeSlider, 1);
    private void OnClickMusicDown() => StepVolume(musicVolumeSlider, -1);
    private void OnClickMusicUp() => StepVolume(musicVolumeSlider, 1);
    private void OnClickSfxDown() => StepVolume(sfxVolumeSlider, -1);
    private void OnClickSfxUp() => StepVolume(sfxVolumeSlider, 1);

    /// <summary>음량을 VolumeStep씩 바꾼다 (슬라이더 값을 바꾸면 onValueChanged가 SoundManager에 넣는다)</summary>
    private static void StepVolume(Slider slider, int direction)
    {
        if (slider == null) return;
        slider.value = StepVolumeValue(Mathf.RoundToInt(slider.value), direction);
    }

    /// <summary>음량 ◀▶ 한 번 (순수 함수): VolumeStep씩, 0~100으로 자른다</summary>
    public static int StepVolumeValue(int current, int direction)
    {
        return Mathf.Clamp(current + direction * GameConstants.Settings.VolumeStep, GameConstants.Settings.MinVolume, GameConstants.Settings.MaxVolume);
    }

    /// <summary>지금 탭의 첫 항목을 선택한다 (코드 선택이라 소리 없음)</summary>
    private void SelectFirstItem()
    {
        if (EventSystem.current != null && IsOpen) EventSystem.current.SetSelectedGameObject(GetTabItems(state.tab)[0].gameObject);
    }

    /// <summary>지금 탭 안의 선택 항목 (↑↓ 순서)</summary>
    public List<Selectable> GetTabItems(SettingsTab tab)
    {
        switch (tab)
        {
            case SettingsTab.Sound: return new List<Selectable> { masterVolumeSlider, musicVolumeSlider, sfxVolumeSlider };
            case SettingsTab.Game:
                // 오프셋 측정 버튼은 켜져 있을 때만 (준비 중 · 인게임이면 판정 오프셋 → 크레딧)
                List<Selectable> game = new List<Selectable> { offsetRow };
                if (IsMeasureOffsetEnabled) game.Add(measureOffsetButton);
                if (creditsButton != null) game.Add(creditsButton);
                return game;
            default: return new List<Selectable> { resolutionDropdown, windowModeDropdown };
        }
    }

    /// <summary>
    /// ↑↓ 연결 (12/4): ↑↓는 지금 탭 안 항목만 돈다 (마지막에서 ↓ = 첫 항목, 처음에서 ↑ = 마지막 항목). 탭 버튼 · 닫기 버튼으로는 가지 않는다
    /// (탭 전환은 Tab 키 · 클릭, 닫기는 ESC · 클릭). 마우스로 탭 버튼 · 닫기를 선택한 뒤 ↓는 첫 항목, ↑는 마지막 항목.
    /// ←→는 모두 비워 둔다: 탭 줄 · 닫기에서는 아무 일도 하지 않고, 항목에서는 슬라이더가 값을, 오프셋·배속 줄은 UINavigateStepper가 값을 바꾼다.
    /// </summary>
    private void LinkNavigation()
    {
        List<Selectable> items = GetTabItems(state.tab);
        Selectable first = items[0];
        Selectable last = items[items.Count - 1];

        Navigation outside = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = last, selectOnDown = first };
        soundTabButton.navigation = outside;
        gameTabButton.navigation = outside;
        screenTabButton.navigation = outside;
        closeButton.navigation = outside;

        for (int i = 0; i < items.Count; i++)
        {
            items[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = items[(i - 1 + items.Count) % items.Count],
                selectOnDown = items[(i + 1) % items.Count]
            };
        }
    }

    // ───── 값 ─────

    /// <summary>메인 음량 슬라이더 → SoundManager.MasterVolume (모든 소리에 곱해진다)</summary>
    private void OnMasterVolumeChanged(float value)
    {
        state.masterVolume = Mathf.RoundToInt(value);
        if (SoundManager.HasInstance) GameManager.Sound.MasterVolume = ToVolume01(state.masterVolume);
        RefreshVolumes();
        PlaySliderSound();
    }

    /// <summary>음악 음량 슬라이더 → SoundManager.MusicVolume (노래·BGM)</summary>
    private void OnMusicVolumeChanged(float value)
    {
        state.musicVolume = Mathf.RoundToInt(value);
        if (SoundManager.HasInstance) GameManager.Sound.MusicVolume = ToVolume01(state.musicVolume);
        RefreshVolumes();
        PlaySliderSound();
    }

    /// <summary>효과음 음량 슬라이더 → SoundManager.SfxVolume (키음·효과음)</summary>
    private void OnSfxVolumeChanged(float value)
    {
        state.sfxVolume = Mathf.RoundToInt(value);
        if (SoundManager.HasInstance) GameManager.Sound.SfxVolume = ToVolume01(state.sfxVolume);
        RefreshVolumes();
        PlaySliderSound();
    }

    /// <summary>슬라이더 값(0~100) → SoundManager 음량(0~1)</summary>
    public static float ToVolume01(int sliderValue)
    {
        return Mathf.Clamp01(sliderValue / (float)GameConstants.Settings.MaxVolume);
    }

    /// <summary>SoundManager 음량(0~1) → 슬라이더 값(0~100, 반올림)</summary>
    public static int ToSliderValue(float volume01)
    {
        return Mathf.Clamp(Mathf.RoundToInt(volume01 * GameConstants.Settings.MaxVolume),
            GameConstants.Settings.MinVolume, GameConstants.Settings.MaxVolume);
    }

    private void OnClickOffsetDown() => StepOffset(-1);
    private void OnClickOffsetUp() => StepOffset(1);

    /// <summary>
    /// 판정 오프셋을 5ms씩 바꾼다 (-200 ~ +200). 값은 GameManager.Settings.OffsetMs에 바로 넣는다.
    /// + = 노트를 늦게 (소리가 늦게 들리거나 늦게 칠 때), - = 노트를 빠르게. 인게임에는 다음 판부터 (일시정지 중이면 닫을 때 재시작을 묻는다).
    /// </summary>
    private void StepOffset(int direction)
    {
        if (!SettingsManager.HasInstance) return;

        int before = GameManager.Settings.OffsetMs;
        GameManager.Settings.OffsetMs += direction * GameConstants.Settings.OffsetStepMs;
        RefreshOffset();
        if (GameManager.Settings.OffsetMs != before) PlayMoveSound();
    }

    /// <summary>지금 판정 오프셋 (SettingsManager가 없으면 0)</summary>
    private static int CurrentOffsetMs => SettingsManager.HasInstance ? GameManager.Settings.OffsetMs : 0;

    /// <summary>오프셋 측정 기능이 있으면 true (GameConstants.Settings.MeasureOffsetAvailable 한 곳에서 정한다)</summary>
    public static bool IsMeasureOffsetAvailable => GameConstants.Settings.MeasureOffsetAvailable;

    /// <summary>이번에 연 곳에서 오프셋 측정을 막았으면 true (열 때 Popup_OffsetMeasure.IsBlockedNow로 정한다)</summary>
    private bool isMeasureBlockedHere;

    /// <summary>오프셋 측정 버튼이 켜져 있으면 true: 기능이 있고 인게임에서 연 것이 아닐 때</summary>
    public bool IsMeasureOffsetEnabled => IsMeasureOffsetAvailable && !isMeasureBlockedHere;

    /// <summary>오프셋 측정 줄 설명 (확인용)</summary>
    public TMP_Text MeasureDescriptionText => measureDescriptionText;

    /// <summary>오프셋 측정 버튼 (확인용)</summary>
    public Button MeasureOffsetButton => measureOffsetButton;

    /// <summary>오프셋 측정 버튼 라벨 (확인용)</summary>
    public TMP_Text MeasureOffsetText => measureOffsetText;

    /// <summary>
    /// 오프셋 측정 버튼 · 설명을 기능 유무와 연 곳에 맞춘다 (Init, 열 때마다).
    /// - 켜짐: "오프셋 측정하기", 강조 하늘색 (PopupButtonStyle.Accent), 평소 설명.
    /// - 기능 없음: 끄고 "준비 중". 인게임에서 염: 끄고 "게임 중 측정 불가" + 설명을 "곡 선택 · 타이틀의 설정에서 측정할 수 있어요"로 바꿔 끼움.
    ///   둘 다 꺼진 회색 바탕 + 흐린 글자 (PopupButtonStyle.Disabled, UITheme). ↑↓ 이동에서 빠지고(GetTabItems) 자기 Navigation도 None.
    ///   Button 틴트가 회색을 한 번 더 바꾸지 않게 disabledColor는 흰색(틴트 없음)으로 둔다. 마우스를 올려도 UISelectOnHover가 꺼진 버튼은 선택하지 않아 강조 · 소리가 없다.
    /// </summary>
    private void ApplyMeasureOffsetState()
    {
        bool enabled = IsMeasureOffsetEnabled;
        measureOffsetButton.interactable = enabled;
        measureOffsetText.text = enabled ? GameConstants.Settings.MeasureOffsetLabel
            : !IsMeasureOffsetAvailable ? GameConstants.Settings.MeasureOffsetComingSoonLabel
            : GameConstants.Settings.MeasureOffsetInGameLabel;
        if (measureDescriptionText != null)
            measureDescriptionText.text = IsMeasureOffsetAvailable && isMeasureBlockedHere
                ? GameConstants.Settings.MeasureOffsetInGameDescription : GameConstants.Settings.MeasureOffsetDescription;
        UIThemePaint.PopupButton(measureOffsetButton.image, null, measureOffsetText, enabled ? PopupButtonStyle.Accent : PopupButtonStyle.Disabled);
        if (enabled) return;

        ColorBlock colors = measureOffsetButton.colors;
        colors.disabledColor = Color.white;
        measureOffsetButton.colors = colors;
        measureOffsetButton.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    /// <summary>
    /// 오프셋 측정하기 (Enter · 클릭): 설정 창 위에 오프셋 측정 팝업(Popup_OffsetMeasure)을 연다. [적용]하면 오프셋 줄 표시를 바로 바꾼다 (RefreshOffset).
    /// 클릭 소리는 버튼의 UIButtonSound, 닫으면 선택이 이 버튼으로 돌아온다. 기능이 없거나 인게임이면(버튼 꺼짐) 아무 일도 하지 않는다.
    /// </summary>
    private void OnClickMeasureOffset()
    {
        if (!IsMeasureOffsetEnabled || !measureOffsetButton.interactable) return;
        if (!IsOpen || !UIManager.HasInstance || GameManager.UI.TopPopup != this) return;
        Debug.Log("[Popup_Settings] 오프셋 측정하기", this);
        GameManager.UI.OpenOffsetMeasure(RefreshOffset);
    }

    /// <summary>크레딧 보기 (Enter · 클릭): 설정 창 위에 크레딧 팝업을 연다. 클릭 소리는 버튼의 UIButtonSound, 닫으면 선택이 이 버튼으로 돌아온다</summary>
    private void OnClickCredits()
    {
        if (!IsOpen || !UIManager.HasInstance || GameManager.UI.TopPopup != this) return;
        GameManager.UI.OpenCredits();
    }

    /// <summary>크레딧 보기 버튼 (확인용)</summary>
    public Button CreditsButton => creditsButton;

    /// <summary>해상도 드롭다운 → 고른 해상도를 지금 창 모드로 바로 적용한다</summary>
    private void OnResolutionChanged(int index)
    {
        if (index < 0 || index >= resolutionOptions.Count) return;
        state.resolution = resolutionOptions[index];
        PlayClickSound();
        ApplyScreen();
    }

    /// <summary>
    /// 창 모드 드롭다운 → 그 모드에 맞게 해상도 목록을 다시 만들고(창 모드면 모니터보다 큰 항목 뺌) 바로 적용한다.
    /// 고른 해상도가 새 목록에 없으면 기본값, 그것도 없으면 목록의 가장 큰 항목으로 바꾼다.
    /// </summary>
    private void OnWindowModeChanged(int index)
    {
        if (index < 0 || index >= windowModeOptions.Count) return;
        state.windowMode = windowModeOptions[index];
        PlayClickSound();
        RebuildResolutionOptions(state.windowMode);
        state.resolution = PickResolution(resolutionOptions, state.resolution);
        resolutionDropdown.SetValueWithoutNotify(resolutionOptions.IndexOf(state.resolution));
        ApplyScreen();
    }

    /// <summary>
    /// 고른 해상도·창 모드를 화면에 적용한다 (두 드롭다운이 함께 쓰는 한 곳). 요청 값과 다음 프레임의 실제 값을 로그로 남긴다.
    /// 파일 저장은 이 창을 닫을 때 한다 (그때의 Screen 값을 PlayerData.json에 쓴다).
    /// </summary>
    public void ApplyScreen()
    {
        Vector2Int size = state.resolution;
        FullScreenMode mode = state.windowMode;
        Screen.SetResolution(size.x, size.y, mode);
        Debug.Log($"[Popup_Settings] 화면 적용 요청: {size.x}×{size.y} {mode}", this);

        // 모니터·모드가 바뀌면 주사율이 달라질 수 있어 프레임 설정을 다시 맞춘다
        FrameRateRules.Apply("화면 적용");

        if (isActiveAndEnabled) StartCoroutine(LogScreenNextFrame(size, mode));
    }

    /// <summary>적용 뒤 다음 프레임의 실제 화면 값을 로그로 남긴다</summary>
    private IEnumerator LogScreenNextFrame(Vector2Int size, FullScreenMode mode)
    {
        yield return null;
        Debug.Log($"[Popup_Settings] 화면 적용 결과 (다음 프레임): 요청 {size.x}×{size.y} {mode} → 지금 {Screen.width}×{Screen.height} {Screen.fullScreenMode}", this);
    }

    /// <summary>오프셋 표시: 양수 "+15 ms", 0 "0 ms", 음수 "-15 ms"</summary>
    public static string FormatOffset(int offsetMs)
    {
        if (offsetMs > 0) return string.Format(GameConstants.Settings.OffsetPositiveFormat, offsetMs);
        if (offsetMs < 0) return string.Format(GameConstants.Settings.OffsetNegativeFormat, -offsetMs);
        return GameConstants.Settings.OffsetZeroText;
    }

    private void RefreshAll()
    {
        masterVolumeSlider.SetValueWithoutNotify(state.masterVolume);
        musicVolumeSlider.SetValueWithoutNotify(state.musicVolume);
        sfxVolumeSlider.SetValueWithoutNotify(state.sfxVolume);
        windowModeDropdown.SetValueWithoutNotify(windowModeOptions.IndexOf(state.windowMode));
        resolutionDropdown.SetValueWithoutNotify(resolutionOptions.IndexOf(state.resolution));
        RefreshVolumes();
        RefreshOffset();
    }

    private void RefreshVolumes()
    {
        masterVolumeValueText.SetText("{0}", state.masterVolume);
        musicVolumeValueText.SetText("{0}", state.musicVolume);
        sfxVolumeValueText.SetText("{0}", state.sfxVolume);
    }

    private void RefreshOffset()
    {
        offsetText.text = FormatOffset(CurrentOffsetMs);
    }

    /// <summary>
    /// 지금 값으로 맞춘다: 음량은 SoundManager(0~1 → 0~100 반올림), 창 모드·해상도는 지금 화면.
    /// 창 모드가 목록에 없으면(MaximizedWindow 등) 목록의 첫 항목, 해상도가 목록에 없으면 기본값 → 가장 큰 항목.
    /// </summary>
    private void SyncFromCurrent()
    {
        if (SoundManager.HasInstance)
        {
            state.masterVolume = ToSliderValue(GameManager.Sound.MasterVolume);
            state.musicVolume = ToSliderValue(GameManager.Sound.MusicVolume);
            state.sfxVolume = ToSliderValue(GameManager.Sound.SfxVolume);
        }

        FullScreenMode current = Screen.fullScreenMode;
        state.windowMode = windowModeOptions.Contains(current) ? current : windowModeOptions[0];
        RebuildResolutionOptions(state.windowMode);
        state.resolution = PickResolution(resolutionOptions, new Vector2Int(Screen.width, Screen.height));
    }

    /// <summary>창 모드 드롭다운을 GameConstants.Settings.WindowModes로 채운다 (한 번만)</summary>
    private void FillWindowModeDropdown()
    {
        windowModeOptions.Clear();
        windowModeOptions.AddRange(GameConstants.Settings.WindowModes);
        windowModeDropdown.ClearOptions();
        windowModeDropdown.AddOptions(new List<string>(GameConstants.Settings.WindowModeLabels));
    }

    /// <summary>해상도 목록을 창 모드에 맞게 다시 만들고 드롭다운을 채운다</summary>
    private void RebuildResolutionOptions(FullScreenMode mode)
    {
        resolutionOptions.Clear();
        resolutionOptions.AddRange(BuildResolutionOptions(mode, GetMonitorSize()));

        resolutionDropdown.ClearOptions();
        List<string> labels = new List<string>();
        foreach (Vector2Int size in resolutionOptions)
            labels.Add(string.Format(GameConstants.Settings.ResolutionFormat, size.x, size.y));
        resolutionDropdown.AddOptions(labels);
    }

    /// <summary>
    /// 창 모드에 맞는 해상도 목록. 창 모드(Windowed)면 모니터보다 큰 항목을 뺀다 (모두 빠지면 가장 작은 항목 하나는 남긴다).
    /// </summary>
    public static List<Vector2Int> BuildResolutionOptions(FullScreenMode mode, Vector2Int monitor)
    {
        List<Vector2Int> list = new List<Vector2Int>();
        foreach (Vector2Int size in GameConstants.Settings.Resolutions)
        {
            bool fits = size.x <= monitor.x && size.y <= monitor.y;
            if (mode != FullScreenMode.Windowed || fits) list.Add(size);
        }

        if (list.Count == 0)
        {
            Vector2Int smallest = GameConstants.Settings.Resolutions[0];
            foreach (Vector2Int size in GameConstants.Settings.Resolutions)
            {
                if (size.x * size.y < smallest.x * smallest.y) smallest = size;
            }
            list.Add(smallest);
        }
        return list;
    }

    /// <summary>목록에서 고른다: 원하는 크기가 있으면 그것, 없으면 기본값(DefaultResolution), 그것도 없으면 가장 큰 항목</summary>
    public static Vector2Int PickResolution(List<Vector2Int> options, Vector2Int wanted)
    {
        if (options.Contains(wanted)) return wanted;
        if (options.Contains(GameConstants.Settings.DefaultResolution)) return GameConstants.Settings.DefaultResolution;

        Vector2Int largest = options[0];
        foreach (Vector2Int size in options)
        {
            if (size.x * size.y > largest.x * largest.y) largest = size;
        }
        return largest;
    }

    /// <summary>게임 창이 있는 모니터의 해상도. 못 읽으면 Display.main의 systemWidth·systemHeight</summary>
    public static Vector2Int GetMonitorSize()
    {
        DisplayInfo info = Screen.mainWindowDisplayInfo;
        if (info.width > 0 && info.height > 0) return new Vector2Int(info.width, info.height);
        return new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
    }

    // ───── Tab 키 ─────

    private void EnableTabInput()
    {
        if (isTabInputEnabled || nextTabAction == null) return;
        nextTabAction.action.performed += OnNextTab;
        nextTabAction.action.Enable();
        isTabInputEnabled = true;
    }

    /// <summary>액션은 여러 곳이 같이 쓰므로 Disable하지 않고 구독만 끊는다.</summary>
    private void DisableTabInput()
    {
        if (!isTabInputEnabled) return;
        nextTabAction.action.performed -= OnNextTab;
        isTabInputEnabled = false;
    }

    private void OnNextTab(InputAction.CallbackContext context)
    {
        // 맨 위 팝업일 때만 (위에 확인 팝업이 열리면 받지 않는다). 드롭다운 목록이 열려 있으면 무시한다
        if (!IsOpen || (UIManager.HasInstance && GameManager.UI.TopPopup != this)) return;
        if (resolutionDropdown.IsExpanded || windowModeDropdown.IsExpanded) return;
        ShowNextTab();
    }

    private void RemoveListeners()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (soundTabButton != null) soundTabButton.onClick.RemoveListener(OnClickSoundTab);
        if (gameTabButton != null) gameTabButton.onClick.RemoveListener(OnClickGameTab);
        if (screenTabButton != null) screenTabButton.onClick.RemoveListener(OnClickScreenTab);
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
        if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
        if (offsetDownButton != null) offsetDownButton.onClick.RemoveListener(OnClickOffsetDown);
        if (offsetUpButton != null) offsetUpButton.onClick.RemoveListener(OnClickOffsetUp);
        if (measureOffsetButton != null) measureOffsetButton.onClick.RemoveListener(OnClickMeasureOffset);
        if (creditsButton != null) creditsButton.onClick.RemoveListener(OnClickCredits);
        if (resolutionDropdown != null) resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);
        if (windowModeDropdown != null) windowModeDropdown.onValueChanged.RemoveListener(OnWindowModeChanged);
        if (offsetStepper != null) offsetStepper.Stepped -= StepOffset;
        RemoveVolumeStepListeners();
    }
}
