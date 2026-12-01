using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 곡 선택 화면 UI (기획서 3-3 곡 선택 화면 개편 · 「나만의 채보 탭 (11/17, 11/18 개정)」 · 「에디터 진입을 나만의 채보 탭으로 합침 (11/18)」). SongSelectScene이 Init()을 호출한다.
/// - 배경: MenuBackground (바탕색 → 고른 곡의 1920×1080 일러스트를 흐리게·채도 낮춰 → 라벤더빛 덮기). 곡을 바꾸면 크로스페이드, 들어올 때는 바로.
/// - 색: 메뉴 화면 톤 UITheme 한 곳 (기획서 3장 UI 톤 · 라벤더 안개). 고정 그래픽은 UIThemeColor 역할, 바뀌는 색(탭·목록 선택·난이도·랭크)은 UIThemePaint.
/// - 공통(왼쪽, 11/25): 곡 영역(앨범 + 제목 · 아티스트 · BPM · TIME + 배속 줄) → 난이도 줄(높이 30 고정) → 난이도 탭 / 채보 머리(높이 60) + 기록 패널(높이 176).
///   BPM은 고른 채보의 구간을 곡의 방식대로 표기한다 (BpmDisplayRules). 기록 패널은 BEST SCORE · RATE / MAX COMBO "최고 / 최대"(+ FC) · RANK이고,
///   기록이 없으면 칸은 그대로 두고 NOT PLAYED · ― · "― / 최대 콤보" · 점선 빈칸으로 값만 바꾼다. 탭·머리·패널·목록의 고른 줄은 강조 색 하나(난이도 색, 나만의 채보는 CUSTOM 보라)를 같이 쓴다 (ApplyAccent).
///   하단 바: 키 안내 + 시작 버튼(Enter).
/// - 공식 채보 탭(OfficialPanel): 난이도 탭 3개 + 오른쪽 곡 목록(Btn_SongItem). ↑↓ 곡(EventSystem 내비게이션), ←→ 난이도.
/// - 나만의 채보 탭(MyChartPanel): 모든 곡을 묶음으로 보여 준다. 곡 머리 줄(SongGroupHeader, 채보가 없으면 NO CHART) 아래 채보 줄(Btn_MyChartItem),
///   지금 고른 곡 묶음의 끝에만 "+ 새 채보 생성" 줄(Btn_NewChart, 하나를 옮겨 쓴다). 정지점 = [채보 줄들 + 그 곡의 + 줄]을 곡 순서로 이은 목록 (MyChartListNavigator).
///   ↑↓ 정지점 한 칸씩 (EventSystem 이동 이벤트를 줄이 넘겨 준다), ←→ 이전·다음 곡 묶음의 첫 정지점. 왼쪽과 배경은 고른 정지점의 곡을 따른다.
///   + 줄을 고르면 왼쪽 채보 머리 + 기록 패널 자리 전체가 보라 점선 카드 하나(새 채보 생성)가 되고, 시작 버튼은 "새 채보 생성 / NEW".
///   Enter·시작 버튼·+ 줄 클릭 → 새 채보 팝업(Popup_NewChart) → 만들기 → 에디터. 채보 줄에서 E → 그 채보를 에디터로. 에디터 진입은 InGameLauncher.StartEditor (인게임과 같은 진입 함수).
/// - 들어오면 (기획서 2-4 「마지막 선택」 11/18, 탭마다 한 칸): 진입 데이터의 탭으로 시작한다 (없으면 공식). 진입 데이터에 곡이 있으면 그 탭은 그것
///   (나만의 채보 탭은 chartId → 그 채보, 없으면 그 곡의 + 줄), 곡이 없으면(타이틀 플레이 · 에디터) 그 탭의 마지막 선택 칸. 보이지 않는 탭도 자기 칸으로 맞춰 두어
///   Tab으로 바꾸면 그 탭의 마지막 선택이 보인다. 칸이 비었거나 곡·채보가 없으면 공식은 첫 곡, 나만의 채보는 첫 정지점.
///   배속은 진입 데이터에 값이 있을 때만 그 값, 없으면 저장된 마지막 배속 (ResolveStartSpeed).
/// - 곡 미리 듣기 (11/25): 들어오면(OnEnter) 고른 곡을 바로, 곡을 바꾸면 고른 순간 앞 곡을 줄이고 0.3초 뒤에 시작한다 (SongPreviewSelector → SoundManager.PlayPreview). 같은 곡 안에서 난이도 · 탭 · 채보 줄을 바꾸면 이어서 재생하고,
///   팝업이 열려도 계속 재생한다. 떠나기 시작하면(SetLeaving) 0.3초 페이드 아웃, OnExit에서 남아 있으면 바로 멈춘다.
/// - 조작 (기획서 2-6): Tab 탭 전환, 1 / 2 배속(꾹 누르면 KeyRepeat로 계속), Enter 시작(+ 줄이면 새 채보 팝업), E 편집(나만의 채보 탭 채보 줄), ESC 타이틀(UIManager → SongSelectScene.OnBack),
///   F1 설정 창(12/1), Del 채보 삭제(12/1, 나만의 채보 탭 채보 줄).
///   팝업이 열려 있으면 키보드 단축키는 동작하지 않는다 (GameManager.UI.HasOpenPopup). 마우스로 곡·난이도·채보 클릭, 시작 버튼, 휠 스크롤.
///   설정 창이 열려 있어도 미리 듣기는 계속된다 (음악 음량을 바로 들으며 조절).
/// - 버튼 (12/1, 와이어프레임 24): 오른쪽 위 톱니 Btn_Settings(= F1), 시작 버튼 왼쪽 편집 Btn_Edit(= E, 채보 줄일 때만 보임),
///   채보 줄 옆 휴지통 Btn_DeleteChart(= Del, 마우스를 올린 채보 줄 · 없으면 고른 채보 줄 옆, 스크롤을 따라감).
/// - 채보 삭제 (12/1): 확인(GameManager.UI.Confirm, 위험 빨강 · 처음 선택 취소) → 파일 삭제(ChartRepository.TryDeleteCustom) → 기록 · 마지막 선택 정리
///   → 목록 갱신(곡 머리 줄 채보 수 · 위쪽 숫자 · 왼쪽 정보) · 선택(같은 곡 다음 → 이전 → + 줄, MyChartListNavigator.ChartAfterDelete) → 완료 알림(GameManager.UI.Alert).
///   파일을 못 지우면 아무것도 지우지 않고 경고 로그 + 실패 알림.
/// - 키 안내 줄 (12/1): ESC 타이틀 · F1 설정 · Tab 공식 ↔ 나만의 채보 · ↑↓ 곡 / 채보 이동 · ←→ 난이도 / 곡 변경 · Del 삭제(채보 줄일 때만).
///   ↑↓ 이름 칸은 두 문구 중 긴 폭으로 고정해 ←→ 시작 위치가 모든 상태에서 같다. 상태(공식 / 채보 줄 / + 줄)가 바뀔 때만 다시 만든다.
/// - 키보드 선택(EventSystem)은 항상 지금 탭의 고른 항목(곡 / 채보)에 둔다. 마우스로 다른 것을 누르면 다음 프레임에 되돌린다.
/// - UI 효과음 (11/29): 이 화면은 버튼에 UIButtonSound를 붙이지 않고, 상태가 실제로 바뀐 처리 함수 한 곳에서 낸다 (한 동작 한 소리).
///   이동(PlayMoveSound): 탭 전환(키 · 탭 클릭) · 난이도 전환(←→ · 난이도 탭 클릭) · 곡 고르기(↑↓ · 클릭, OnSongChosen) · 정지점 고르기(↑↓ · ←→ 곡 묶음 · 클릭, ChooseStop) · 배속 값 변경.
///   클릭(PlayClickSound): 시작 · 새 채보 팝업 열기 · E 편집 · ESC 타이틀이 실제로 시작됐을 때만 (막혀서 아무 일도 없으면 소리 없음).
///   코드가 바꾼 선택(들어올 때 마지막 선택 · 탭 전환 뒤 목록 재구성 · 팝업 닫힘 뒤 되돌리기)은 고른 칸이 그대로라 처리 함수가 일찍 끝나 소리가 나지 않고,
///   탭 전환 안(ShowTab)은 isMoveSoundSuppressed로 한 번 더 막는다. 입력을 받기 전(OnEnter 전) · 로딩 중 · 팝업이 열린 동안은 이동 소리를 내지 않는다.
///   + 줄 클릭은 팝업을 열며 + 줄로 옮기므로(OpenNewChartPopup) 그 옮김의 이동 소리는 빼고 클릭 소리 하나만 낸다.
/// </summary>
public class Canvas_SongSelect : UIBase
{
    private const string LogPrefix = "[Canvas_SongSelect]";

    [Header("배경 (Prefabs/Common/MenuBackground: 바탕색 + 흐린 곡 일러스트 + 라벤더빛 덮기)")]
    [SerializeField] private MenuBackground menuBackground;

    [Header("화면 이름")]
    [SerializeField] private TMP_Text screenNameText;

    [Header("탭")]
    [SerializeField] private Button officialTabButton;
    [SerializeField] private TMP_Text officialTabText;
    [SerializeField] private TMP_Text officialTabEnText;
    [SerializeField] private Button myChartTabButton;
    [SerializeField] private TMP_Text myChartTabText;
    [SerializeField] private TMP_Text myChartTabEnText;
    [Tooltip("탭 옆 Tab 키 글자 (바인딩에서 읽는다)")]
    [SerializeField] private TMP_Text tabKeyText;
    [SerializeField] private GameObject officialPanel;
    [SerializeField] private GameObject myChartPanel;

    [Header("곡 정보")]
    [SerializeField] private Image coverImage;
    [SerializeField] private TMP_Text songTitleText;
    [SerializeField] private TMP_Text artistText;
    [SerializeField] private TMP_Text bpmLabelText;
    [SerializeField] private TMP_Text bpmText;
    [SerializeField] private TMP_Text timeLabelText;
    [SerializeField] private TMP_Text timeText;

    [Header("난이도 줄 (높이 30 고정, 나만의 채보 탭은 ←→ 숨김)")]
    [SerializeField] private TMP_Text difficultyHeaderText;
    [Tooltip("←→ 키 묶음 (DifficultyKeys)")]
    [SerializeField] private GameObject difficultyKeys;

    [Header("공식 채보 탭")]
    [Tooltip("EASY · NORMAL · HARD 순서 (GameConstants.Chart.Difficulties와 같은 순서)")]
    [SerializeField] private Btn_Difficulty[] difficultyButtons;
    [SerializeField] private TMP_Text officialEmptyText;
    [SerializeField] private Btn_SongItem songItemPrefab;
    [Tooltip("ScrollView_SongList")]
    [SerializeField] private ScrollRect songListScrollRect;
    [Tooltip("ScrollView_SongList/Viewport/Content")]
    [SerializeField] private RectTransform songListContent;
    [Tooltip("곡 목록 위쪽 숫자 (01 / 08)")]
    [SerializeField] private TMP_Text songCountText;
    [Tooltip("곡 목록 위 열 이름 (EASY · NORMAL · HARD, GameConstants.Chart.Difficulties와 같은 순서)")]
    [SerializeField] private TMP_Text[] columnNameTexts;

    [Header("나만의 채보 탭")]
    [Tooltip("채보 머리 한 줄 (MyChartHeader: CUSTOM · 채보 이름 · 마지막 수정 · 큰 레벨 숫자)")]
    [SerializeField] private GameObject myChartHeader;
    [Tooltip("CUSTOM 보라 칠 (Img_HeaderTint) · 위 3px 줄 (Img_TopLine)")]
    [SerializeField] private Image myChartHeaderTint;
    [SerializeField] private Image myChartTopLine;
    [Tooltip("채보 이름 칸 (TitleViewport). 긴 이름은 흐른다")]
    [SerializeField] private UIMarqueeText myChartNameMarquee;
    [SerializeField] private TMP_Text myChartModifiedText;
    [SerializeField] private TMP_Text myChartLevelText;
    [SerializeField] private TMP_Text myChartLevelLabelText;
    [Tooltip("+ 줄을 골랐을 때 채보 머리 + 기록 패널 자리에 보이는 보라 점선 카드 (Img_NewChartCard)")]
    [SerializeField] private Image newChartCard;
    [SerializeField] private Image newChartCardDash;
    [SerializeField] private Image newChartCardPlus;
    [SerializeField] private TMP_Text newChartCardPlusText;
    [SerializeField] private TMP_Text newChartCardTitleText;
    [SerializeField] private TMP_Text newChartCardKeyText;
    [SerializeField] private TMP_Text newChartCardHintText;
    [Tooltip("\"+ 새 채보 생성\" 줄 프리팹 (Prefabs/SongSelect/Btn_NewChart). 하나를 만들어 지금 고른 곡 묶음 끝으로 옮겨 쓴다")]
    [SerializeField] private Btn_NewChart newChartRowPrefab;
    [Tooltip("새 채보 팝업 (Canvas_SongSelect/Popup_NewChart)")]
    [SerializeField] private Popup_NewChart newChartPopup;
    [SerializeField] private Btn_MyChartItem myChartItemPrefab;
    [SerializeField] private SongGroupHeader songGroupHeaderPrefab;
    [Tooltip("ScrollView_MyChart")]
    [SerializeField] private ScrollRect myChartScrollRect;
    [Tooltip("ScrollView_MyChart/Viewport/Content")]
    [SerializeField] private RectTransform myChartContent;
    [Tooltip("목록 위쪽 숫자 (곡 02 / 08 · 채보 5)")]
    [SerializeField] private TMP_Text myChartCountText;

    [Header("기록 패널 (기록이 없으면 칸은 그대로 두고 값만 바꾼다)")]
    [Tooltip("기록 패널 (RecordPanel). + 줄을 고르면 숨긴다")]
    [SerializeField] private GameObject recordPanel;
    [Tooltip("난이도 색 칠 (Img_RecordTint)")]
    [SerializeField] private Image recordTint;
    [SerializeField] private TMP_Text bestScoreLabelText;
    [SerializeField] private TMP_Text rateLabelText;
    [SerializeField] private TMP_Text comboLabelText;
    [SerializeField] private TMP_Text rankLabelText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text rateText;
    [SerializeField] private TMP_Text comboText;
    [Tooltip("랭크 칸 (최대 116×84, 세로 구분선 오른쪽). 기록이 없으면 Img_RankEmpty")]
    [SerializeField] private Img_Rank recordRank;
    [Tooltip("MAX COMBO 글자 옆 FC 이미지 (폭 30)")]
    [SerializeField] private Img_FullCombo recordFullCombo;

    [Header("배속 줄 (곡 정보 칸 맨 아래)")]
    [SerializeField] private TMP_Text speedLabelText;
    [SerializeField] private TMP_Text speedLabelKoText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text speedDownKeyText;
    [SerializeField] private TMP_Text speedUpKeyText;

    [Header("하단 바")]
    [Tooltip("화면 아래쪽 키 안내 줄 (KeyGuideBar 프리팹)")]
    [SerializeField] private KeyGuideBar keyGuideBar;
    [SerializeField] private Button startButton;
    [Tooltip("시작 버튼 안 Enter 키 글자 (바인딩에서 읽는다)")]
    [SerializeField] private TMP_Text startKeyText;
    [Tooltip("시작 버튼 이름 (시작 / + 줄이면 새 채보 생성)과 영문 (START / NEW). 폭은 글자에 맞춰 넓어진다")]
    [SerializeField] private TMP_Text startLabelText;
    [SerializeField] private TMP_Text startLabelEnText;
    [SerializeField] private UISelectionKeeper selectionKeeper;

    [Header("입력 (입력 에셋의 SongSelect 맵. ESC는 UIManager)")]
    [SerializeField] private InputActionReference prevChartAction;
    [SerializeField] private InputActionReference nextChartAction;
    [SerializeField] private InputActionReference switchTabAction;
    [SerializeField] private InputActionReference speedUpAction;
    [SerializeField] private InputActionReference speedDownAction;
    [SerializeField] private InputActionReference startAction;
    [Tooltip("SongSelect/EditChart (E): 나만의 채보 탭 채보 줄을 에디터로")]
    [SerializeField] private InputActionReference editChartAction;
    [Tooltip("SongSelect/OpenSettings (F1): 설정 창")]
    [SerializeField] private InputActionReference openSettingsAction;
    [Tooltip("SongSelect/DeleteChart (Delete): 나만의 채보 탭 채보 줄 삭제")]
    [SerializeField] private InputActionReference deleteChartAction;

    [Header("설정 · 편집 · 삭제 버튼 (12/1)")]
    [Tooltip("오른쪽 위 톱니 (Btn_Settings) = F1")]
    [SerializeField] private Btn_Settings settingsButton;
    [Tooltip("하단 바 시작 버튼 왼쪽 (Img_BottomBar/Btn_Edit) = E")]
    [SerializeField] private Btn_Edit editButton;
    [Tooltip("채보 줄 옆 휴지통 (MyChartPanel/Btn_DeleteChart) = Del")]
    [SerializeField] private Btn_DeleteChart deleteChartButton;

    private readonly List<Btn_SongItem> songItems = new List<Btn_SongItem>();
    private readonly Dictionary<string, SongData> songsById = new Dictionary<string, SongData>();

    /// <summary>나만의 채보 목록: 채보 줄 (목록 전체 순서) · 곡 묶음마다 머리 줄 · 곡 · 채보 줄 · 채보 ID</summary>
    private readonly List<Btn_MyChartItem> myChartRows = new List<Btn_MyChartItem>();
    private readonly List<SongGroupHeader> songGroupHeaders = new List<SongGroupHeader>();
    private readonly List<SongData> groupSongs = new List<SongData>();
    private readonly List<List<Btn_MyChartItem>> groupRows = new List<List<Btn_MyChartItem>>();
    private readonly List<IReadOnlyList<string>> groupChartIds = new List<IReadOnlyList<string>>();
    private readonly List<string> groupSongIds = new List<string>();
    private MyChartListNavigator myChartNavigator = new MyChartListNavigator(null);
    private Btn_NewChart newChartRow;

    /// <summary>채보 머리 줄 가로 간격 (px): 좌우 여백 · LEVEL과 숫자 · 숫자와 마지막 수정 · 마지막 수정과 이름</summary>
    private const float MyChartHeaderPadding = 22f;
    private const float MyChartLevelGap = 10f;
    private const float MyChartModifiedGap = 16f;
    private const float MyChartNameGap = 24f;

    private readonly Vector3[] worldCorners = new Vector3[4];

    private Btn_SongItem chosenItem;
    private ChartType currentTab = ChartType.Official;
    private Btn_Difficulty chosenDifficulty;

    /// <summary>나만의 채보 탭에서 고른 정지점 (MyChartListNavigator 순번, 없으면 -1)</summary>
    private int chosenStop = -1;

    /// <summary>배속 × GameConstants.Play.ScrollMultiplierScale (0.1 단위 오차 없이 계산)</summary>
    private int speedSteps;

    private bool isInputEnabled;
    private bool isLeaving;

    /// <summary>키 안내 줄 상태: 공식 / 나만의 채보 채보 줄 / 나만의 채보 + 줄 · 채보 없음 (같은 상태면 다시 만들지 않는다)</summary>
    private enum KeyGuideState { None, Official, CustomChart, CustomOther }
    private KeyGuideState keyGuideState = KeyGuideState.None;

    /// <summary>마우스를 올린 채보 줄 (없으면 null)</summary>
    private Btn_MyChartItem hoveredRow;

    /// <summary>휴지통 버튼이 지금 붙어 있는 채보 줄 (숨김이면 null)</summary>
    private Btn_MyChartItem deleteTargetRow;

    /// <summary>미리 듣기 시작 시점 (0.3초 지연 · 들어가기 전에는 기억만)</summary>
    private readonly SongPreviewSelector previewSelector = new SongPreviewSelector();

    // 배속 키 반복 (인게임과 같은 값: 누른 순간 한 번, 0.4초 뒤부터 0.08초마다)
    private readonly KeyRepeat speedDownRepeat = new KeyRepeat(GameConstants.Play.SpeedKeyRepeatDelaySeconds, GameConstants.Play.SpeedKeyRepeatIntervalSeconds);
    private readonly KeyRepeat speedUpRepeat = new KeyRepeat(GameConstants.Play.SpeedKeyRepeatDelaySeconds, GameConstants.Play.SpeedKeyRepeatIntervalSeconds);

    /// <summary>지금 보이는 탭</summary>
    public ChartType CurrentTab => currentTab;

    /// <summary>지금 탭의 곡 (공식: 고른 곡, 나만의 채보: 고른 정지점이 속한 곡). 없으면 null</summary>
    public SongData CurrentSong => currentTab == ChartType.Official
        ? (chosenItem != null ? chosenItem.Song : null)
        : ChosenGroupSong;

    /// <summary>지금 탭의 곡 ID (없으면 null)</summary>
    public string ChosenSongId => CurrentSong != null ? CurrentSong.SongId : null;

    /// <summary>지금 탭에서 고른 채보 (없으면 null)</summary>
    public ChartData ChosenChart => currentTab == ChartType.Official
        ? (chosenDifficulty != null ? chosenDifficulty.Chart : null)
        : ChosenMyChart;

    /// <summary>지금 배속</summary>
    public float ScrollMultiplier => ScrollSpeedRules.FromSteps(speedSteps);

    /// <summary>키 안내 줄 (확인용)</summary>
    public KeyGuideBar KeyGuide => keyGuideBar;

    /// <summary>배경 블러 (확인용)</summary>
    public UIBlurBackground BlurBackground => menuBackground != null ? menuBackground.Blur : null;

    /// <summary>나만의 채보 목록 채보 줄 (목록 전체 순서, 확인용)</summary>
    public IReadOnlyList<Btn_MyChartItem> MyChartRows => myChartRows;

    /// <summary>나만의 채보 목록 곡 머리 줄 (곡 순서, 확인용)</summary>
    public IReadOnlyList<SongGroupHeader> SongGroupHeaders => songGroupHeaders;

    /// <summary>"+ 새 채보 생성" 줄 (확인용)</summary>
    public Btn_NewChart NewChartRow => newChartRow;

    /// <summary>새 채보 팝업 (확인용)</summary>
    public Popup_NewChart NewChartPopup => newChartPopup;

    /// <summary>나만의 채보 탭 정지점 이동 규칙 (확인용)</summary>
    public MyChartListNavigator MyChartNavigator => myChartNavigator;

    /// <summary>나만의 채보 탭에서 고른 정지점 (확인용)</summary>
    public MyChartStop ChosenStop => myChartNavigator.Get(chosenStop);

    /// <summary>나만의 채보 탭에서 + 줄을 골랐으면 true</summary>
    public bool IsNewChartRowChosen => currentTab == ChartType.Custom && myChartNavigator.Get(chosenStop).IsAddRow;

    /// <summary>위쪽 숫자 글자 (나만의 채보 탭, 확인용)</summary>
    public TMP_Text MyChartCountText => myChartCountText;

    /// <summary>기록 패널이 보이면 true (확인용)</summary>
    public bool IsRecordPanelShown => recordPanel != null && recordPanel.activeSelf;

    /// <summary>난이도 줄 라벨 · ←→ 키가 보이면 true (확인용)</summary>
    public string DifficultyHeader => difficultyHeaderText != null ? difficultyHeaderText.text : null;
    public bool IsDifficultyKeysShown => difficultyKeys != null && difficultyKeys.activeSelf;

    /// <summary>BPM · TIME · MAX COMBO 글자 (확인용)</summary>
    public string BpmText => bpmText != null ? bpmText.text : null;
    public string TimeText => timeText != null ? timeText.text : null;
    public string ComboText => comboText != null ? comboText.text : null;
    public string ScoreText => bestScoreText != null ? bestScoreText.text : null;

    /// <summary>기록 패널 난이도 색 칠 (확인용)</summary>
    public Color RecordTintColor => recordTint != null ? recordTint.color : Color.clear;

    /// <summary>채보 머리 칠 · 위 줄 · 레벨 숫자 색 (확인용)</summary>
    public Color MyChartHeaderTintColor => myChartHeaderTint.color;
    public Color MyChartTopLineColor => myChartTopLine.color;
    public Color MyChartLevelColor => myChartLevelText.color;

    /// <summary>난이도 탭 (확인용)</summary>
    public IReadOnlyList<Btn_Difficulty> DifficultyButtons => difficultyButtons;

    /// <summary>새 채보 생성 카드 칠 (확인용)</summary>
    public Color NewChartCardColor => newChartCard.color;

    /// <summary>시작 버튼 이름 (확인용)</summary>
    public string StartLabel => startLabelText != null ? startLabelText.text : null;

    /// <summary>점선 새 채보 카드가 보이면 true (확인용)</summary>
    public bool IsNewChartCardShown => newChartCard != null && newChartCard.gameObject.activeSelf;

    /// <summary>곡 목록 항목 (확인용)</summary>
    public IReadOnlyList<Btn_SongItem> SongItems => songItems;

    /// <summary>나만의 채보 탭에서 고른 채보 (+ 줄이거나 없으면 null)</summary>
    private ChartData ChosenMyChart
    {
        get
        {
            MyChartStop stop = myChartNavigator.Get(chosenStop);
            return stop.Kind == MyChartStopKind.Chart && stop.ChartIndex >= 0 && stop.ChartIndex < myChartRows.Count ? myChartRows[stop.ChartIndex].Chart : null;
        }
    }

    /// <summary>나만의 채보 탭에서 고른 정지점의 곡 (없으면 null)</summary>
    private SongData ChosenGroupSong
    {
        get
        {
            int group = myChartNavigator.Get(chosenStop).Group;
            return group >= 0 && group < groupSongs.Count ? groupSongs[group] : null;
        }
    }

    /// <summary>
    /// 곡 목록·채보 목록을 만들고 버튼 리스너를 연결한 뒤, 처음 상태(탭·곡·채보·배속)로 시작한다.
    /// </summary>
    /// <param name="entry">곡 선택으로 돌아온 경우의 선택 상태. null이면 PlayerData의 마지막 선택(없으면 공식 첫 곡)·저장된 마지막 배속</param>
    public void Init(IReadOnlyList<SongData> songs, SongSelectEntryData entry)
    {
        isLeaving = false;
        previewSelector.Reset();
        keyGuideState = KeyGuideState.None;
        hoveredRow = null;
        deleteTargetRow = null;

        // 메뉴 화면 톤 (UITheme): 고정 그래픽(UIThemeColor)과 배경을 먼저 칠한다. 선택에 따라 바뀌는 색은 각 표시 함수가 칠한다
        UIThemeColor.ApplyAll(gameObject);
        if (menuBackground != null) menuBackground.Init();
        InitStaticTexts();
        InitDifficultyButtons();
        CreateSongItems(songs);
        ConnectSongNavigation();
        CreateMyChartList();
        AddButtonListeners();
        InitActionButtons();
        if (keyGuideBar == null) Debug.LogWarning($"{LogPrefix} keyGuideBar가 연결되지 않았습니다.", this);

        // 배속: 인게임·결과에서 돌아오면 넘겨받은 배속, 값이 없으면(타이틀·에디터에서 들어옴) PlayerData.json에 저장된 마지막 배속 (없으면 1.0)
        float savedSpeed = PlayerDataManager.HasInstance ? GameManager.PlayerData.LastScrollMultiplier : GameConstants.Play.DefaultScrollMultiplier;
        speedSteps = ScrollSpeedRules.ToSteps(ResolveStartSpeed(entry, savedSpeed));
        SetSpeedText(ScrollMultiplier);

        // 탭마다 처음 고를 줄 (기획서 2-4 「마지막 선택」 11/18): 진입 데이터에 곡이 있으면 그 탭은 그것, 아니면 그 탭의 마지막 선택 칸.
        // 보이지 않는 탭도 자기 칸으로 맞춰 두어, Tab으로 바꾸면 그 탭의 마지막 선택이 보인다 (같은 화면 안에서 옮긴 위치는 그대로 남는다)
        currentTab = entry != null ? entry.chartType : ChartType.Official;
        bool entryHasSong = entry != null && !string.IsNullOrEmpty(entry.songId);
        LastSelectionSaveData last = PlayerDataManager.HasInstance ? GameManager.PlayerData.LastSelection : null;
        List<string> songIds = new List<string>();
        foreach (Btn_SongItem item in songItems) songIds.Add(item.Song.SongId);

        // 공식 탭: 곡 · 난이도 (없으면 첫 곡의 가장 낮은 난이도)
        StartSelection official = entryHasSong && entry.chartType == ChartType.Official
            ? new StartSelection(entry.songId, entry.chartId, ChartType.Official, false)
            : PlayerDataRules.ResolveOfficialStart(last, songIds, ChartExists);
        Btn_SongItem firstItem = songItems.Find(item => item.Song.SongId == official.SongId) ?? (songItems.Count > 0 ? songItems[0] : null);
        if (firstItem != null) ChooseSongItem(firstItem, official.ChartId);

        // 나만의 채보 탭: 채보 줄 · 그 곡의 + 줄(채보 ID 없음) · 첫 정지점(칸이 비었거나 없는 곡·채보)
        TabSelectionSaveData custom = entryHasSong && entry.chartType == ChartType.Custom
            ? new TabSelectionSaveData { songId = entry.songId, chartId = entry.chartId ?? string.Empty }
            : PlayerDataRules.ResolveTab(last != null ? last.Get(ChartType.Custom) : null, ChartType.Custom, songIds, ChartExists);
        SetChosenStop(myChartNavigator.ResolveEntryStop(groupSongIds, groupChartIds, custom.songId, custom.chartId), false);

        ShowTab(currentTab, true);
        LogState(entryHasSong ? "시작 (진입 데이터)" : "시작 (탭 마지막 선택)");
    }

    /// <summary>
    /// 시작 배속 (순수 함수): 진입 데이터에 배속 값이 있으면(0보다 큼) 그 값, 없으면(진입 데이터 없음 · 에디터·타이틀에서 들어옴) 저장된 마지막 배속.
    /// </summary>
    public static float ResolveStartSpeed(SongSelectEntryData entry, float savedSpeed)
    {
        return entry != null && entry.scrollMultiplier > SongSelectEntryData.NoScrollMultiplier ? entry.scrollMultiplier : savedSpeed;
    }

    /// <summary>시작 선택 확인용: 그 곡의 채보가 지금 있는지 (공식: Resources, 나만의 채보: 목록에 읽힌 파일)</summary>
    private bool ChartExists(string songId, string chartId, ChartType type)
    {
        if (type == ChartType.Custom) return myChartRows.Exists(row => row.Chart.songId == songId && row.Chart.chartId == chartId);
        return ChartRepository.GetCharts(songId, ChartType.Official).Exists(chart => chart.chartId == chartId);
    }

    /// <summary>화면 고정 글자 (상수에서): 화면 이름 간격, 탭 이름, 빈 상태 문구, 키 글자</summary>
    private void InitStaticTexts()
    {
        if (screenNameText != null)
        {
            screenNameText.text = GameConstants.SongSelect.ScreenName;
            screenNameText.characterSpacing = GameConstants.SongSelect.ScreenNameCharacterSpacing;
        }
        officialTabText.text = GameConstants.SongSelect.TabOfficial;
        myChartTabText.text = GameConstants.SongSelect.TabMyChart;
        if (officialTabEnText != null) officialTabEnText.text = GameConstants.SongSelect.TabOfficialEn;
        if (myChartTabEnText != null) myChartTabEnText.text = GameConstants.SongSelect.TabMyChartEn;
        officialEmptyText.text = GameConstants.SongSelect.OfficialEmpty;
        bpmLabelText.text = GameConstants.SongSelect.BpmLabel;
        timeLabelText.text = GameConstants.SongSelect.TimeLabel;
        speedLabelText.text = GameConstants.SongSelect.SpeedLabel;
        speedLabelKoText.text = GameConstants.SongSelect.SpeedLabelKo;
        bestScoreLabelText.text = GameConstants.SongSelect.BestScoreLabel;
        rateLabelText.text = GameConstants.SongSelect.RateLabel;
        comboLabelText.text = GameConstants.SongSelect.ComboLabel;
        rankLabelText.text = GameConstants.SongSelect.RankLabel;
        myChartLevelLabelText.text = GameConstants.SongSelect.LevelLabel;

        // 새 채보 생성 카드는 항상 CUSTOM 보라 (채보 머리 · 기록 패널 · 목록 줄은 ApplyAccent)
        UITheme theme = UITheme.Current;
        newChartCard.color = UITheme.WithAlpha(theme.difficultyCustom, theme.newChartCardFillAlpha);
        newChartCardDash.color = theme.difficultyCustom;
        newChartCardPlus.color = theme.difficultyCustom;
        newChartCardPlusText.text = GameConstants.SongSelect.NewChartRowPlus;
        newChartCardPlusText.color = theme.onDifficultyText;
        newChartCardTitleText.text = GameConstants.SongSelect.NewChartCardTitle;
        newChartCardHintText.text = GameConstants.SongSelect.NewChartCardHint;
        newChartCardKeyText.text = KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(startAction, GameConstants.KeyGuide.EnterKey));

        // 곡 목록 열 이름 (난이도 색)
        for (int i = 0; i < columnNameTexts.Length && i < GameConstants.Chart.Difficulties.Length; i++)
        {
            columnNameTexts[i].text = GameConstants.Chart.Difficulties[i];
            columnNameTexts[i].color = theme.GetDifficulty(GameConstants.Chart.Difficulties[i]);
        }

        if (tabKeyText != null) tabKeyText.text = KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(switchTabAction));
        if (speedDownKeyText != null) speedDownKeyText.text = KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(speedDownAction));
        if (speedUpKeyText != null) speedUpKeyText.text = KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(speedUpAction));
        if (startKeyText != null) startKeyText.text = KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(startAction, GameConstants.KeyGuide.EnterKey));
    }

    /// <summary>톱니 · 편집 · 휴지통 버튼에 함수를 연결하고 색을 칠한다 (12/1). 편집 · 휴지통은 고른 줄에 따라 RefreshChosenChart · LateUpdate가 보인다</summary>
    private void InitActionButtons()
    {
        if (settingsButton != null) settingsButton.Init(OnClickSettings);
        else Debug.LogWarning($"{LogPrefix} settingsButton이 연결되지 않았습니다.", this);
        if (editButton != null) editButton.Init(KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(editChartAction, GameConstants.KeyGuide.EditKeyFallback)), OnClickEdit);
        else Debug.LogWarning($"{LogPrefix} editButton이 연결되지 않았습니다.", this);
        if (deleteChartButton != null) deleteChartButton.Init(OnClickDeleteChart);
        else Debug.LogWarning($"{LogPrefix} deleteChartButton이 연결되지 않았습니다.", this);
    }

    /// <summary>지금 키 안내 줄 상태: 공식 / 나만의 채보 채보 줄 / 나만의 채보 + 줄 · 채보 없음</summary>
    private KeyGuideState CurrentKeyGuideState
    {
        get
        {
            if (currentTab == ChartType.Official) return KeyGuideState.Official;
            return ChosenMyChart != null ? KeyGuideState.CustomChart : KeyGuideState.CustomOther;
        }
    }

    /// <summary>
    /// 키 안내 줄 항목 (기획서 2-6 · 와이어프레임 24, 12/1): 공통 ESC 타이틀 · F1 설정 · Tab 공식 ↔ 나만의 채보, 그 뒤 탭마다
    /// 공식 = ↑↓ 곡 이동 · ←→ 난이도 변경 / 나만의 채보 = ↑↓ 채보 이동 · ←→ 곡 변경 (+ 채보 줄이면 Del 삭제).
    /// 배속 1 2 · Enter 시작 · E 편집은 배속 줄 · 시작 버튼 · 편집 버튼에 키가 보여 넣지 않는다. ↑↓ ←→는 한 액션으로 보이기 어려워 고정 글자, ESC는 UIManager(UI/Cancel)가 받아 고정 글자.
    /// ↑↓ 이름 칸은 "곡 이동" · "채보 이동" 중 긴 폭으로 고정한다 (←→ 시작 위치가 모든 상태에서 같게).
    /// </summary>
    private List<KeyGuideEntry> BuildKeyGuideEntries(KeyGuideState state)
    {
        bool isOfficial = state == KeyGuideState.Official;
        float verticalWidth = Mathf.Ceil(Mathf.Max(keyGuideBar.MeasureLabelWidth(GameConstants.KeyGuide.SongMove),
            keyGuideBar.MeasureLabelWidth(GameConstants.KeyGuide.ChartListMove)));

        List<KeyGuideEntry> entries = new List<KeyGuideEntry>
        {
            new KeyGuideEntry(GameConstants.KeyGuide.ToTitle, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey)),
            new KeyGuideEntry(GameConstants.KeyGuide.Settings, KeyGuideKey.FromAction(openSettingsAction, GameConstants.KeyGuide.SettingsKeyFallback)),
            new KeyGuideEntry(GameConstants.KeyGuide.TabSwitch, KeyGuideKey.FromAction(switchTabAction, GameConstants.KeyGuide.TabKeyFallback)),
            new KeyGuideEntry(isOfficial ? GameConstants.KeyGuide.SongMove : GameConstants.KeyGuide.ChartListMove, KeyGuideKey.Fixed(GameConstants.KeyGuide.UpDownKeys))
                .WithMinLabelWidth(verticalWidth),
            new KeyGuideEntry(isOfficial ? GameConstants.KeyGuide.DifficultyChange : GameConstants.KeyGuide.SongChange, KeyGuideKey.Fixed(GameConstants.KeyGuide.LeftRightKeys))
        };
        if (state == KeyGuideState.CustomChart)
            entries.Add(new KeyGuideEntry(GameConstants.KeyGuide.Delete, KeyGuideKey.FromAction(deleteChartAction, GameConstants.KeyGuide.DeleteKeyFallback)));
        return entries;
    }

    /// <summary>
    /// 키 입력을 받기 시작한다. 씬의 OnEnter에서 호출한다.
    /// </summary>
    public void EnableInput()
    {
        if (isInputEnabled) return;

        Subscribe(prevChartAction, OnPrevChart);
        Subscribe(nextChartAction, OnNextChart);
        Subscribe(switchTabAction, OnSwitchTab);
        SubscribeHold(speedUpAction, OnSpeedUpStarted, OnSpeedUpCanceled);
        SubscribeHold(speedDownAction, OnSpeedDownStarted, OnSpeedDownCanceled);
        Subscribe(startAction, OnStartKey);
        Subscribe(editChartAction, OnEditKey);
        Subscribe(openSettingsAction, OnOpenSettingsKey);
        Subscribe(deleteChartAction, OnDeleteChartKey);
        isInputEnabled = true;
    }

    /// <summary>
    /// 키 입력 구독을 해제한다. 씬의 OnExit에서 호출한다.
    /// 액션은 다른 곳과 함께 쓰는 입력 에셋의 것이라 Disable하지 않고 구독만 끊는다.
    /// </summary>
    public void DisableInput()
    {
        ReleaseSpeedKeys();
        if (!isInputEnabled) return;

        Unsubscribe(prevChartAction, OnPrevChart);
        Unsubscribe(nextChartAction, OnNextChart);
        Unsubscribe(switchTabAction, OnSwitchTab);
        UnsubscribeHold(speedUpAction, OnSpeedUpStarted, OnSpeedUpCanceled);
        UnsubscribeHold(speedDownAction, OnSpeedDownStarted, OnSpeedDownCanceled);
        Unsubscribe(startAction, OnStartKey);
        Unsubscribe(editChartAction, OnEditKey);
        Unsubscribe(openSettingsAction, OnOpenSettingsKey);
        Unsubscribe(deleteChartAction, OnDeleteChartKey);
        isInputEnabled = false;
    }

    private void Subscribe(InputActionReference reference, Action<InputAction.CallbackContext> handler)
    {
        if (reference == null)
        {
            Debug.LogWarning($"{LogPrefix} 연결되지 않은 입력 액션이 있습니다.", this);
            return;
        }

        reference.action.performed += handler;
        reference.action.Enable();
    }

    private static void Unsubscribe(InputActionReference reference, Action<InputAction.CallbackContext> handler)
    {
        if (reference != null) reference.action.performed -= handler;
    }

    /// <summary>꾹 누르는 키(배속): 누른 순간(started)과 뗀 순간(canceled)을 구독한다</summary>
    private void SubscribeHold(InputActionReference reference, Action<InputAction.CallbackContext> onStarted, Action<InputAction.CallbackContext> onCanceled)
    {
        if (reference == null)
        {
            Debug.LogWarning($"{LogPrefix} 연결되지 않은 입력 액션이 있습니다.", this);
            return;
        }

        reference.action.started += onStarted;
        reference.action.canceled += onCanceled;
        reference.action.Enable();
    }

    private static void UnsubscribeHold(InputActionReference reference, Action<InputAction.CallbackContext> onStarted, Action<InputAction.CallbackContext> onCanceled)
    {
        if (reference == null) return;
        reference.action.started -= onStarted;
        reference.action.canceled -= onCanceled;
    }

    /// <summary>
    /// 키보드 선택을 지금 탭의 고른 항목(곡 / 채보)에 둔다. 마우스로 탭·난이도·시작을 눌러 선택이 옮겨 가면 되돌린다
    /// (↑↓가 계속 목록을 움직이게).
    /// </summary>
    private void Update()
    {
        UpdateSpeedRepeat();
        UpdatePreview();

        // 팝업이 열려 있으면 팝업 버튼의 선택을 빼앗지 않는다
        if (IsShortcutBlocked) return;

        EventSystem eventSystem = EventSystem.current;
        GameObject target = CurrentFocusTarget;
        if (eventSystem == null || target == null) return;

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected == target) return;
        if (selected != null && currentTab == ChartType.Official && selected.GetComponent<Btn_SongItem>() != null) return;
        if (selected != null && currentTab == ChartType.Custom && (selected.GetComponent<Btn_MyChartItem>() != null || selected.GetComponent<Btn_NewChart>() != null)) return;

        eventSystem.SetSelectedGameObject(target);
    }

    /// <summary>EventSystem이 마우스 올림 · 내림을 처리한 뒤 휴지통 버튼을 대상 줄 옆으로 옮긴다 (스크롤도 따라간다)</summary>
    private void LateUpdate()
    {
        UpdateDeleteButton();
    }

    /// <summary>
    /// 휴지통 버튼 대상 줄: 나만의 채보 탭에서 마우스를 올린 채보 줄, 없으면 고른 채보 줄. 마우스가 버튼 위에 있으면 지금 대상을 그대로 둔다.
    /// 대상이 없거나 그 줄 가운데가 목록 보이는 칸 밖이면 숨긴다. 위치: 중심 x = 화면 오른쪽에서 44, y = 줄 가운데.
    /// </summary>
    private void UpdateDeleteButton()
    {
        if (deleteChartButton == null) return;

        Btn_MyChartItem target = null;
        if (currentTab == ChartType.Custom && myChartPanel.activeInHierarchy)
        {
            if (deleteChartButton.IsPointerOver && IsLiveRow(deleteTargetRow)) target = deleteTargetRow;
            else if (IsLiveRow(hoveredRow)) target = hoveredRow;
            else
            {
                ChartData chosen = ChosenMyChart;
                MyChartStop stop = myChartNavigator.Get(chosenStop);
                if (chosen != null && stop.ChartIndex >= 0 && stop.ChartIndex < myChartRows.Count) target = myChartRows[stop.ChartIndex];
            }
        }

        if (target != null && !IsRowCenterInViewport((RectTransform)target.transform)) target = null;
        deleteTargetRow = target;
        deleteChartButton.SetShown(target != null);
        if (target == null) return;

        RectTransform button = (RectTransform)deleteChartButton.transform;
        RectTransform parent = (RectTransform)button.parent;
        RectTransform row = (RectTransform)target.transform;
        Vector3 rowCenter = row.TransformPoint(row.rect.center);
        Vector2 local = parent.InverseTransformPoint(rowCenter);
        Vector3[] corners = worldCorners;
        parent.GetWorldCorners(corners);
        Vector2 rightTop = parent.InverseTransformPoint(corners[2]);
        // 앵커 · 피벗과 상관없이 부모 기준 위치로 둔다 (x는 부모 오른쪽 끝에서 44 안쪽)
        Vector3 world = parent.TransformPoint(new Vector2(rightTop.x - GameConstants.SongSelect.DeleteButtonRightOffset, local.y));
        button.position = new Vector3(world.x, world.y, button.position.z);
    }

    /// <summary>아직 살아 있고 켜진 채보 줄이면 true (지운 줄은 꺼 둔 뒤 프레임 끝에 사라진다)</summary>
    private static bool IsLiveRow(Btn_MyChartItem row)
    {
        return row != null && row.gameObject.activeInHierarchy;
    }

    /// <summary>줄 가운데가 나만의 채보 목록 보이는 칸(Viewport) 안이면 true</summary>
    private bool IsRowCenterInViewport(RectTransform row)
    {
        RectTransform viewport = myChartScrollRect != null ? myChartScrollRect.viewport : null;
        if (viewport == null) return true;
        Vector2 center = viewport.InverseTransformPoint(row.TransformPoint(row.rect.center));
        return viewport.rect.Contains(center);
    }

    /// <summary>채보 줄에 마우스를 올리고 내릴 때 (휴지통 버튼 대상)</summary>
    private void OnMyChartHover(Btn_MyChartItem row, bool entered)
    {
        if (entered) hoveredRow = row;
        else if (hoveredRow == row) hoveredRow = null;
    }

    /// <summary>지금 탭에서 키보드 선택을 둘 오브젝트 (공식: 고른 곡 항목, 나만의 채보: 고른 채보 줄 또는 + 줄)</summary>
    private GameObject CurrentFocusTarget
    {
        get
        {
            if (currentTab == ChartType.Official) return chosenItem != null ? chosenItem.gameObject : null;
            return StopTarget(chosenStop);
        }
    }

    /// <summary>정지점의 오브젝트 (채보 줄 / + 줄). 없으면 null</summary>
    private GameObject StopTarget(int stop)
    {
        MyChartStop value = myChartNavigator.Get(stop);
        if (value.Group < 0) return null;
        if (value.IsAddRow) return newChartRow != null ? newChartRow.gameObject : null;
        return value.ChartIndex >= 0 && value.ChartIndex < myChartRows.Count ? myChartRows[value.ChartIndex].gameObject : null;
    }

    private void OnDestroy()
    {
        DisableInput();
        RemoveButtonListeners();
    }

    // ───── UI 효과음 ─────

    /// <summary>탭 전환처럼 한 동작 안에서 선택이 다시 그려지는 동안 true (그 안의 이동 소리를 막는다)</summary>
    private bool isMoveSoundSuppressed;

    /// <summary>
    /// 사용자 동작으로 고른 것이 바뀌었을 때 이동 소리를 낸다. 입력을 받기 전 · 탭 전환 안 · 떠나는 중 · 팝업이 열린 동안 · 로딩 중이면 내지 않는다.
    /// </summary>
    private void PlayMoveSound()
    {
        if (!isInputEnabled || isMoveSoundSuppressed || IsShortcutBlocked || !SoundManager.HasInstance) return;
        GameManager.Sound.PlayUiMove();
    }

    /// <summary>실행(시작 · 팝업 열기 · 편집 · 타이틀)이 실제로 시작된 뒤에 클릭 소리를 낸다. 씬 이동이 시작돼 로딩 중이어도 낸다 (SoundManager는 DontDestroy)</summary>
    private static void PlayClickSound()
    {
        if (SoundManager.HasInstance) GameManager.Sound.PlayUiClick();
    }

    private void AddButtonListeners()
    {
        RemoveButtonListeners();
        officialTabButton.onClick.AddListener(OnClickOfficialTab);
        myChartTabButton.onClick.AddListener(OnClickMyChartTab);
        startButton.onClick.AddListener(StartGame);
        foreach (Btn_Difficulty button in difficultyButtons)
        {
            Btn_Difficulty target = button;
            target.Button.onClick.AddListener(() => ChooseDifficulty(target));
        }
    }

    private void RemoveButtonListeners()
    {
        if (officialTabButton != null) officialTabButton.onClick.RemoveListener(OnClickOfficialTab);
        if (myChartTabButton != null) myChartTabButton.onClick.RemoveListener(OnClickMyChartTab);
        if (startButton != null) startButton.onClick.RemoveListener(StartGame);
        if (difficultyButtons == null) return;
        foreach (Btn_Difficulty button in difficultyButtons)
        {
            if (button != null && button.Button != null) button.Button.onClick.RemoveAllListeners();
        }
    }

    // ───── 탭 ─────

    private void OnClickOfficialTab()
    {
        ChangeTab(ChartType.Official);
    }

    private void OnClickMyChartTab()
    {
        ChangeTab(ChartType.Custom);
    }

    private void OnSwitchTab(InputAction.CallbackContext context)
    {
        if (IsShortcutBlocked) return;
        ChangeTab(currentTab == ChartType.Official ? ChartType.Custom : ChartType.Official);
    }

    private void ChangeTab(ChartType tab)
    {
        if (isLeaving || tab == currentTab) return;

        PlayMoveSound();
        isMoveSoundSuppressed = true;
        try
        {
            ShowTab(tab, false);
        }
        finally
        {
            isMoveSoundSuppressed = false;
        }
        LogState("탭 전환");
    }

    /// <summary>
    /// 탭 버튼 모양, 패널, 조작 안내, 왼쪽 곡 정보·배경, 키보드 선택을 지금 탭에 맞춘다.
    /// </summary>
    /// <param name="instantBackground">true면 배경을 페이드 없이 바로 바꾼다 (화면에 들어올 때)</param>
    private void ShowTab(ChartType tab, bool instantBackground)
    {
        currentTab = tab;
        bool isOfficial = tab == ChartType.Official;

        officialPanel.SetActive(isOfficial);
        myChartPanel.SetActive(!isOfficial);

        SetTabVisual(officialTabButton, officialTabText, officialTabEnText, isOfficial);
        SetTabVisual(myChartTabButton, myChartTabText, myChartTabEnText, !isOfficial);

        ShowCurrentSong(instantBackground);
        RefreshChosenChart();
        RefreshCounts();

        Selectable focus = CurrentFocusTarget != null ? CurrentFocusTarget.GetComponent<Selectable>() : null;
        if (focus != null) selectionKeeper.SetDefaultSelectable(focus);
        FocusCurrent();

        if (isOfficial && chosenItem != null) ScrollSongListToShow(chosenItem);
        if (!isOfficial && chosenStop >= 0) ScrollMyChartToShow(chosenStop);
    }

    /// <summary>
    /// 키 안내 줄을 지금 탭과 고른 줄(공식 / 채보 줄 / + 줄 · 채보 없음)에 맞춘다. 상태가 같으면 다시 만들지 않는다 (깜박임 방지).
    /// </summary>
    private void RefreshKeyGuide()
    {
        if (keyGuideBar == null) return;

        KeyGuideState state = CurrentKeyGuideState;
        if (state == keyGuideState) return;
        keyGuideState = state;
        keyGuideBar.Init(BuildKeyGuideEntries(state));
        // 같은 프레임에 위치를 확인 · 표시할 수 있게 바로 배치한다
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)keyGuideBar.transform);
    }

    /// <summary>키 안내 줄을 마지막으로 만든 상태 이름 (확인용: Official / CustomChart / CustomOther)</summary>
    public string KeyGuideStateName => keyGuideState.ToString();

    /// <summary>탭 모양 (UITheme): 고른 탭 = 포인트색 바탕 + 흰 글자, 고르지 않은 탭 = 패널색 + 보조 글자</summary>
    private static void SetTabVisual(Button tabButton, TMP_Text label, TMP_Text labelEn, bool chosen)
    {
        UITheme theme = UITheme.Current;
        if (tabButton.targetGraphic != null) tabButton.targetGraphic.color = chosen ? theme.accent : theme.panel;

        Color text = chosen ? theme.onAccentText : theme.textSecondary;
        label.color = text;
        label.fontStyle = chosen ? FontStyles.Bold : FontStyles.Normal;
        if (labelEn != null) labelEn.color = chosen ? theme.onAccentText : theme.textDescription;
    }

    /// <summary>탭 버튼 바탕색 (확인용)</summary>
    public Color GetTabColor(ChartType tab)
    {
        Button button = tab == ChartType.Official ? officialTabButton : myChartTabButton;
        return button != null && button.targetGraphic != null ? button.targetGraphic.color : Color.clear;
    }

    /// <summary>시작 버튼 바탕색 (확인용)</summary>
    public Color StartButtonColor => startButton != null && startButton.targetGraphic != null ? startButton.targetGraphic.color : Color.clear;

    // ───── 왼쪽 곡 정보 · 배경 ─────

    /// <summary>
    /// 지금 탭의 곡으로 앨범·곡 정보·배경을 맞춘다. 곡이 없으면(나만의 채보 0개) 공식 탭에서 고른 곡을 그대로 보여 준다.
    /// </summary>
    private void ShowCurrentSong(bool instantBackground)
    {
        SongData song = CurrentSong ?? (chosenItem != null ? chosenItem.Song : null);
        if (song == null) return;

        coverImage.sprite = song.Cover;
        coverImage.color = song.Cover != null ? Color.white : UITheme.Current.emptyCover;
        songTitleText.text = song.Title;
        artistText.text = string.IsNullOrEmpty(song.Artist) ? GameConstants.SongSelect.EmptyValue : song.Artist;

        timeText.text = song.GetLengthText();
        RefreshBpm();

        if (menuBackground != null) menuBackground.SetIllustration(song.Background, instantBackground);

        SongPreviewSelectResult preview = previewSelector.Select(song);
        if (preview != SongPreviewSelectResult.None && SoundManager.HasInstance) GameManager.Sound.SetPreviewDucked(preview == SongPreviewSelectResult.Duck);
    }

    // ───── 곡 미리 듣기 ─────

    /// <summary>들어온 곡(마지막 선택)의 미리 듣기를 바로 시작한다. 씬의 OnEnter(로딩 화면이 다 걷힌 뒤)에서 부른다</summary>
    public void StartPreview()
    {
        SongData song = previewSelector.Enter();
        PlayPreview(song);
        // 로딩 단계 로그 끝에 시작 시각을 남긴다 (닫기 끝 → OnEnter → 미리 듣기 시작 순서 확인용)
        if (song != null && GameSceneManager.HasInstance) GameManager.Scene.MarkLoading($"미리 듣기 시작 ({song.SongId} {song.PreviewStart:0.000}초)");
    }

    /// <summary>미리 듣기를 멈추고 기다리던 요청도 버린다 (떠날 때)</summary>
    public void StopPreview(float fadeSeconds)
    {
        previewSelector.Leave();
        if (SoundManager.HasInstance) GameManager.Sound.StopPreview(fadeSeconds);
    }

    /// <summary>0.3초 지연을 흘리고, 어느 경로로든 씬을 떠나기 시작했으면(로딩 열기) 줄여서 멈춘다</summary>
    private void UpdatePreview()
    {
        if (previewSelector.IsActive && GameSceneManager.HasInstance && GameManager.Scene.IsLoading)
        {
            StopPreview(GameConstants.SongPreview.LeaveFadeOut);
            return;
        }
        PlayPreview(previewSelector.Tick(Time.unscaledDeltaTime));
    }

    private static void PlayPreview(SongData song)
    {
        if (song == null || !SoundManager.HasInstance) return;

        if (song.Clip == null)
        {
            GameManager.Sound.StopPreview(GameConstants.SongPreview.SwitchFadeOut);
            return;
        }
        GameManager.Sound.PlayPreview(song.Clip, song.PreviewStart, song.PreviewLength);
    }

    /// <summary>미리 듣기 시점 (확인용)</summary>
    public SongPreviewSelector PreviewSelector => previewSelector;

    /// <summary>BPM 표기: 고른 채보의 구간(채보가 없거나 + 줄이면 곡의 구간)을 곡의 방식대로 (BpmDisplayRules)</summary>
    private void RefreshBpm()
    {
        SongData song = CurrentSong ?? (chosenItem != null ? chosenItem.Song : null);
        if (song != null) bpmText.text = BpmDisplayRules.Format(song, ChosenChart);
    }

    private SongData FindSong(string songId)
    {
        if (string.IsNullOrEmpty(songId)) return null;
        return songsById.TryGetValue(songId, out SongData song) ? song : null;
    }

    private void FocusCurrent()
    {
        GameObject target = CurrentFocusTarget;
        if (EventSystem.current != null && target != null && EventSystem.current.currentSelectedGameObject != target)
            EventSystem.current.SetSelectedGameObject(target);
    }

    // ───── 공식 채보 탭: 곡 목록 · 난이도 ─────

    /// <summary>
    /// 난이도 탭에 GameConstants.Chart.Difficulties 순서대로 난이도 이름을 정한다.
    /// </summary>
    private void InitDifficultyButtons()
    {
        string[] difficulties = GameConstants.Chart.Difficulties;
        if (difficultyButtons.Length != difficulties.Length)
            Debug.LogWarning($"{LogPrefix} 난이도 탭 수({difficultyButtons.Length})와 난이도 수({difficulties.Length})가 다릅니다.", this);

        for (int i = 0; i < difficultyButtons.Length && i < difficulties.Length; i++)
            difficultyButtons[i].Init(difficulties[i]);
    }

    /// <summary>
    /// Content의 기존 자식을 비우고 곡마다 아이템을 만든다. 오른쪽 난이도 칸(레벨·최고 랭크)도 채운다.
    /// </summary>
    private void CreateSongItems(IReadOnlyList<SongData> songs)
    {
        for (int i = songListContent.childCount - 1; i >= 0; i--)
            Destroy(songListContent.GetChild(i).gameObject);

        songItems.Clear();
        songsById.Clear();

        foreach (SongData song in songs)
        {
            if (song == null) continue;
            songsById[song.SongId] = song;

            Btn_SongItem item = Instantiate(songItemPrefab, songListContent);
            item.name = songItemPrefab.name;
            UIThemeColor.ApplyAll(item.gameObject);
            item.Init(song, OnSongChosen);
            item.SetDifficulties(ChartRepository.GetCharts(song.SongId, ChartType.Official), FindRecord);
            songItems.Add(item);
        }
    }

    /// <summary>
    /// 곡 아이템끼리 위아래로만 이동하게 연결한다 (순환 없음). ←→는 난이도 이동에 쓰므로 연결하지 않는다.
    /// </summary>
    private void ConnectSongNavigation()
    {
        for (int i = 0; i < songItems.Count; i++)
        {
            songItems[i].Button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? songItems[i - 1].Button : null,
                selectOnDown = i < songItems.Count - 1 ? songItems[i + 1].Button : null
            };
        }
    }

    /// <summary>
    /// 곡 아이템이 선택되면 호출된다(↑↓, 마우스). 난이도를 다시 채우고 왼쪽·배경을 바꾼다.
    /// </summary>
    private void OnSongChosen(SongData song)
    {
        if (isLeaving) return;

        Btn_SongItem item = songItems.Find(view => view.Song == song);
        if (item == null || item == chosenItem) return;

        ChooseSongItem(item, null);
        if (currentTab != ChartType.Official) return;

        PlayMoveSound();
        selectionKeeper.SetDefaultSelectable(item.Button);
        ShowCurrentSong(false);
        RefreshChosenChart();
        RefreshCounts();
        ScrollSongListToShow(item);
        LogState("곡 변경");
    }

    /// <summary>공식 탭 곡을 고르고 난이도를 다시 채운다 (왼쪽 표시는 부르는 쪽이 맞춘다)</summary>
    /// <param name="preferredChartId">이 채보가 있으면 고른다. 없으면 가장 낮은 난이도</param>
    private void ChooseSongItem(Btn_SongItem item, string preferredChartId)
    {
        if (chosenItem != null) chosenItem.SetChosen(false);
        item.SetChosen(true);
        chosenItem = item;
        RefreshDifficulties(preferredChartId);
    }

    /// <summary>
    /// 고른 곡의 공식 채보로 난이도 탭(레벨 · 기록)을 채우고 난이도를 고른다. 하나도 없으면 빈 상태 문구를 켠다.
    /// </summary>
    /// <param name="preferredChartId">이 채보가 있으면 고른다. 없으면 가장 낮은 난이도</param>
    private void RefreshDifficulties(string preferredChartId)
    {
        List<ChartData> charts = ChartRepository.GetCharts(chosenItem.Song.SongId, ChartType.Official);

        foreach (Btn_Difficulty button in difficultyButtons)
        {
            ChartData match = charts.Find(chart => string.Equals(chart.difficulty, button.Difficulty, StringComparison.OrdinalIgnoreCase));
            button.SetChart(match, match != null ? FindRecord(match.chartId) : null);
        }

        officialEmptyText.gameObject.SetActive(charts.Count == 0);

        Btn_Difficulty preferred = null;
        if (!string.IsNullOrEmpty(preferredChartId))
            preferred = Array.Find(difficultyButtons, button => button.Chart != null && button.Chart.chartId == preferredChartId);

        // 난이도 탭은 낮은 난이도부터 놓여 있으므로 처음 만나는 채보 있는 탭이 가장 낮은 난이도다
        chosenDifficulty = null;
        SetChosenDifficulty(preferred ?? Array.Find(difficultyButtons, button => button.Chart != null));
    }

    private void SetChosenDifficulty(Btn_Difficulty target)
    {
        if (chosenDifficulty != null) chosenDifficulty.SetUnchosen();
        chosenDifficulty = target;
        RefreshChosenChart();
    }

    /// <summary>
    /// 난이도 탭 클릭. 채보가 없는 난이도는 버튼이 비활성이라 불리지 않는다.
    /// </summary>
    private void ChooseDifficulty(Btn_Difficulty target)
    {
        if (isLeaving || target.Chart == null) return;

        if (target != chosenDifficulty) PlayMoveSound();
        SetChosenDifficulty(target);
        LogState("난이도 선택");
    }

    /// <summary>
    /// ←→ (공식 탭): 채보가 있는 난이도 중 옆의 것으로 옮긴다. 끝에서는 멈춘다.
    /// </summary>
    private void MoveDifficulty(int direction)
    {
        int current = Array.IndexOf(difficultyButtons, chosenDifficulty);
        if (current < 0) return;

        for (int i = current + direction; i >= 0 && i < difficultyButtons.Length; i += direction)
        {
            if (difficultyButtons[i].Chart == null) continue;

            PlayMoveSound();
            SetChosenDifficulty(difficultyButtons[i]);
            LogState("난이도 이동");
            return;
        }
    }

    // ───── 나만의 채보 탭: 곡별로 묶은 채보 목록 ─────

    /// <summary>
    /// 모든 곡을 곡 순서대로 묶어 목록을 만든다 (11/18): 곡 머리 줄(선택 안 됨, 채보가 없으면 NO CHART) 아래 채보 줄 (곡 안에서는 chartId 내림차순, 늦게 만든 것이 위).
    /// "+ 새 채보 생성" 줄은 하나만 만들어 두고 고른 곡 묶음 끝으로 옮긴다 (SetChosenStop). ↑↓는 줄이 넘겨 준 이동 이벤트로 MyChartListNavigator가 정한다.
    /// </summary>
    private void CreateMyChartList()
    {
        for (int i = myChartContent.childCount - 1; i >= 0; i--)
            Destroy(myChartContent.GetChild(i).gameObject);

        myChartRows.Clear();
        songGroupHeaders.Clear();
        groupSongs.Clear();
        groupRows.Clear();
        groupChartIds.Clear();
        groupSongIds.Clear();
        chosenStop = -1;
        List<int> groupSizes = new List<int>();

        foreach (Btn_SongItem songItem in songItems)
        {
            SongData song = songItem.Song;
            List<ChartData> charts = ChartRepository.GetCharts(song.SongId, ChartType.Custom);
            charts.Sort((a, b) => string.CompareOrdinal(b.chartId, a.chartId));

            SongGroupHeader header = Instantiate(songGroupHeaderPrefab, myChartContent);
            header.name = songGroupHeaderPrefab.name;
            UIThemeColor.ApplyAll(header.gameObject);
            header.Init(song, charts.Count);
            songGroupHeaders.Add(header);

            List<Btn_MyChartItem> rows = new List<Btn_MyChartItem>();
            List<string> ids = new List<string>();
            foreach (ChartData chart in charts)
            {
                Btn_MyChartItem row = Instantiate(myChartItemPrefab, myChartContent);
                row.name = myChartItemPrefab.name;
                UIThemeColor.ApplyAll(row.gameObject);
                row.Init(chart, OnMyChartClicked);
                row.SetSelectCallback(OnMyChartSelected);
                row.SetMoveCallback(MoveMyChartVertical);
                row.SetHoverCallback(OnMyChartHover);
                row.SetRecord(FindRecord(chart.chartId));
                myChartRows.Add(row);
                rows.Add(row);
                ids.Add(chart.chartId);
            }

            groupSongs.Add(song);
            groupSongIds.Add(song.SongId);
            groupRows.Add(rows);
            groupChartIds.Add(ids);
            groupSizes.Add(charts.Count);
        }

        myChartNavigator = new MyChartListNavigator(groupSizes);

        if (newChartRowPrefab != null)
        {
            newChartRow = Instantiate(newChartRowPrefab, myChartContent);
            newChartRow.name = newChartRowPrefab.name;
            UIThemeColor.ApplyAll(newChartRow.gameObject);
            newChartRow.Init(KeyGuideBar.GetKeyText(KeyGuideKey.FromAction(startAction, GameConstants.KeyGuide.EnterKey)),
                OnNewChartRowSelected, OpenNewChartPopup, MoveMyChartVertical);
            newChartRow.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning($"{LogPrefix} newChartRowPrefab이 연결되지 않아 + 새 채보 생성 줄을 만들지 않습니다.", this);
        }

        myChartScrollRect.verticalNormalizedPosition = 1f;
    }

    /// <summary>채보 줄이 선택됐을 때(↑↓, 마우스 올림): 그 채보를 고른다</summary>
    private void OnMyChartSelected(ChartData chart)
    {
        if (isLeaving || currentTab != ChartType.Custom) return;

        int stop = myChartNavigator.StopOfChart(myChartRows.FindIndex(row => row.Chart == chart));
        if (stop < 0 || stop == chosenStop) return;
        ChooseStop(stop, "채보 이동");
    }

    /// <summary>채보 줄 클릭 (마우스): 그 채보를 고른다 (시작은 Enter · 시작 버튼)</summary>
    private void OnMyChartClicked(ChartData chart)
    {
        if (isLeaving) return;

        int stop = myChartNavigator.StopOfChart(myChartRows.FindIndex(row => row.Chart == chart));
        if (stop >= 0 && stop != chosenStop) ChooseStop(stop, "채보 선택");
    }

    /// <summary>+ 줄이 선택됐을 때(마우스 올림 등): 지금 곡의 + 줄을 고른다</summary>
    private void OnNewChartRowSelected()
    {
        if (isLeaving || currentTab != ChartType.Custom) return;

        int stop = myChartNavigator.AddRowOfGroup(myChartNavigator.Get(chosenStop).Group);
        if (stop >= 0 && stop != chosenStop) ChooseStop(stop, "+ 줄 선택");
    }

    /// <summary>
    /// ↑(-1)·↓(+1) (나만의 채보 탭, 줄이 넘긴 EventSystem 이동 이벤트): 정지점 한 칸. 끝에서는 멈춘다.
    /// </summary>
    private void MoveMyChartVertical(int direction)
    {
        if (IsShortcutBlocked || currentTab != ChartType.Custom) return;

        int next = myChartNavigator.Vertical(chosenStop, direction);
        if (next < 0 || next == chosenStop) return;
        ChooseStop(next, "정지점 이동");
    }

    /// <summary>
    /// ←→ (나만의 채보 탭): 이전·다음 곡 묶음의 첫 정지점으로. 끝에서는 멈춘다.
    /// </summary>
    private void MoveMyChartGroup(int direction)
    {
        int next = myChartNavigator.Group(chosenStop, direction);
        if (next < 0 || next == chosenStop) return;
        ChooseStop(next, "곡 묶음 이동");
    }

    /// <summary>정지점을 고르고 왼쪽·배경·숫자·스크롤·키보드 선택을 맞춘다</summary>
    private void ChooseStop(int stop, string reason)
    {
        PlayMoveSound();
        int previousGroup = myChartNavigator.Get(chosenStop).Group;
        SetChosenStop(stop, true);

        GameObject target = StopTarget(chosenStop);
        Selectable focus = target != null ? target.GetComponent<Selectable>() : null;
        if (focus != null) selectionKeeper.SetDefaultSelectable(focus);
        if (previousGroup != myChartNavigator.Get(chosenStop).Group) ShowCurrentSong(false);
        RefreshChosenChart();
        RefreshCounts();
        ScrollMyChartToShow(chosenStop);
        FocusCurrent();
        LogState(reason);
    }

    /// <summary>
    /// 고른 정지점 표시를 바꾼다: 채보 줄 강조, + 줄을 고른 곡 묶음 끝(채보가 없는 곡은 머리 줄 바로 아래)으로 옮긴다.
    /// keepAnchor면 + 줄이 옮겨져도 목록이 튀지 않게, 새로 고른 줄(+ 줄이면 그 곡 머리 줄)의 화면 위치를 옮기기 전과 같게 둔다.
    /// </summary>
    private void SetChosenStop(int stop, bool keepAnchor)
    {
        MyChartStop previous = myChartNavigator.Get(chosenStop);
        MyChartStop next = myChartNavigator.Get(stop);

        RectTransform anchor = null;
        float anchorTop = 0f;
        if (keepAnchor && next.Group >= 0 && myChartPanel.activeInHierarchy)
        {
            anchor = next.IsAddRow ? (RectTransform)songGroupHeaders[next.Group].transform : (RectTransform)StopTarget(stop).transform;
            anchorTop = ViewportTop(anchor);
        }

        if (previous.Kind == MyChartStopKind.Chart && previous.ChartIndex >= 0 && previous.ChartIndex < myChartRows.Count)
            myChartRows[previous.ChartIndex].SetChosen(false);
        if (previous.Group >= 0 && previous.Group < songGroupHeaders.Count && previous.Group != next.Group)
            songGroupHeaders[previous.Group].SetChosen(false);

        chosenStop = next.Group >= 0 ? stop : -1;
        if (next.Group < 0)
        {
            if (newChartRow != null) newChartRow.gameObject.SetActive(false);
            return;
        }

        songGroupHeaders[next.Group].SetChosen(true);
        if (next.Kind == MyChartStopKind.Chart) myChartRows[next.ChartIndex].SetChosen(true);

        if (newChartRow != null)
        {
            // + 줄: 고른 곡 묶음의 마지막 채보 줄 바로 아래 (채보가 없으면 머리 줄 바로 아래)
            Transform header = songGroupHeaders[next.Group].transform;
            int index = header.GetSiblingIndex() + groupRows[next.Group].Count + 1;
            if (newChartRow.transform.GetSiblingIndex() < index) index--;
            newChartRow.transform.SetSiblingIndex(index);
            newChartRow.gameObject.SetActive(true);
            newChartRow.SetChosen(next.IsAddRow);
        }

        if (anchor != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(myChartContent);
            float shift = anchorTop - ViewportTop(anchor);
            if (Mathf.Abs(shift) > 0.01f)
            {
                myChartScrollRect.StopMovement();
                Vector2 position = myChartContent.anchoredPosition;
                position.y -= shift;
                myChartContent.anchoredPosition = position;
            }
        }
    }

    /// <summary>항목 위 끝의 Viewport 기준 y</summary>
    private float ViewportTop(RectTransform item)
    {
        item.GetWorldCorners(worldCorners);
        return myChartScrollRect.viewport.InverseTransformPoint(worldCorners[1]).y;
    }

    // ───── 새 채보 · 편집 ─────

    /// <summary>
    /// + 줄(Enter · 시작 버튼 · 클릭): 고른 곡으로 새 채보 팝업을 연다. 이미 열려 있으면 그대로 둔다.
    /// </summary>
    private void OpenNewChartPopup()
    {
        if (isLeaving || currentTab != ChartType.Custom || newChartPopup == null || newChartPopup.IsOpen) return;

        MyChartStop stop = myChartNavigator.Get(chosenStop);
        if (stop.Group < 0) return;
        if (!stop.IsAddRow)
        {
            // 팝업 열기 한 동작이므로 + 줄로 옮기는 이동 소리는 빼고 아래 클릭 소리 하나만 낸다
            isMoveSoundSuppressed = true;
            try
            {
                ChooseStop(myChartNavigator.AddRowOfGroup(stop.Group), "+ 줄 클릭");
            }
            finally
            {
                isMoveSoundSuppressed = false;
            }
        }

        newChartPopup.Init(groupSongs[stop.Group], groupRows[stop.Group].Count, OnNewChartCreate, OnNewChartCanceled);
        newChartPopup.Open();
        PlayClickSound();
        LogState("새 채보 팝업");
    }

    /// <summary>새 채보 팝업 만들기: 인게임과 같은 진입 함수(InGameLauncher.StartEditor)로 에디터에 간다</summary>
    private bool OnNewChartCreate(EditorEntryData data)
    {
        if (isLeaving || !InGameLauncher.StartEditor(data)) return false;
        SetLeaving();
        return true;
    }

    /// <summary>새 채보 팝업 취소: + 줄을 다시 고른다</summary>
    private void OnNewChartCanceled()
    {
        FocusCurrent();
    }

    private void OnEditKey(InputAction.CallbackContext context)
    {
        EditChosenChart();
    }

    /// <summary>
    /// E (나만의 채보 탭 채보 줄): 그 채보를 에디터로 연다 (InGameLauncher.StartEditor). 공식 탭 · + 줄 · 팝업이 열려 있으면 아무것도 하지 않는다.
    /// </summary>
    public bool EditChosenChart()
    {
        if (IsShortcutBlocked || currentTab != ChartType.Custom) return false;

        ChartData chart = ChosenMyChart;
        if (chart == null) return false;

        EditorEntryData data = new EditorEntryData { songId = chart.songId, chartId = chart.chartId, chartName = chart.chartName, level = chart.level };
        LogState("편집");
        if (!InGameLauncher.StartEditor(data)) return false;
        PlayClickSound();
        SetLeaving();
        return true;
    }

    /// <summary>편집 버튼 클릭 = E (같은 진입 함수)</summary>
    private void OnClickEdit()
    {
        EditChosenChart();
    }

    // ───── 설정 (F1 · 톱니, 12/1) ─────

    private void OnOpenSettingsKey(InputAction.CallbackContext context)
    {
        OpenSettings();
    }

    private void OnClickSettings()
    {
        OpenSettings();
    }

    /// <summary>
    /// F1 · 톱니: 공용 설정 창을 연다 (GameManager.UI.OpenSettings). 팝업이 열려 있거나 · 씬 로딩 중이거나 · 곡 시작(떠나는) 중이면 무시한다.
    /// 설정 창을 닫으면 UIPopup이 연 순간의 선택(고른 줄)으로 되돌리고, 다른 것이었으면 Update가 고른 줄로 되돌린다.
    /// </summary>
    /// <returns>열었으면 true</returns>
    public bool OpenSettings()
    {
        if (IsShortcutBlocked) return false;
        if (!GameManager.UI.OpenSettings()) return false;
        PlayClickSound();
        LogState("설정 열기");
        return true;
    }

    // ───── 채보 삭제 (Del · 휴지통, 12/1) ─────

    private void OnDeleteChartKey(InputAction.CallbackContext context)
    {
        RequestDeleteChart(null);
    }

    /// <summary>휴지통 클릭: 버튼이 붙어 있는 줄(마우스를 올린 줄 또는 고른 줄)을 지운다</summary>
    private void OnClickDeleteChart()
    {
        RequestDeleteChart(deleteTargetRow);
    }

    /// <summary>
    /// 삭제 확인 팝업을 연다 (GameManager.UI.Confirm, 위험 빨강 · 처음 선택 취소). 확인하면 DeleteChart.
    /// 나만의 채보 탭 + 채보 줄 + 팝업 없음 + 로딩 · 떠나는 중 아님일 때만. 그 밖(공식 탭 · + 줄 · 곡 머리 줄)이면 아무 일도 없다 (소리 없음).
    /// </summary>
    /// <param name="row">지울 채보 줄. null이면 고른 채보 줄 (Del)</param>
    /// <returns>확인 팝업을 열었으면 true</returns>
    public bool RequestDeleteChart(Btn_MyChartItem row)
    {
        if (IsShortcutBlocked || currentTab != ChartType.Custom) return false;

        if (row == null)
        {
            MyChartStop stop = myChartNavigator.Get(chosenStop);
            if (stop.Kind != MyChartStopKind.Chart || stop.ChartIndex < 0 || stop.ChartIndex >= myChartRows.Count) return false;
            row = myChartRows[stop.ChartIndex];
        }
        if (!myChartRows.Contains(row) || row.Chart == null) return false;

        ChartData chart = row.Chart;
        SongData song = FindSong(chart.songId);
        string message = string.Format(GameConstants.Confirm.DeleteChartMessageFormat, FormatChartNameLine(chart.chartName),
            song != null ? song.Title : chart.songId, chart.level, ColorUtility.ToHtmlStringRGB(UITheme.Current.danger));
        if (!GameManager.UI.Confirm(message, GameConstants.Confirm.DeleteChartLabel, () => DeleteChart(chart), null, GameConstants.Confirm.DeleteChartIsDanger))
            return false;

        PlayClickSound();
        Debug.Log($"{LogPrefix} 삭제 확인: {chart.songId}/{chart.chartId} \"{chart.chartName}\"", this);
        return true;
    }

    /// <summary>
    /// 채보 이름 한 줄 (순수에 가까운 표시 함수): 「이름」, 확인 팝업 본문 글꼴로 잰 폭이 480을 넘으면 「앞부분…」 (TextEllipsisRules).
    /// 이름은 서식 태그로 읽지 않게 noparse로 감싼다. 확인 팝업이 없으면 줄이지 않는다.
    /// </summary>
    private static string FormatChartNameLine(string chartName)
    {
        Popup_Confirm popup = UIManager.HasInstance ? GameManager.UI.Get<Popup_Confirm>() : null;
        string open = GameConstants.Confirm.ChartNameOpen + GameConstants.Confirm.NoParseOpen;
        string close = GameConstants.Confirm.NoParseClose + GameConstants.Confirm.ChartNameClose;
        return TextEllipsisRules.FitWrapped(chartName, open, close, GameConstants.Confirm.Ellipsis, GameConstants.Confirm.ChartNameMaxWidth,
            popup != null ? popup.MeasureMessageWidth : (Func<string, float>)null);
    }

    /// <summary>
    /// 삭제 확인 뒤: 파일을 지우고(ChartRepository.TryDeleteCustom), 기록 · 마지막 선택을 정리하고, 목록과 선택을 갱신한 다음 완료 알림을 띄운다.
    /// 파일을 못 지우면 아무것도 바꾸지 않고 경고 로그 + 실패 알림.
    /// </summary>
    private void DeleteChart(ChartData chart)
    {
        int chartIndex = myChartRows.FindIndex(r => r.Chart == chart);
        if (isLeaving || chartIndex < 0) return;

        if (!ChartRepository.TryDeleteCustom(chart.songId, chart.chartId, out string error))
        {
            Debug.LogWarning($"{LogPrefix} 채보를 삭제하지 못했습니다: {chart.songId}/{chart.chartId} ({error})", this);
            GameManager.UI.Alert(GameConstants.Confirm.DeleteChartFailed, FocusCurrent, false);
            return;
        }

        MyChartStop deleted = myChartNavigator.Get(myChartNavigator.StopOfChart(chartIndex));
        int group = deleted.Group;
        List<string> remainingIds = new List<string>(groupChartIds[group]);
        remainingIds.RemoveAt(deleted.ChartInGroup);
        int nextInGroup = MyChartListNavigator.ChartAfterDelete(groupChartIds[group].Count, deleted.ChartInGroup);
        string replacementChartId = nextInGroup >= 0 ? remainingIds[nextInGroup] : string.Empty;

        if (PlayerDataManager.HasInstance) GameManager.PlayerData.ForgetDeletedChart(chart.songId, chart.chartId, replacementChartId);

        RemoveMyChartRow(chartIndex, group, deleted.ChartInGroup, remainingIds, nextInGroup);
        LogState("채보 삭제");

        string done = string.Format(GameConstants.Confirm.DeleteChartDoneFormat, FormatChartNameLine(chart.chartName));
        GameManager.UI.Alert(done, FocusCurrent);
    }

    /// <summary>
    /// 지운 채보 줄을 목록에서 빼고(곡 머리 줄 채보 수 · 정지점 다시 계산) 같은 곡의 다음 → 이전 채보 → + 줄을 고른다.
    /// 목록 전체를 다시 만들지 않아 스크롤 위치가 그대로다. 같은 곡이라 미리 듣기는 끊기지 않는다.
    /// </summary>
    private void RemoveMyChartRow(int chartIndex, int group, int chartInGroup, List<string> remainingIds, int nextInGroup)
    {
        // 지금 고른 표시를 먼저 지운다 (정지점 번호가 다시 매겨지므로)
        isMoveSoundSuppressed = true;
        try
        {
            SetChosenStop(-1, false);

            Btn_MyChartItem row = myChartRows[chartIndex];
            myChartRows.RemoveAt(chartIndex);
            groupRows[group].RemoveAt(chartInGroup);
            groupChartIds[group] = remainingIds;
            if (hoveredRow == row) hoveredRow = null;
            if (deleteTargetRow == row) deleteTargetRow = null;
            // Destroy는 프레임 끝이라 먼저 꺼서 이번 프레임 레이아웃에서 뺀다
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);

            songGroupHeaders[group].Init(groupSongs[group], groupRows[group].Count);
            List<int> sizes = new List<int>();
            foreach (List<Btn_MyChartItem> rows in groupRows) sizes.Add(rows.Count);
            myChartNavigator = new MyChartListNavigator(sizes);

            int stop = nextInGroup >= 0 ? myChartNavigator.FirstStopOfGroup(group) + nextInGroup : myChartNavigator.AddRowOfGroup(group);
            LayoutRebuilder.ForceRebuildLayoutImmediate(myChartContent);
            ChooseStop(stop, "삭제 후 선택");
        }
        finally
        {
            isMoveSoundSuppressed = false;
        }
    }

    /// <summary>
    /// 채보 머리 한 줄: CUSTOM · 채보 이름(전광판) · 마지막 수정(updatedAt, 없으면 파일 수정 시각) · 레벨 숫자 · LEVEL.
    /// </summary>
    private void ShowMyChartHeader(ChartData chart)
    {
        myChartHeader.SetActive(chart != null);
        if (chart == null) return;

        myChartModifiedText.text = string.Format(GameConstants.SongSelect.MyChartModifiedFormat, ChartTimeRules.ToDisplay(ChartRepository.GetUpdatedAtUtc(chart)));
        myChartLevelText.text = chart.level.ToString();

        // 오른쪽 끝부터 LEVEL ← 레벨 숫자 ← 마지막 수정 순으로 붙이고, 남은 폭이 채보 이름 칸이다
        float right = -MyChartHeaderPadding;
        right = PlaceFromRight(myChartLevelLabelText, right) - MyChartLevelGap;
        right = PlaceFromRight(myChartLevelText, right) - MyChartModifiedGap;
        right = PlaceFromRight(myChartModifiedText, right) - MyChartNameGap;
        RectTransform name = (RectTransform)myChartNameMarquee.transform;
        name.offsetMax = new Vector2(right, name.offsetMax.y);
        myChartNameMarquee.SetText(chart.chartName);
    }

    /// <summary>오른쪽 기준 글자를 right 위치에 글자 폭만큼 두고, 그 왼쪽 끝을 돌려준다</summary>
    private static float PlaceFromRight(TMP_Text text, float right)
    {
        float width = text.GetPreferredValues(text.text).x;
        RectTransform rect = text.rectTransform;
        rect.anchoredPosition = new Vector2(right, rect.anchoredPosition.y);
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        return right - width;
    }

    // ───── 키 입력 ─────

    private void OnPrevChart(InputAction.CallbackContext context)
    {
        MoveChart(-1);
    }

    private void OnNextChart(InputAction.CallbackContext context)
    {
        MoveChart(1);
    }

    private void MoveChart(int direction)
    {
        if (IsShortcutBlocked) return;

        if (currentTab == ChartType.Official) MoveDifficulty(direction);
        else MoveMyChartGroup(direction);
    }

    private void OnSpeedUpStarted(InputAction.CallbackContext context) => PressSpeedKey(speedUpRepeat, 1);
    private void OnSpeedDownStarted(InputAction.CallbackContext context) => PressSpeedKey(speedDownRepeat, -1);
    private void OnSpeedUpCanceled(InputAction.CallbackContext context) => speedUpRepeat.Release();
    private void OnSpeedDownCanceled(InputAction.CallbackContext context) => speedDownRepeat.Release();

    /// <summary>배속 키를 누른 순간: 한 번 바꾸고 반복을 시작한다. 팝업이 열려 있거나 떠나는 중이면 무시한다 (반복도 시작하지 않는다)</summary>
    private void PressSpeedKey(KeyRepeat repeat, int delta)
    {
        if (IsShortcutBlocked) return;

        repeat.Press(Time.realtimeSinceStartupAsDouble);
        ChangeSpeed(delta);
    }

    /// <summary>
    /// 누르고 있는 배속 키의 반복 (매 프레임, 인게임과 같은 처리). 팝업이 열려 있거나 떠나는 중이면 반복 시각만 지나가고 배속은 바꾸지 않는다.
    /// </summary>
    private void UpdateSpeedRepeat()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        int down = speedDownRepeat.Tick(now);
        int up = speedUpRepeat.Tick(now);
        if (down + up == 0 || IsShortcutBlocked) return;
        ChangeSpeed(up - down);
    }

    /// <summary>배속 키 반복을 멈춘다 (입력을 끊을 때, 씬을 떠날 때)</summary>
    private void ReleaseSpeedKeys()
    {
        speedUpRepeat.Release();
        speedDownRepeat.Release();
    }

#if UNITY_EDITOR
    /// <summary>테스트 전용 (Unity 에디터): 배속 키를 누르고 있으면 true</summary>
    public bool TestIsSpeedKeyHeld(bool up) => (up ? speedUpRepeat : speedDownRepeat).IsHeld;
#endif

    /// <summary>
    /// 배속을 delta 단계(0.1배)만큼 올리거나 내린다 (2 / 1, 꾹 누르면 반복). 범위(1.0 ~ 8.0) 끝에서는 멈춘다.
    /// 인게임·에디터와 같은 ScrollSpeedRules로 정수 단계 계산을 한다.
    /// </summary>
    private void ChangeSpeed(int step)
    {
        if (step == 0 || IsShortcutBlocked) return;

        int next = ScrollSpeedRules.Step(speedSteps, step);
        if (next == speedSteps) return;

        speedSteps = next;
        SetSpeedText(ScrollMultiplier);
        PlayMoveSound();
    }

    private void SetSpeedText(float multiplier)
    {
        speedText.text = string.Format(CultureInfo.InvariantCulture, GameConstants.SongSelect.SpeedFormat, multiplier);
    }

    private void OnStartKey(InputAction.CallbackContext context)
    {
        if (IsShortcutBlocked) return;
        StartGame();
    }

    /// <summary>
    /// 키보드 단축키를 막아야 하면 true: 씬을 떠나는 중이거나 팝업이 열려 있을 때.
    /// </summary>
    private bool IsShortcutBlocked => isLeaving || (UIManager.HasInstance && GameManager.UI.HasOpenPopup) || (GameSceneManager.HasInstance && GameManager.Scene.IsLoading);

    /// <summary>
    /// 타이틀로 나간다 (ESC → SongSelectScene.OnBack).
    /// </summary>
    public void ExitToTitle()
    {
        if (isLeaving) return;

        if (GameManager.Scene.LoadWithLoading(GameConstants.Scenes.Title))
        {
            PlayClickSound();
            SetLeaving();
        }
    }

    // ───── 시작 ─────

    /// <summary>
    /// 고른 채보가 바뀌었을 때: 시작 버튼(이름 · 활성 · 폭), BPM, 난이도 줄, 기록 패널, 채보 머리 / 점선 새 채보 카드, 키 안내 줄을 다시 맞춘다.
    /// 나만의 채보 탭에서 + 줄을 고르면 채보 머리 + 기록 패널 대신 점선 카드 하나, 시작 버튼은 "새 채보 생성 / NEW".
    /// </summary>
    private void RefreshChosenChart()
    {
        bool addRow = IsNewChartRowChosen;
        startButton.interactable = !isLeaving && (ChosenChart != null || addRow);
        recordPanel.SetActive(!addRow);
        ShowRecord(ChosenChart);
        ApplyAccent();
        RefreshBpm();
        if (startLabelText != null) startLabelText.text = addRow ? GameConstants.SongSelect.NewChartStartLabel : GameConstants.SongSelect.StartLabel;
        if (startLabelEnText != null) startLabelEnText.text = addRow ? GameConstants.SongSelect.NewChartStartLabelEn : GameConstants.SongSelect.StartLabelEn;

        FitStartButton();
        RefreshEditButton();

        bool isOfficial = currentTab == ChartType.Official;
        difficultyKeys.SetActive(isOfficial);
        difficultyHeaderText.text = isOfficial ? GameConstants.SongSelect.DifficultyHeader
            : addRow ? GameConstants.SongSelect.NewChartHeader : GameConstants.SongSelect.MyChartHeader;
        if (!isOfficial)
        {
            ShowMyChartHeader(ChosenMyChart);
            newChartCard.gameObject.SetActive(addRow);
        }
        RefreshKeyGuide();
    }

    /// <summary>시작 버튼 폭을 글자 길이에 맞춘다 (최소 StartButtonMinWidth, 이름이 "새 채보 생성"이면 넓어진다)</summary>
    private void FitStartButton()
    {
        if (startLabelText == null || startLabelEnText == null) return;

        RectTransform rect = (RectTransform)startButton.transform;
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        float width = LayoutUtility.GetPreferredWidth(rect) + GameConstants.SongSelect.StartButtonPadding;
        rect.sizeDelta = new Vector2(Mathf.Max(GameConstants.SongSelect.StartButtonMinWidth, width), rect.sizeDelta.y);
    }

    /// <summary>
    /// 편집 버튼: 나만의 채보 탭에서 채보 줄을 골랐을 때만 보이고, 시작 버튼 왼쪽(간격 18)에 같은 높이로 둔다 (시작 버튼 폭은 글자에 맞춰 바뀐다).
    /// 시작 버튼과 같은 앵커(오른쪽 가운데) · 피벗(오른쪽)을 쓴다.
    /// </summary>
    private void RefreshEditButton()
    {
        if (editButton == null) return;

        bool shown = currentTab == ChartType.Custom && ChosenMyChart != null;
        editButton.SetShown(shown);
        if (!shown) return;

        RectTransform start = (RectTransform)startButton.transform;
        RectTransform edit = (RectTransform)editButton.transform;
        edit.anchoredPosition = new Vector2(start.anchoredPosition.x - start.sizeDelta.x - GameConstants.SongSelect.EditButtonGap, start.anchoredPosition.y);
        edit.sizeDelta = new Vector2(GameConstants.SongSelect.EditButtonWidth, start.sizeDelta.y);
    }

    /// <summary>편집 버튼 (확인용)</summary>
    public Btn_Edit EditButton => editButton;

    /// <summary>톱니 버튼 (확인용)</summary>
    public Btn_Settings SettingsButton => settingsButton;

    /// <summary>휴지통 버튼 (확인용)</summary>
    public Btn_DeleteChart DeleteChartButton => deleteChartButton;

    /// <summary>휴지통 버튼이 붙어 있는 채보 줄 (확인용, 숨김이면 null)</summary>
    public Btn_MyChartItem DeleteTargetRow => deleteTargetRow;

    /// <summary>
    /// 고른 채보로 인게임을 시작한다 (Enter, 시작 버튼). 나만의 채보 탭에서 + 줄을 골랐으면 새 채보 팝업을 연다. 고른 채보가 없으면 아무것도 하지 않는다.
    /// 결과 다시 하기와 같은 경로(InGameLauncher)로 들어가며, 일반 플레이라 그 안에서 마지막 배속과 마지막으로 플레이한 곡·채보·탭을 저장한다.
    /// </summary>
    private void StartGame()
    {
        if (IsNewChartRowChosen)
        {
            OpenNewChartPopup();
            return;
        }

        ChartData chart = ChosenChart;
        SongData song = CurrentSong;
        if (isLeaving || song == null || chart == null) return;

        InGameEntryData data = InGameLauncher.CreateNormalEntry(song.SongId, chart.chartId, currentTab, ScrollMultiplier);
        LogState("시작");
        if (InGameLauncher.Start(data))
        {
            // 인게임 시작은 클릭 소리 대신 시작 소리 (DJ 되감기, 이어지는 곡 로딩은 무음)
            if (SoundManager.HasInstance) GameManager.Sound.PlaySongSelectStart();
            SetLeaving();
        }
    }

    /// <summary>
    /// 씬 이동을 시작하면 입력과 버튼을 막아 중복 실행을 막는다.
    /// </summary>
    private void SetLeaving()
    {
        isLeaving = true;
        StopPreview(GameConstants.SongPreview.LeaveFadeOut);
        ReleaseSpeedKeys();
        officialTabButton.interactable = false;
        myChartTabButton.interactable = false;
        startButton.interactable = false;
        foreach (Btn_SongItem item in songItems) item.Button.interactable = false;
        foreach (Btn_Difficulty button in difficultyButtons) button.Button.interactable = false;
        foreach (Btn_MyChartItem item in myChartRows) item.Button.interactable = false;
        if (newChartRow != null && newChartRow.Button != null) newChartRow.Button.interactable = false;
        if (settingsButton != null) settingsButton.SetInteractable(false);
        if (editButton != null) editButton.SetInteractable(false);
        if (deleteChartButton != null) deleteChartButton.SetInteractable(false);
    }

    // ───── 스크롤 ─────

    private void ScrollSongListToShow(Btn_SongItem item)
    {
        if (!officialPanel.activeInHierarchy) return;
        ScrollToShow(songListScrollRect, songListContent, (RectTransform)item.transform);
    }

    /// <summary>고른 정지점이 보이게 스크롤한다. 곡 묶음의 첫 정지점이면 곡 머리 줄도 보이게 한다</summary>
    private void ScrollMyChartToShow(int stop)
    {
        MyChartStop value = myChartNavigator.Get(stop);
        GameObject target = StopTarget(stop);
        if (!myChartPanel.activeInHierarchy || value.Group < 0 || target == null) return;

        if (stop == myChartNavigator.FirstStopOfGroup(value.Group) && value.Group < songGroupHeaders.Count)
            ScrollToShow(myChartScrollRect, myChartContent, (RectTransform)songGroupHeaders[value.Group].transform);
        ScrollToShow(myChartScrollRect, myChartContent, (RectTransform)target.transform);
    }

    /// <summary>
    /// 항목이 Viewport 밖에 있으면 보이도록 목록을 스크롤한다.
    /// </summary>
    private void ScrollToShow(ScrollRect scrollRect, RectTransform content, RectTransform item)
    {
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        RectTransform viewport = scrollRect.viewport;
        item.GetWorldCorners(worldCorners);
        float itemBottom = viewport.InverseTransformPoint(worldCorners[0]).y;
        float itemTop = viewport.InverseTransformPoint(worldCorners[1]).y;
        Rect view = viewport.rect;

        Vector2 position = content.anchoredPosition;
        if (itemTop > view.yMax) position.y -= itemTop - view.yMax;
        else if (itemBottom < view.yMin) position.y += view.yMin - itemBottom;
        else return;

        scrollRect.StopMovement();
        content.anchoredPosition = position;
    }

    /// <summary>항목이 Viewport 안에 다 보이면 true (확인용)</summary>
    public bool IsVisibleInList(RectTransform item)
    {
        ScrollRect scrollRect = item.GetComponentInParent<ScrollRect>();
        if (scrollRect == null) return false;

        Canvas.ForceUpdateCanvases();
        RectTransform viewport = scrollRect.viewport;
        item.GetWorldCorners(worldCorners);
        float itemBottom = viewport.InverseTransformPoint(worldCorners[0]).y;
        float itemTop = viewport.InverseTransformPoint(worldCorners[1]).y;
        Rect view = viewport.rect;
        return itemTop <= view.yMax + 0.5f && itemBottom >= view.yMin - 0.5f;
    }

    // ───── 표시 ─────

    /// <summary>목록 위쪽 숫자: 공식 "01 / 08" (곡 순번), 나만의 채보 "곡 02 / 08 · 채보 5" (고른 곡 순번 / 전체 곡 수 · 전체 채보 수), + 줄이면 "곡 01 / 08 · 새 채보 생성". 곡이 없으면 숨긴다</summary>
    private void RefreshCounts()
    {
        if (songCountText != null)
        {
            int index = chosenItem != null ? songItems.IndexOf(chosenItem) + 1 : 0;
            songCountText.text = string.Format(GameConstants.SongSelect.SongCountFormat, index, songItems.Count);
        }
        if (myChartCountText != null)
        {
            myChartCountText.gameObject.SetActive(myChartNavigator.GroupCount > 0);
            MyChartStop stop = myChartNavigator.Get(chosenStop);
            myChartCountText.text = stop.IsAddRow
                ? FormatNewChartCount(stop.Group, myChartNavigator.GroupCount)
                : FormatMyChartCount(stop.Group, myChartNavigator.GroupCount, myChartNavigator.ChartCount);
        }
    }

    /// <summary>나만의 채보 탭 위쪽 숫자 (순수 함수): "곡 {고른 곡 순번:00} / {전체 곡:00} · 채보 {전체 채보}"</summary>
    public static string FormatMyChartCount(int chosenGroup, int groupCount, int chartCount)
    {
        return string.Format(GameConstants.SongSelect.MyChartCountFormat, Math.Max(0, chosenGroup + 1), groupCount, chartCount);
    }

    /// <summary>나만의 채보 탭에서 + 줄을 골랐을 때 위쪽 숫자 (순수 함수): "곡 {고른 곡 순번:00} / {전체 곡:00} · 새 채보 생성"</summary>
    public static string FormatNewChartCount(int chosenGroup, int groupCount)
    {
        return string.Format(GameConstants.SongSelect.NewChartCountFormat, Math.Max(0, chosenGroup + 1), groupCount);
    }

    private static ChartRecordData FindRecord(string chartId)
    {
        return PlayerDataManager.HasInstance ? GameManager.PlayerData.FindRecord(chartId) : null;
    }

    /// <summary>
    /// 기록 패널: 고른 채보(공식 난이도 / 나만의 채보)의 기록 (SongSelectRecordFormat). 난이도 색 칠은 ApplyAccent.
    /// 기록이 없으면 칸은 그대로 두고 NOT PLAYED · ― · "― / 최대 콤보" · 점선 빈칸으로 값만 바꾼다. 채보가 없으면(공식 채보 0개 곡) 모두 "―".
    /// </summary>
    private void ShowRecord(ChartData chart)
    {
        RecordTexts texts = SongSelectRecordFormat.Build(chart != null ? FindRecord(chart.chartId) : null);
        UITheme theme = UITheme.Current;
        bestScoreText.text = chart != null && !texts.HasRecord ? GameConstants.SongSelect.NotPlayed : texts.Score;
        bestScoreText.fontSize = texts.HasRecord ? GameConstants.SongSelect.ScoreFontSize : GameConstants.SongSelect.NotPlayedFontSize;
        rateText.text = texts.Rate;
        comboText.text = chart != null
            ? SongSelectRecordFormat.FormatComboOfMax(texts.Combo, chart.maxCombo, ColorUtility.ToHtmlStringRGB(theme.textMuted))
            : texts.Combo;
        UITextLevel valueLevel = texts.HasRecord ? UITextLevel.Primary : UITextLevel.Muted;
        UIThemePaint.Text(bestScoreText, texts.HasRecord ? UITextLevel.Primary : chart != null ? UITextLevel.Description : UITextLevel.Muted);
        UIThemePaint.Text(rateText, valueLevel);
        UIThemePaint.Text(comboText, valueLevel);
        recordRank.Show(texts.HasRecord, texts.Rank);
        recordFullCombo.SetFullCombo(texts.HasRecord && texts.IsFullCombo);
    }

    /// <summary>
    /// 강조 색을 한 번 정해(UITheme.GetChartAccent) 지금 탭의 모든 곳에 넘긴다 (11/25): 기록 패널 칠,
    /// 공식 = 고른 난이도 탭(위 줄 · 칠 · 레벨) + 고른 곡 줄(막대 · 바탕 · 고른 난이도 숫자 밑줄), 나만의 채보 = 채보 머리(위 줄 · 칠 · 레벨) + 고른 채보 줄(막대 · 바탕).
    /// </summary>
    private void ApplyAccent()
    {
        UITheme theme = UITheme.Current;
        ChartData chart = ChosenChart;
        Color accent = theme.GetChartAccent(currentTab, chart);
        recordTint.color = UITheme.WithAlpha(accent, chart != null ? theme.difficultyTintChosenAlpha : theme.difficultyTintAlpha);

        if (currentTab == ChartType.Official)
        {
            if (chosenDifficulty != null) chosenDifficulty.SetChosen(accent);
            if (chosenItem != null) chosenItem.SetAccent(chosenDifficulty != null ? chosenDifficulty.Difficulty : null, accent);
            return;
        }

        myChartHeaderTint.color = UITheme.WithAlpha(accent, theme.difficultyTintChosenAlpha);
        myChartTopLine.color = accent;
        myChartLevelText.color = accent;
        MyChartStop stop = myChartNavigator.Get(chosenStop);
        if (stop.Kind == MyChartStopKind.Chart && stop.ChartIndex >= 0 && stop.ChartIndex < myChartRows.Count) myChartRows[stop.ChartIndex].SetAccent(accent);
    }

    /// <summary>기록 패널 랭크 칸 · FC (확인용)</summary>
    public Img_Rank RecordRank => recordRank;
    public Img_FullCombo RecordFullCombo => recordFullCombo;

    /// <summary>
    /// 지금 선택 상태를 로그로 남긴다 (확인용).
    /// </summary>
    private void LogState(string reason)
    {
        ChartData chart = ChosenChart;
        Debug.Log($"{LogPrefix} {reason}: 곡={ChosenSongId}, 탭={currentTab}, 채보={(chart != null ? $"{chart.chartId}({chart.difficulty} Lv.{chart.level})" : "없음")}, " +
                  $"배속=x{ScrollMultiplier:0.0}, 시작 버튼={(startButton.interactable ? "활성" : "비활성")}", this);
    }
}
