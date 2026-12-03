using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 인게임 씬 진입점 (숏노트·롱노트 한 판). InGameScene.unity 루트의 "InGameScene" 오브젝트에 붙인다.
/// - 진입 데이터(곡·채보)로 채보를 불러와 노트 시간을 계산하고, 노래를 준비 시간 뒤에 예약 재생한다.
/// - 곡 시간은 GameManager.Sound.SongTime(DSP 기준). 판정은 NoteJudge, 점수는 ScoreCalculator가 맡는다.
/// - 곡 끝 → 결과 (12/3, 기획서 3-4 「곡 끝 → 결과」, GameConstants.InGameEnd · InGameEndTimeline): 모든 노트가 판정(친 판정 또는 놓침 MISS)되면
///   OnAllNotesJudged를 한 번 알리고, 그 곡 시간부터 지난 곡 시간(결과 대기 시간)으로 다음을 흘린다. 노래는 계속 흐르고, 일시정지 · 입력 · ESC는 받지 않는다.
///   모든 종류 0 ~ 0.4초 진행 시계 반짝, FC/AP는 같은 판정 순간 곡 끝 연출(ClearBanner)과 소리도 시작 (반짝은 배너 뒤, 연출은 사라지지 않고 남은 채로 암전에 덮인다)
///   → 암전 로딩(GameSceneManager.LoadWithFadeLoading, 열기 0.5초 화면 · 노래) 일반 2.5초 · FC/AP 3.5초 → 결과 씬 일반 3.0초 · FC/AP 4.0초.
///   종류는 판정 개수로 고른다 (ClearBannerRules: 전부 PERFECT면 AP, 아니고 MISS 0이면 FC). 테스트 · 자동 플레이는 배너 · 소리 없이 일반 시간.
///   암전 동안 화면은 갱신하고 입력은 막는다. 오버레이가 없거나 테스트 건너뛰기면 결과 시각에 바로 Load.
/// - 진행 시계 · 일시정지 메뉴 진행 바는 곡 시간 ÷ 마지막 노트 시각(InGameHudRules.ProgressRatio, 롱노트는 끝 시각), 마지막 노트 판정 순간 1로 고정.
/// - 테스트 플레이(진입 데이터에 TestPlayData)면 파일 대신 넘겨받은 채보를 쓰고, 시작 박 앞의 노트는 건너뛴다.
///   노래는 시작 위치 2초 전부터 들려준다.
/// - ESC(팝업이 없을 때 UIManager가 OnBack을 부름)나 창 포커스를 잃으면 일시정지 메뉴(Popup_Pause)를 연다.
///   ESC로 열 때만 일시정지 소리(SoundManager.PlayPause)를 노래를 멈춘 같은 프레임에 낸다 (자동 일시정지는 소리 없음, 11/29).
///   멈추면 노래·곡 시간·노트·놓침 MISS·라인 키·자동 플레이가 모두 멈추고, "계속"을 누르면 3초 카운트다운 뒤 멈춘 위치에서 이어진다.
///   재시작·나가기는 결과 씬을 거치지 않는다. 나가는 곳은 CreateReturnTarget()이 진입 데이터로 정한다 (곡 선택 / 테스트 플레이면 에디터).
/// - 롱노트 (롱노트 판정 세부 규칙): 키를 뗄 때 OnLaneReleased로 끝 판정을 낸다. 판정 글자는 숏노트와 롱노트 종합 판정 때만 띄우고,
///   롱노트 시작·유지 틱은 콤보만 올린다. 키음은 누를 때와 롱노트 끝 판정 때(뗄 때, 늦게 떼 자동 GOOD이 나는 순간) 낸다.
///   일시정지 중 뗀 것은 무시하고, 재개 카운트다운이 끝나는 순간 누르고 있던 롱노트의 키가 안 눌려 있으면 그 순간 뗀 것으로 본다.
/// - 자동 플레이(에디터의 자동 테스트, 테스트 플레이 전용): 노트 시간마다 키 입력과 같은 경로(OnLanePressed)로 판정·키음을 내고
///   라인 빛남을 짧게 켰다 끈다. 롱노트는 시작 시각에 누르고 끝 시각에 뗀다(OnLaneReleased, 누르는 동안 빛남 유지).
///   자동 플레이 중에는 사용자의 라인 키를 무시한다 (ESC 일시정지는 그대로).
///   일반 플레이(곡 선택에서 들어옴)는 진입 데이터에 testPlay가 없어 자동 플레이를 켤 수 없다.
/// - F5(Gameplay/Restart): 확인 없이 즉시 다시 하기 (일시정지 메뉴 재시작과 같은 경로, QuickRestartRules). 일시정지 메뉴가 맨 위일 때도 받는다.
///   재시작은 암전 로딩을 쓴다 (11/28, Restart): 덮기 0.5초 → 검은 화면(불러오기 · 덮기 끝부터 최소 0.4초) → 걷기 0.45초 → 새 판 OnEnter.
/// - 배속: 1 / 2 키(Gameplay/SpeedDown·SpeedUp)로 플레이 중에도 0.1배씩 바꾼다 (누르고 있으면 0.4초 뒤부터 0.08초마다 반복).
///   팝업(일시정지·확인)이 열려 있으면 받지 않고, 재개 카운트다운 중에는 받는다. 바꾼 배속은 진입 데이터(entry.scrollMultiplier)에 남겨
///   재시작·다시 하기·곡 선택·에디터 복귀로 이어 넘긴다 (싱글톤에 남기지 않는다).
///   일반 플레이를 떠날 때(결과·재시작·나가기)는 그 배속을 PlayerData.json의 마지막 배속으로도 저장한다 (판 도중 키를 누를 때는 쓰지 않는다).
/// - 배경 (기획서 3-4 「배경 · BGA (11/19)」): 판 시작 때 Canvas_InGameBackground에 곡 일러스트(BGA 자리 포함)와 저장된 밝기를 한 번 넣는다.
///   PgUp(Gameplay/BackgroundBrighter)·PgDn(Gameplay/BackgroundDarker)로 0 · 25 · 50 · 75 · 100% 한 단계씩 바꾼다 (꾹 누르기 반복 없음, 끝값에서 그대로).
///   플레이 중·재개 카운트다운 중·결과 대기 중에 받고, 팝업(일시정지·확인)이 열려 있으면 무시한다. 바꿀 때마다 PlayerData.json에 저장한다 (일반·테스트 플레이 같은 값).
/// - 곡 정보 3줄 BPM: 지금 곡 시간 위치의 BPM(TimingMap)을 매 프레임 넘기고, Canvas_InGame이 값이 바뀔 때만 글자를 바꾼다.
/// - 판정 오프셋(설정): 판이 시작될 때 GameManager.Settings.OffsetMs를 한 번 읽어(appliedOffsetMs) 곡 offset에 더해 TimingMap을 만든다.
///   노트 시간 전체(화면·판정·롱노트 틱·MISS·테스트 플레이 시작 위치)가 함께 움직이고 입력 시각은 그대로다. + = 노트를 늦게, - = 빠르게.
///   일시정지 중 설정 창에서 바꾸고 닫으면 재시작을 묻는다 (OnSettingsClosed). 에디터 재생·메트로놈에는 적용하지 않는다.
/// - 마디선(MeasureLineLayer, 기획서 3-4): NoteLayer.Init 다음에 Init하고, 매 프레임 노트와 같은 곡 시간으로 Refresh한다.
/// - 시작 메트로놈(기획서 3-4, CountInRules): 0박부터 플레이하면(일반 플레이는 항상, 테스트 플레이는 시작 박이 0박일 때만) 판을 −1마디부터 시작하고
///   −4·−3·−2·−1박에 에디터 메트로놈 박 소리를 ScheduleSfx로 예약한다 (곡 offset만 반영, 판정 오프셋 제외).
///   −1마디에는 마디선을 그리지 않는다 (판정선 위에서 0박 선이 내려온다).
///   판 시작·재시작(일시정지 메뉴, F5)·자동 플레이에서 울리고, 일시정지·재시작·나가기 때 아직 안 울린 클릭은 취소한다 (재개해도 다시 예약하지 않는다).
/// - 판정 이펙트 R2 (11/20, HitFxPool): 판정 결과마다 HitFxRules로 터뜨릴지 고른다 (MISS 없음, 롱노트는 머리 · 유지 틱 · 꼬리).
///   곡 시간으로 Tick하므로 일시정지 중에는 멈춘다.
/// - 입장 연출 (12/3, 기획서 3-4 「입장 연출」 · InGameIntroTimeline): Init 끝에 기어 바탕 · 판정선 · 양옆 틀 · 판정선 마름모 · 키 칸 · 카드 3장을 숨겨 두고
///   (곡 로딩 · 재시작 암전이 걷히는 동안 배경만 보임), OnEnter부터 1.3초(실제 시간, 곡 시간 밖) 동안 펼친 뒤 BeginPlay에서 판을 시작한다.
///   노래 예약 · 메트로놈 클릭 예약 · 입력 켜기 · isPlaying은 BeginPlay로 옮겼다 (시작 지연 · 음원 시작 위치 계산은 Init 그대로라 0박까지의 박자 · 시간이 같다).
///   연출 중에는 노트 · 마디선을 갱신하지 않고, 라인 키 · ESC · F5 · 배속 · 밝기를 받지 않으며, 창 포커스를 잃어도 일시정지하지 않는다.
///   일반 플레이 · 다시 하기(F5 · 일시정지 재시작 · 결과 다시 하기) · 테스트 플레이(중간 시작 포함) 모두 보여 주고, 일시정지 후 이어 하기에는 없다.
/// - 메트로놈 펄스: 곡 시간이 클릭 시각(countInClickTimes 중 예약한 것)을 지나는 프레임부터 0.3초 동안 판정선 양옆 마름모가 1.25배로 뛰고 흰 테두리가 퍼진다.
///   일시정지로 취소한 클릭은 펄스도 없다.
/// - 씬을 직접 실행하면(진입 데이터 없음) 인스펙터의 테스트 값으로 시작한다.
/// </summary>
public class InGameScene : SceneBase
{
    [Header("화면")]
    [SerializeField] private GearView gear;
    [SerializeField] private NoteLayer noteLayer;
    [Tooltip("판정 이펙트 풀 (Gear/HitFx). GearView 다음에 Init하고 같은 곡 시간으로 Tick한다")]
    [SerializeField] private HitFxPool hitFx;
    [Tooltip("마디선 (Gear/MeasureLines). NoteLayer 다음에 Init하고 같은 곡 시간으로 Refresh한다")]
    [SerializeField] private MeasureLineLayer measureLineLayer;
    [SerializeField] private InGameInput input;
    [SerializeField] private Canvas_InGame canvas;
    [SerializeField] private Popup_Pause pausePopup;

    [Header("⑨ 배경 (Canvas_InGameBackground: 검은 바탕 → 곡 일러스트(BGA 자리) → 검은 덮개, 기어 뒤)")]
    [SerializeField] private Canvas_InGameBackground background;

    /// <summary>배경 (확인용)</summary>
    public Canvas_InGameBackground Background => background;

    [Header("배경 밝기 키 (입력 에셋 Gameplay/BackgroundBrighter = Page Up, Gameplay/BackgroundDarker = Page Down)")]
    [SerializeField] private InputActionReference brightnessUpAction;
    [SerializeField] private InputActionReference brightnessDownAction;

    [Header("배속 키 (입력 에셋 Gameplay/SpeedDown = 1, Gameplay/SpeedUp = 2)")]
    [SerializeField] private InputActionReference speedDownAction;
    [SerializeField] private InputActionReference speedUpAction;

    [Header("즉시 다시 하기 키 (입력 에셋 Gameplay/Restart = F5)")]
    [SerializeField] private InputActionReference restartAction;

    [Header("소리")]
    [Tooltip("라인 키를 누를 때마다 내는 키음 (NoteSFX). 판정과 상관없이 누를 때마다 난다")]
    [SerializeField] private AudioClip keySound;

    [Header("판정 범위 (±ms, 기획서 잠정치)")]
    [SerializeField] private JudgeWindows judgeWindows = new JudgeWindows();

    [Header("테스트 값 (씬을 직접 실행해 진입 데이터가 없을 때)")]
    [SerializeField] private string testSongId = "critical_velocity";
    [Tooltip("비어 있으면 그 곡의 첫 채보")]
    [SerializeField] private string testChartId = "";
    [SerializeField] private ChartType testChartType = ChartType.Custom;

#if UNITY_EDITOR
    [Header("확인용 (Unity 에디터 전용, 빌드에 포함되지 않음)")]
    [Tooltip("개발용 F1 패널 (빛기둥·키음 끄기). EditorOnly 오브젝트라 빌드에서 빠진다")]
    [SerializeField] private Canvas_InGameDebug debugPanel;
    [Tooltip("켜면 진입 데이터와 상관없이 자동 플레이로 시작한다 (싱크·점수 검증용). 씬에는 꺼 둔 채로 저장한다")]
    [SerializeField] private bool autoPlay;
#endif

    private readonly List<JudgeResult> timeoutResults = new List<JudgeResult>();

    // 배속 키 반복 (누른 순간 한 번, 0.4초 뒤부터 0.08초마다)
    private readonly KeyRepeat speedDownRepeat = new KeyRepeat(GameConstants.Play.SpeedKeyRepeatDelaySeconds, GameConstants.Play.SpeedKeyRepeatIntervalSeconds);
    private readonly KeyRepeat speedUpRepeat = new KeyRepeat(GameConstants.Play.SpeedKeyRepeatDelaySeconds, GameConstants.Play.SpeedKeyRepeatIntervalSeconds);
    private bool isSpeedInputEnabled;
    private bool isBrightnessInputEnabled;

    /// <summary>지금 배경 밝기 (%). 판 시작 때 PlayerData.json의 마지막 밝기를 읽는다</summary>
    private int backgroundBrightness = GameConstants.Play.DefaultBackgroundBrightness;

    /// <summary>지금 배경 밝기 (%, 확인용)</summary>
    public int BackgroundBrightness => backgroundBrightness;
    private bool isRestartInputEnabled;
    private readonly List<JudgeResult> releaseResults = new List<JudgeResult>();

    /// <summary>재개할 때 라인 키가 눌려 있는지 묻는 함수 (한 번만 만들어 둔다)</summary>
    private System.Func<int, bool> isLaneHeldForResume;

    private InGameEntryData entry;
    private SongData song;
    private ChartData chart;

    /// <summary>
    /// 채보 timingPoints와 (곡 offset + 사용자 판정 오프셋)으로 만든 박 ↔ 시간 변환. TryLoad에서 만든다.
    /// 인게임의 박 → 시간 변환(노트·롱노트 끝·유지 틱·테스트 플레이 시작 위치)은 모두 이것 하나를 쓴다.
    /// </summary>
    private TimingMap timing;

    /// <summary>
    /// 이번 판에 적용한 사용자 판정 오프셋 (ms). 판이 시작될 때(TryLoad) GameManager.Settings.OffsetMs를 한 번 읽어 둔다.
    /// 플레이 중에는 노트 시간을 다시 계산하지 않는다 (일시정지 중 바꾸면 설정 창을 닫을 때 재시작을 묻는다).
    /// </summary>
    private int appliedOffsetMs;

    /// <summary>설정 창 Closed를 구독 중이면 true</summary>
    private bool isSettingsClosedSubscribed;

    /// <summary>곡 시간 → 스크롤 거리 (노트 높이 계산용). 지금은 배속 구간이 없다</summary>
    private ScrollMap scrollMap;
    private NoteJudge judge;
    private ScoreCalculator score;
    private double startDelaySeconds;
    private double musicStartPosition;

    /// <summary>이번 판이 시작 메트로놈(−1마디 시작 + 클릭 4번)을 쓰면 true (CountInRules.UsesCountIn)</summary>
    private bool usesCountIn;
    /// <summary>시작 메트로놈 클릭 곡 시간 (초). 쓰지 않으면 빈 배열</summary>
    private double[] countInClickTimes = new double[0];
    /// <summary>OnEnter에서 예약한 클릭의 DSP 시각 (확인용)</summary>
    private readonly List<double> countInClickDspTimes = new List<double>();
    /// <summary>시작 메트로놈 클릭 소리 (에디터 메트로놈 박 소리와 같은 코드로 만든다. OnDestroy에서 지운다)</summary>
    private AudioClip countInClick;

    /// <summary>이번 판이 시작 메트로놈을 쓰면 true (확인용)</summary>
    public bool UsesCountIn => usesCountIn;
    /// <summary>시작 메트로놈 클릭 곡 시간 (확인용)</summary>
    public IReadOnlyList<double> CountInClickSongTimes => countInClickTimes;
    /// <summary>OnEnter에서 예약한 클릭의 DSP 시각 (확인용)</summary>
    public IReadOnlyList<double> CountInClickDspTimes => countInClickDspTimes;
    /// <summary>노래 시작 지연 (곡 시간 초, 확인용)</summary>
    public double StartDelaySeconds => startDelaySeconds;

    /// <summary>음원 시작 위치 (초, 확인용)</summary>
    public double MusicStartPosition => musicStartPosition;

    // ───── 입장 연출 ─────

    /// <summary>입장 연출 중이면 true (OnEnter ~ BeginPlay)</summary>
    private bool isIntroPlaying;
    /// <summary>입장 연출 시작 시각 (Time.unscaledTimeAsDouble, OnEnter)</summary>
    private double introStartRealtime;
    /// <summary>BeginPlay를 부른 순간의 연출 경과 (실제 초, 연출 없이 시작하면 0. 아직이면 음수)</summary>
    private double introElapsedAtBegin = -1;
    /// <summary>BeginPlay를 부른 순간의 dspTime · 곡 시간 (확인용)</summary>
    private double beginPlayDsp = -1;
    private double beginPlaySongTime;
    /// <summary>입장 연출 중 막은 입력 (확인용 로그: "ESC", "F5" …)</summary>
    private readonly List<string> introBlockedInputs = new List<string>();

    /// <summary>메트로놈 펄스를 낼 클릭 곡 시간 (예약한 클릭만, 일시정지로 취소하면 남은 것을 뺀다)</summary>
    private readonly List<double> pulseClickTimes = new List<double>();
    /// <summary>지금 펄스 중인 클릭 번호 (pulseClickTimes 기준, 없으면 −1)</summary>
    private int pulseClickIndex = -1;
    /// <summary>펄스가 시작된 곡 시간 (클릭마다, 확인용)</summary>
    private readonly List<double> pulseStartSongTimes = new List<double>();

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 전용 (Unity 에디터): true면 입장 연출 없이 Init에서 바로 최종 상태로 두고 OnEnter에서 바로 판을 시작한다 (연출 전과 같은 동작).
    /// TestSpeedRunCallback이 다른 Skip 스위치와 같이 켜고, 입장 연출 테스트만 끈다. 빌드에서는 항상 연출한다.
    /// </summary>
    public static bool SkipInGameIntroForTests;
#endif

    private static bool IsIntroSkippedForTests
    {
        get
        {
#if UNITY_EDITOR
            return SkipInGameIntroForTests;
#else
            return false;
#endif
        }
    }

    /// <summary>입장 연출 중이면 true (확인용)</summary>
    public bool IsIntroPlaying => isIntroPlaying;
    /// <summary>판을 시작했으면 true (확인용, BeginPlay 뒤)</summary>
    public bool IsPlayBegun => beginPlayDsp >= 0;
    /// <summary>BeginPlay 순간의 연출 경과 (실제 초, 확인용)</summary>
    public double IntroElapsedAtBegin => introElapsedAtBegin;
    /// <summary>BeginPlay 순간의 dspTime (확인용, 아직이면 음수)</summary>
    public double BeginPlayDsp => beginPlayDsp;
    /// <summary>BeginPlay 순간 노래를 예약한 뒤의 곡 시간 (확인용)</summary>
    public double BeginPlaySongTime => beginPlaySongTime;
    /// <summary>입장 연출 중 막은 입력 (확인용)</summary>
    public IReadOnlyList<string> IntroBlockedInputs => introBlockedInputs;
    /// <summary>메트로놈 펄스가 시작된 곡 시간 (클릭마다, 확인용)</summary>
    public IReadOnlyList<double> PulseStartSongTimes => pulseStartSongTimes;
    /// <summary>메트로놈 펄스를 낼 클릭 곡 시간 (확인용)</summary>
    public IReadOnlyList<double> PulseClickSongTimes => pulseClickTimes;
    /// <summary>모든 노트가 판정된 곡 시간 (결과까지 기다리는 기준). 아직이면 음수</summary>
    private double allJudgedSongTime = -1;
    /// <summary>모든 노트가 판정돼 결과로 넘어가기를 기다리는 중이면 true</summary>
    private bool isWaitingResult;
    /// <summary>결과로 넘어간 순간의 "모든 노트 판정 뒤 곡 시간" (초, 확인용 로그·테스트). 암전 로딩이면 암전을 시작한 순간</summary>
    private double finishedAfterJudged = -1;
    /// <summary>모든 노트가 판정된 unscaled 시각 (암전 로딩 단계 로그의 기준 0초)</summary>
    private double allJudgedRealtime = -1;
    /// <summary>암전 로딩을 한 번 시도했으면 true (오버레이가 없거나 테스트 건너뛰기면 결과 시각 3.0 · FC/AP 4.0초에 바로 Load)</summary>
    private bool isFadeTried;
    /// <summary>암전 로딩으로 결과에 가는 중이면 true (2.5초 · FC/AP 3.5초 ~ 씬 교체). 화면은 계속 갱신하고 입력만 막는다</summary>
    private bool isFadingToResult;
    /// <summary>곡 끝 연출 종류 (모든 노트 판정 순간 정한다, 그 전은 None). 결과 · 암전 시각과 배너를 정한다</summary>
    private ClearType endClearType = ClearType.None;
    /// <summary>FC/AP 배너 · 소리를 시작했으면 true (판정 순간 프레임에 한 번)</summary>
    private bool isClearBannerStarted;
    /// <summary>FC/AP 배너 · 소리를 시작한 판정 뒤 곡 시간 (초, 확인용, 아직이면 음수)</summary>
    private double clearBannerStartedAfter = -1;
    /// <summary>진행률 기준 = 마지막 노트 시각 (초, 곡 시간, 채보를 불러올 때 한 번 InGameHudRules.LastNoteTime)</summary>
    private double lastNoteTime;

    /// <summary>곡 끝 연출 종류 (확인용)</summary>
    public ClearType EndClearType => endClearType;
    /// <summary>FC/AP 배너 · 소리를 시작한 판정 뒤 곡 시간 (초, 확인용, 아직이면 음수)</summary>
    public double ClearBannerStartedAfter => clearBannerStartedAfter;
    /// <summary>진행률 기준 마지막 노트 시각 (초, 확인용)</summary>
    public double LastNoteTime => lastNoteTime;
    /// <summary>모든 노트가 판정된 곡 시간 (확인용, 아직이면 음수)</summary>
    public double AllJudgedSongTime => allJudgedSongTime;
    /// <summary>지금 진행률 (진행 시계 · 일시정지 진행 바 공통, 확인용)</summary>
    public float CurrentProgressRatio => ProgressAt(GameManager.Sound.SongTime);

    /// <summary>암전 로딩으로 결과에 가는 중이면 true (확인용)</summary>
    public bool IsFadingToResult => isFadingToResult;

    /// <summary>모든 노트가 판정된 unscaled 시각 (확인용, 아직이면 음수)</summary>
    public double AllJudgedRealtime => allJudgedRealtime;
#if UNITY_EDITOR
    // 싱크 진단 (Unity 에디터 전용): 곡 시간과 실제 음원 재생 위치의 차이
    private double maxSyncErrorSeconds;
    private double nextSyncWarningRealtime;
#endif

    /// <summary>
    /// 모든 노트가 판정된 순간 한 번 알린다 (결과로 넘어가기 일반 3초 · FC/AP 4초 전).
    /// </summary>
    public event System.Action OnAllNotesJudged;

    /// <summary>판정 이펙트 풀 (확인용)</summary>
    public HitFxPool HitFx => hitFx;

    /// <summary>기어 (확인용)</summary>
    public GearView Gear => gear;

    /// <summary>다시 하기로 들어온 판이면 true (확인용)</summary>
    public bool IsRetryEntry => entry != null && entry.isRetry;
    private bool isReady;
    private bool isPlaying;
    private bool isFinished;
    /// <summary>일시정지 메뉴가 열렸거나 재개 카운트다운 중이면 true (Update와 라인 키를 멈춘다)</summary>
    private bool isPaused;
    private Coroutine countdownRoutine;
    /// <summary>자동 플레이 중이면 true (테스트 플레이의 autoPlay, 또는 Unity 에디터의 확인용 토글)</summary>
    private bool isAutoPlay;
    /// <summary>자동 플레이가 켠 라인 빛남을 끌 시각 (realtime, 0이면 꺼져 있음)</summary>
    private readonly double[] autoGlowOffAt = new double[GameConstants.Editor.LaneCount];

    /// <summary>
    /// 한 판의 프레임 시간 (플레이 중·일시정지 아님인 프레임만, 시작 직후 첫 프레임 제외). 결과로 가기 전에 평균·최저 fps를 로그로 남긴다 (빌드 Player.log 포함)
    /// </summary>
    private readonly FrameTimeStats frameStats = new FrameTimeStats();
    private bool skipNextFrameSample;

    /// <summary>
    /// 한 판의 롱노트 끝 판정 통계 (플레이테스트용). 결과로 가기 전에 fps 로그와 같은 곳에서 한 줄로 남긴다 (빌드 Player.log 포함, 테스트·자동 플레이도)
    /// </summary>
    private readonly LongReleaseStats longReleaseStats = new LongReleaseStats(GameConstants.Play.LongReleaseMs, GameConstants.Play.DefaultPerfectMs);

    /// <summary>롱노트 끝 판정 키음을 낸 수 (확인용)</summary>
    private int longEndKeySoundCount;

    // 판정 오차 기록 (키로 친 판정만)
    private int hitCount;
    private double hitErrorSumMs;
    private double hitErrorMaxMs;

    /// <summary>테스트 플레이 중이면 true</summary>
    private bool IsTestPlay => entry != null && entry.testPlay != null;

    /// <summary>
    /// 진입 데이터로 곡과 채보를 준비해 판정·점수·화면을 만든다. 실패하면 안내를 띄우고 시작하지 않는다.
    /// </summary>
    protected override IEnumerator Init()
    {
        isReady = false;

        if (gear == null || noteLayer == null || measureLineLayer == null || input == null || canvas == null || pausePopup == null)
        {
            Debug.LogError("[InGameScene] gear, noteLayer, measureLineLayer, input, canvas, pausePopup 중 연결되지 않은 것이 있습니다.", this);
            yield break;
        }

        isPaused = false;
        countdownRoutine = null;
        pausePopup.Init(OnClickResume, OnClickRestart, OnClickExit, restartAction);

        entry = GameManager.Scene.TakeSceneData<InGameEntryData>() ?? CreateTestEntry();
        if (entry.mode == InGameMode.TestPlay && entry.testPlay == null)
            Debug.LogWarning("[InGameScene] 테스트 플레이 모드인데 TestPlayData가 없어 보통 플레이로 시작합니다.", this);

        if (!TryLoad(out string error))
        {
            Debug.LogError($"[InGameScene] 플레이를 시작할 수 없습니다: {error}", this);
            canvas.ShowMessage($"채보를 불러오지 못했습니다\n{error}");
            yield break;
        }

        List<PlayNote> notes = BuildNotes(out int longCount, out int skippedBefore);

        judge = new NoteJudge(notes, GameConstants.Editor.LaneCount, judgeWindows);
        score = new ScoreCalculator(judge.TotalCount, judge.TotalTicks);
        if (isLaneHeldForResume == null) isLaneHeldForResume = IsLaneHeldForResume;

        double firstNoteTime = judge.TotalCount > 0 ? judge.Notes[0].Time : 0;
        // 시작 메트로놈: 클릭은 노래에 맞추므로 곡 offset만으로 만든 TimingMap을 쓴다 (판정 오프셋 제외)
        usesCountIn = CountInRules.UsesCountIn(entry);
        TimingMap songTiming = usesCountIn ? TimingMap.FromChart(chart, song.OffsetMs) : null;
        countInClickTimes = usesCountIn ? CountInRules.GetClickTimes(songTiming) : new double[0];
        if (IsTestPlay)
        {
            double startTime = timing.BeatToSeconds(entry.testPlay.startBeat);
            TestPlayRules.MusicStart start = usesCountIn
                ? TestPlayRules.GetMusicStart(startTime, CountInRules.GetTestPlayLeadIn(songTiming, startTime))
                : TestPlayRules.GetMusicStart(startTime);
            musicStartPosition = start.StartPositionSeconds;
            startDelaySeconds = start.DelaySeconds;
        }
        else
        {
            musicStartPosition = 0;
            startDelaySeconds = CountInRules.GetNormalStartDelay(firstNoteTime);
            if (usesCountIn) startDelaySeconds = CountInRules.GetStartDelay(songTiming, startDelaySeconds);
        }
        allJudgedSongTime = -1;
        allJudgedRealtime = -1;
        isFadeTried = false;
        isFadingToResult = false;
        endClearType = ClearType.None;
        isClearBannerStarted = false;
        clearBannerStartedAfter = -1;
        lastNoteTime = InGameHudRules.LastNoteTime(judge.Notes);
        frameStats.Reset();
        longReleaseStats.Reset();
        skipNextFrameSample = true;
        isWaitingResult = false;
#if UNITY_EDITOR
        maxSyncErrorSeconds = 0;
        nextSyncWarningRealtime = 0;
#endif

        // 배경: 판 시작 때 한 번 곡 일러스트(BGA 자리)와 저장된 밝기를 넣는다 (재시작은 씬을 다시 불러와 여기서 다시 한 번)
        backgroundBrightness = PlayerDataManager.HasInstance ? GameManager.PlayerData.LastBackgroundBrightness : BackgroundBrightnessRules.Default;
        if (background != null) background.Init(song, backgroundBrightness);
        gear.Init();
        if (hitFx != null) hitFx.Init(gear);
        else Debug.LogWarning("[InGameScene] hitFx(HitFxPool)가 연결되지 않아 판정 이펙트가 없습니다.", this);
#if UNITY_EDITOR
        if (debugPanel != null) debugPanel.Init(gear);
#endif
        scrollMap = new ScrollMap();
        noteLayer.Init(gear, judge, scrollMap, entry.scrollMultiplier);
        // 마디선: 0박(테스트 플레이는 시작 박)부터 마지막 노트가 든 마디의 끝까지 4박마다. 시작 메트로놈(−1마디)에는 그리지 않는다.
        // 노트와 같은 TimingMap·ScrollMap·낙하 속도를 쓴다
        float measureStartBeat = IsTestPlay ? entry.testPlay.startBeat : 0f;
        measureLineLayer.Init(gear, noteLayer, scrollMap,
            MeasureLineRules.GetMeasureTimes(timing, MeasureLineRules.GetLastBeat(chart.notes), measureStartBeat));
        isAutoPlay = IsTestPlay && entry.testPlay.autoPlay;
#if UNITY_EDITOR
        if (autoPlay) isAutoPlay = true;
#endif
        System.Array.Clear(autoGlowOffAt, 0, autoGlowOffAt.Length);

        input.Init(OnUserLanePressed, OnUserLaneReleased, OnUserLaneHeld);
        gear.SetKeyLabels(input.GetLaneKeyLabels());
        // 채보 종류는 채보 데이터(type)로 정한다 (테스트 플레이·자동 플레이도 같은 규칙). 모르는 값이면 나만의 채보로 본다
        ChartType chartType = ChartData.TryParseType(chart.type, out ChartType parsedType) ? parsedType : ChartType.Custom;
        SpeedBrightnessKeys cardKeys = new SpeedBrightnessKeys(
            KeyGuideBar.GetKeyText(speedDownAction != null ? speedDownAction.action : null, GameConstants.Play.SpeedDownKeyFallback),
            KeyGuideBar.GetKeyText(speedUpAction != null ? speedUpAction.action : null, GameConstants.Play.SpeedUpKeyFallback),
            KeyGuideBar.GetKeyText(brightnessDownAction != null ? brightnessDownAction.action : null, GameConstants.Play.BrightnessDownKeyFallback),
            KeyGuideBar.GetKeyText(brightnessUpAction != null ? brightnessUpAction.action : null, GameConstants.Play.BrightnessUpKeyFallback));
        float startBpm = timing.BpmAt(IsTestPlay ? entry.testPlay.startBeat : 0f);
        canvas.Init(song.Title, song.Cover, chartType, chart.difficulty, chart.chartName, chart.level, IsTestPlay, isAutoPlay, noteLayer.ScrollMultiplier,
            backgroundBrightness, startBpm, cardKeys, score);
        pausePopup.SetSong(song.Title, song.Cover,
            InGameHudRules.BuildSongInfo(chartType, chart.difficulty, chart.chartName, chart.level, IsTestPlay, isAutoPlay), IsTestPlay);
        entry.scrollMultiplier = noteLayer.ScrollMultiplier;

        Debug.Log($"[InGameScene] 시작{(IsTestPlay ? " (테스트 플레이)" : "")}{(isAutoPlay ? " (자동 플레이)" : "")}: songId={song.SongId}, chartId={chart.chartId ?? "(저장 안 한 새 채보)"}, " +
                  $"노트 {judge.TotalCount}개 (롱노트 {longCount}개, 유지 틱 {judge.TotalTicks}개 → 가능한 최대 콤보 {score.MaxPossibleCombo})" +
                  $"{(IsTestPlay ? $" (시작 {entry.testPlay.startBeat}박 앞 {skippedBefore}개 제외)" : "")}, " +
                  $"bpm={timing.BpmAt(0)} (BPM 구간 {timing.PointCount}개), offsetMs={timing.OffsetMs} (곡 {song.OffsetMs} + 사용자 판정 오프셋 {appliedOffsetMs:+0;-0;0}), 음원 시작 위치 {musicStartPosition:0.###}초, 시작 지연 {startDelaySeconds:0.###}초, " +
                  $"시작 메트로놈 {(usesCountIn ? "클릭 " + FormatTimes(countInClickTimes) + "초" : "없음")}, " +
                  $"첫 노트 {firstNoteTime:0.###}초, 노트 풀 {noteLayer.PooledCount}개 (롱노트 {noteLayer.PooledLongCount}개), 마디선 {measureLineLayer.LineCount}개 (풀 {measureLineLayer.PooledCount}개), " +
                  $"배속 x{noteLayer.ScrollMultiplier:0.0} → 낙하 속도 {noteLayer.ScrollSpeed:0.###}유닛/초 (1.0배 {noteLayer.BaseScrollSpeed:0.###}유닛/초 = 화면 위 끝~판정선 {gear.ScreenTopY - gear.JudgeLineY:0.###}유닛 ÷ {GameConstants.Play.BaseVisibleSeconds}초)", this);

        // 입장 연출: 숨긴 상태(0초)로 두어 곡 로딩 · 재시작 암전이 걷히는 동안 배경만 보이게 한다. 테스트 건너뛰기면 최종 상태 그대로
        isIntroPlaying = false;
        introElapsedAtBegin = -1;
        beginPlayDsp = -1;
        introBlockedInputs.Clear();
        pulseClickTimes.Clear();
        pulseStartSongTimes.Clear();
        pulseClickIndex = -1;
        if (IsIntroSkippedForTests)
        {
            gear.ApplyIntro(GameConstants.InGameIntro.TotalSeconds);
            canvas.ApplyIntro(GameConstants.InGameIntro.TotalSeconds);
        }
        else
        {
            gear.ApplyIntro(0f);
            canvas.PrepareIntro();
        }

        isReady = true;
    }

    /// <summary>
    /// 곡 로딩 · 재시작 암전이 다 걷힌 뒤: 남은 예약 효과음을 지우고 입장 연출(1.3초)을 시작한다. 연출이 끝나면 Update가 BeginPlay를 부른다.
    /// 테스트 건너뛰기(SkipInGameIntroForTests)면 바로 BeginPlay (연출 전과 같은 동작).
    /// </summary>
    protected override void OnEnter()
    {
        if (!isReady) return;

        // 앞 씬(에디터 메트로놈 등)이 예약해 둔 효과음이 남아 울리지 않게 모두 취소한다
        GameManager.Sound.CancelScheduledSfx();
        SubscribeSettingsClosed();

        if (IsIntroSkippedForTests)
        {
            BeginPlay(0);
            return;
        }

        isIntroPlaying = true;
        introStartRealtime = Time.unscaledTimeAsDouble;
        Debug.Log($"[InGameScene] 입장 연출 시작 ({GameConstants.InGameIntro.TotalSeconds}초){(IsRetryEntry ? " (다시 하기)" : "")}{(IsTestPlay ? " (테스트 플레이)" : "")}", this);
    }

    /// <summary>
    /// 입장 연출 한 프레임: 경과 시간으로 기어 · 카드를 맞추고, 1.3초가 되면 최종 상태로 두고 판을 시작한다.
    /// </summary>
    private void UpdateIntro()
    {
        double elapsed = Time.unscaledTimeAsDouble - introStartRealtime;
        float t = (float)elapsed;
        gear.ApplyIntro(t);
        canvas.ApplyIntro(t);
        if (t < GameConstants.InGameIntro.TotalSeconds) return;

        isIntroPlaying = false;
        BeginPlay(elapsed);
    }

    /// <summary>
    /// 판 시작 (입장 연출이 끝난 순간, 건너뛰기면 OnEnter): 노래를 예약하고 시작 메트로놈 클릭을 예약한 뒤 입력을 받기 시작한다.
    /// 시작 지연 · 음원 시작 위치는 Init에서 계산한 그대로라 곡 시간 −4박 − 0.3초부터 0박까지의 박자 · 시간이 연출 전과 같다.
    /// </summary>
    /// <param name="introElapsed">연출 경과 (실제 초, 건너뛰기면 0)</param>
    private void BeginPlay(double introElapsed)
    {
        introElapsedAtBegin = introElapsed;
        beginPlayDsp = AudioSettings.dspTime;
        GameManager.Sound.PlayMusicScheduled(song.Clip, startDelaySeconds, musicStartPosition);
        beginPlaySongTime = GameManager.Sound.SongTime;
        ScheduleCountInClicks();
        input.EnableInput();
        EnableSpeedInput();
        EnableBrightnessInput();
        EnableRestartInput();
#if UNITY_EDITOR
        if (debugPanel != null) debugPanel.EnableInput();
#endif
        isPlaying = true;
        Debug.Log($"[InGameScene] 판 시작: 입장 연출 {introElapsed:0.000}초 뒤, dspTime {beginPlayDsp:0.000}, 곡 시간 {beginPlaySongTime:0.000}초 " +
                  $"(음원 시작 위치 {musicStartPosition:0.###}초 − 시작 지연 {startDelaySeconds:0.###}초), " +
                  $"메트로놈 {(countInClickDspTimes.Count > 0 ? "클릭 " + FormatTimes(countInClickTimes) + "초 → DSP +" + FormatDspOffsets(countInClickDspTimes, beginPlayDsp) + "초" : "없음")}", this);
    }

    /// <summary>DSP 시각 목록을 기준에서 지난 초 "0.123/0.456" 꼴로 (로그용)</summary>
    private static string FormatDspOffsets(List<double> dspTimes, double origin)
    {
        string[] parts = new string[dspTimes.Count];
        for (int i = 0; i < dspTimes.Count; i++) parts[i] = (dspTimes[i] - origin).ToString("0.###");
        return string.Join("/", parts);
    }

    /// <summary>입장 연출 중 막은 입력을 남긴다 (확인용 로그)</summary>
    private void LogIntroBlocked(string inputName)
    {
        introBlockedInputs.Add(inputName);
        Debug.Log($"[InGameScene] 입장 연출 중 {inputName} 무시 (연출 {Time.unscaledTimeAsDouble - introStartRealtime:0.00}초)", this);
    }

    /// <summary>
    /// 씬을 떠나기 직전 노래를 멈추고 입력 구독을 해제한다.
    /// </summary>
    public override void OnExit()
    {
        isIntroPlaying = false;
        isPlaying = false;
        StopCountdown();
        if (input != null) input.DisableInput();
        DisableSpeedInput();
        DisableBrightnessInput();
        DisableRestartInput();
        UnsubscribeSettingsClosed();
#if UNITY_EDITOR
        if (debugPanel != null) debugPanel.DisableInput();
#endif
        if (SoundManager.HasInstance) GameManager.Sound.StopMusic();
    }

    /// <summary>
    /// 인게임 도중 Play를 멈추거나 PlayMode 테스트가 인게임에서 끝나면 OnExit가 불리지 않는다.
    /// 입력 에셋의 액션은 도메인 리로드를 끈 설정에서 Play를 넘어 남으므로, 여기서도 배속·밝기 키 구독을 끊는다 (이미 끊었으면 아무것도 하지 않는다).
    /// 라인 키(InGameInput)·개발용 패널(Canvas_InGameDebug)은 각자 OnDestroy에서 끊는다.
    /// </summary>
    private void OnDestroy()
    {
        if (countInClick != null) Destroy(countInClick);
        DisableSpeedInput();
        DisableBrightnessInput();
        DisableRestartInput();
        UnsubscribeSettingsClosed();
    }

    // ───── 일시정지 중 판정 오프셋 변경 ─────

    /// <summary>설정 창 Closed를 구독한다 (OnEnter). 설정 창은 오버레이 Canvas에 있어 씬을 넘어 남으므로 OnExit·OnDestroy에서 끊는다.</summary>
    private void SubscribeSettingsClosed()
    {
        if (isSettingsClosedSubscribed || !UIManager.HasInstance) return;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        if (settings == null) return;

        settings.Closed += OnSettingsClosed;
        isSettingsClosedSubscribed = true;
    }

    /// <summary>설정 창 Closed 구독을 끊는다 (이미 끊었으면 아무것도 하지 않는다).</summary>
    private void UnsubscribeSettingsClosed()
    {
        if (!isSettingsClosedSubscribed) return;
        isSettingsClosedSubscribed = false;
        if (!UIManager.HasInstance) return;

        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        if (settings != null) settings.Closed -= OnSettingsClosed;
    }

    /// <summary>
    /// 설정 창이 닫혔을 때: 일시정지 중이고 판정 오프셋이 이번 판 값(appliedOffsetMs)과 다르면 재시작을 묻는다.
    /// 확인하면 일시정지 메뉴 "재시작"과 같은 경로로 바로 재시작한다 (재시작 확인은 다시 묻지 않는다).
    /// 취소(ESC 포함)하면 일시정지 메뉴로 돌아가고, 바꾼 값은 그대로 두어 다음 판부터 적용된다.
    /// 바꿨다가 되돌려 값이 같으면 묻지 않는다.
    /// </summary>
    private void OnSettingsClosed()
    {
        if (isFinished || !isPaused || !pausePopup.IsOpen) return;
        if (!SettingsManager.HasInstance) return;

        int current = GameManager.Settings.OffsetMs;
        if (current == appliedOffsetMs) return;

        Debug.Log($"[InGameScene] 일시정지 중 판정 오프셋 변경: 이번 판 {appliedOffsetMs:+0;-0;0}ms → 설정 {current:+0;-0;0}ms, 재시작 확인", this);
        GameManager.UI.Confirm(GameConstants.Confirm.OffsetRestart, GameConstants.Confirm.OffsetRestartLabel,
            Restart, OnOffsetRestartCanceled, GameConstants.Confirm.OffsetRestartIsDanger);
    }

    /// <summary>오프셋 재시작 확인 취소: 일시정지 메뉴로 돌아간다 (확인 팝업이 이전 선택을 되돌린다).</summary>
    private void OnOffsetRestartCanceled()
    {
        Debug.Log($"[InGameScene] 오프셋 재시작 취소: 이번 판은 {appliedOffsetMs:+0;-0;0}ms 그대로, 다음 판부터 " +
                  $"{(SettingsManager.HasInstance ? GameManager.Settings.OffsetMs : 0):+0;-0;0}ms", this);
    }

    private void Update()
    {
        // 입장 연출 중에는 곡 시간 · 노트 · 마디선 · 입력을 보지 않고 연출만 흐른다 (끝나는 프레임에 BeginPlay)
        if (isIntroPlaying)
        {
            UpdateIntro();
            return;
        }

        // 배속 키 반복은 재개 카운트다운 중에도 받는다 (팝업이 열려 있으면 ChangeSpeed가 무시한다)
        if (isPlaying) UpdateSpeedRepeat();

        if (!isPlaying || isPaused)
        {
            // 일시정지가 풀린 첫 프레임은 재지 않는다 (카운트다운이 끝난 프레임)
            skipNextFrameSample = true;
            return;
        }

        // 씬 시작 직후 첫 프레임은 로딩 시간이 섞여 있어 빼고 잰다
        if (skipNextFrameSample) skipNextFrameSample = false;
        else frameStats.Add(Time.unscaledDeltaTime);

        // 콤보·판정 글자·FAST/SLOW 애니메이션 (일시정지·카운트다운 중에는 위에서 돌아가 멈춘다. 모든 노트 판정 뒤 결과 전까지는 계속)
        canvas.TickAnimations(Time.unscaledDeltaTime);

        double songTime = GameManager.Sound.SongTime;

        // 곡 정보 3줄 BPM: BPM 구간이 있을 때만 지금 위치를 다시 본다 (글자는 값이 바뀔 때만 바뀐다)
        if (timing.PointCount > 1) canvas.SetBpm(timing.BpmAt(timing.SecondsToBeat(songTime)));

        if (isAutoPlay)
        {
            RunAutoPlay(songTime);
            UpdateAutoGlows(false);
        }

        // 놓친 MISS, 누르고 있는 롱노트의 유지 틱, 늦게 떼 자동 GOOD
        if (judge.CollectTimeouts(songTime, timeoutResults) > 0)
        {
            for (int i = 0; i < timeoutResults.Count; i++) ApplyJudge(timeoutResults[i]);
        }

        noteLayer.Refresh(songTime);
        measureLineLayer.Refresh(songTime);
        UpdateMetronomePulse(songTime);
        if (hitFx != null) hitFx.Tick(songTime);

#if UNITY_EDITOR
        CheckSync(songTime);
#endif

        if (!isWaitingResult && judge.AllJudged)
        {
            isWaitingResult = true;
            allJudgedSongTime = songTime;
            allJudgedRealtime = Time.unscaledTimeAsDouble;
            // 곡 끝 FULL COMBO / ALL PERFECT 연출 종류 (테스트 플레이·자동 플레이 제외). 배너는 여기서 준비하고 같은 프레임의 UpdateEnd(0초)에서 소리와 함께 시작한다
            endClearType = ClearBannerRules.Select(IsTestPlay, isAutoPlay, score.PerfectCount, score.MissCount, score.JudgedCount, score.TotalNotes);
            bool ap = endClearType == ClearType.AllPerfect;
            // AP: PERFECT 수 / 노트 수, FC: 최대 콤보 / 가능한 최대 콤보 (롱노트 유지 틱이 없으면 노트 수와 같다)
            canvas.PlayClear(endClearType, ap ? score.PerfectCount : score.MaxCombo, ap ? score.TotalNotes : score.MaxPossibleCombo);
            Debug.Log($"[InGameScene] 모든 노트 판정: 곡 시간 {songTime:0.###}초 (마지막 노트 시각 {lastNoteTime:0.###}초), " +
                      $"진행 시계 반짝 0 ~ {GameConstants.InGameEnd.FlashSeconds}초{(InGameEndTimeline.HasBanner(endClearType) ? $" + 연출 {endClearType} 바로 시작 (반짝은 배너 뒤)" : "")}, " +
                      $"암전 {InGameEndTimeline.FadeStartSeconds(endClearType)}초 → 결과 {InGameEndTimeline.ResultDelaySeconds(endClearType)}초" +
                      $"{(IsTestPlay ? " (테스트 플레이)" : "")}{(isAutoPlay ? " (자동 플레이)" : "")}", this);
            OnAllNotesJudged?.Invoke();
        }

        // 곡 진행 시계: 판정을 다 반영한 뒤 그린다 (마지막 노트를 판정한 프레임에 바로 100%). 일시정지·카운트다운 중에는 위에서 돌아가 멈춘다
        canvas.SetProgress(ProgressAt(songTime));

        if (isWaitingResult) UpdateEnd(songTime - allJudgedSongTime);
    }

    /// <summary>
    /// 진행률 (진행 시계 · 일시정지 메뉴 진행 바 공통) = 곡 시간 ÷ 마지막 노트 시각, 마지막 노트 판정 순간부터 1 (InGameHudRules.ProgressRatio).
    /// </summary>
    private float ProgressAt(double songTime)
    {
        return InGameHudRules.ProgressRatio(songTime, lastNoteTime, judge != null && judge.AllJudged);
    }

    /// <summary>
    /// 곡 끝 → 결과 (판정 뒤 곡 시간 waited, 일시정지 · 카운트다운 중에는 곡 시간이 멈춰 같이 멈춘다. 결과 대기 중에는 일시정지를 받지 않는다):
    /// 진행 시계 반짝(모든 종류) · FC/AP 배너 시간을 맞추고, FC/AP면 판정 순간 프레임(0초)에 소리를 한 번 낸다 (배너가 처음 보이는 프레임과 같다).
    /// 암전 로딩은 일반 2.5초 · FC/AP 3.5초 (열기 0.5초가 끝나는 3.0 · 4.0초에 씬이 바뀐다). 오버레이가 없거나 테스트 건너뛰기면 결과 시각에 바로 Load한다.
    /// </summary>
    private void UpdateEnd(double waited)
    {
        if (InGameEndTimeline.ShouldStartBanner(endClearType, waited, isClearBannerStarted))
        {
            isClearBannerStarted = true;
            clearBannerStartedAfter = waited;
            GameManager.Sound.PlayClear(endClearType);
            Debug.Log($"[InGameScene] 곡 끝 연출 · 소리 시작: {endClearType}, 판정 뒤 곡 시간 {waited:0.000}초", this);
        }
        canvas.SetEndTime(endClearType, (float)waited);

        if (isFinished) return;
        if (!isFadeTried && waited >= InGameEndTimeline.FadeStartSeconds(endClearType)) StartFadeToResult();
        if (!isFinished && waited >= InGameEndTimeline.ResultDelaySeconds(endClearType)) Finish();
    }

    /// <summary>
    /// 사용자의 라인 키 눌림 (InGameInput). 자동 플레이 중에는 무시한다.
    /// </summary>
    private void OnUserLanePressed(int lane, double inputSongTime)
    {
        if (isIntroPlaying) { LogIntroBlocked("라인 키 " + lane); return; }
        if (isAutoPlay) return;
        OnLanePressed(lane, inputSongTime);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 전용 (Unity 에디터, 빌드에서 빠진다): 판정 결과가 점수에 들어가기 직전마다 알린다 (시작·틱·종합 판정을 테스트가 기록하게).
    /// </summary>
    public System.Action<JudgeResult> TestJudgeObserver;

    /// <summary>
    /// 테스트 전용 (Unity 에디터): 라인 키 누름을 사용자 입력과 같은 경로(OnUserLanePressed)로 넣는다. 입력 시각은 넘긴 곡 시간을 그대로 쓴다.
    /// 테스트 어셈블리(Assembly-CSharp-Editor)에서 부를 수 있게 public이다.
    /// </summary>
    public void TestPress(int lane, double songTime)
    {
        OnUserLanePressed(lane, songTime);
    }

    /// <summary>
    /// 테스트 전용 (Unity 에디터): 라인 키 뗌을 사용자 입력과 같은 경로(OnUserLaneReleased)로 넣는다.
    /// </summary>
    public void TestRelease(int lane, double songTime)
    {
        OnUserLaneReleased(lane, songTime);
    }
#endif

    /// <summary>배속 키 구독을 시작한다 (OnEnter). 액션은 여러 곳이 같이 쓰므로 Disable하지 않고 구독만 끊는다.</summary>
    private void EnableSpeedInput()
    {
        if (isSpeedInputEnabled) return;
        if (speedDownAction == null || speedUpAction == null)
        {
            Debug.LogWarning("[InGameScene] speedDownAction·speedUpAction이 연결되지 않아 배속 키를 받지 않습니다.", this);
            return;
        }

        speedDownAction.action.started += OnSpeedDownStarted;
        speedDownAction.action.canceled += OnSpeedDownCanceled;
        speedUpAction.action.started += OnSpeedUpStarted;
        speedUpAction.action.canceled += OnSpeedUpCanceled;
        speedDownAction.action.Enable();
        speedUpAction.action.Enable();
        isSpeedInputEnabled = true;
    }

    /// <summary>배속 키 구독을 끊는다 (OnExit).</summary>
    private void DisableSpeedInput()
    {
        speedDownRepeat.Release();
        speedUpRepeat.Release();
        if (!isSpeedInputEnabled) return;

        speedDownAction.action.started -= OnSpeedDownStarted;
        speedDownAction.action.canceled -= OnSpeedDownCanceled;
        speedUpAction.action.started -= OnSpeedUpStarted;
        speedUpAction.action.canceled -= OnSpeedUpCanceled;
        isSpeedInputEnabled = false;
    }

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 전용 (Unity 에디터): 배속 키 콜백(누름)이 불린 횟수. 모든 InGameScene 인스턴스가 같이 센다 (Play 종료 뒤 남은 구독 확인용).
    /// 도메인 리로드를 끈 설정이라 Play를 넘어 값이 남으므로 테스트가 직접 0으로 맞춘다.
    /// </summary>
    public static int TestSpeedKeyCallbackCount;
#endif

    private void OnSpeedDownStarted(InputAction.CallbackContext context)
    {
#if UNITY_EDITOR
        TestSpeedKeyCallbackCount++;
#endif
        PressSpeedKey(speedDownRepeat, -1);
    }

    private void OnSpeedUpStarted(InputAction.CallbackContext context)
    {
#if UNITY_EDITOR
        TestSpeedKeyCallbackCount++;
#endif
        PressSpeedKey(speedUpRepeat, 1);
    }
    private void OnSpeedDownCanceled(InputAction.CallbackContext context) => speedDownRepeat.Release();
    private void OnSpeedUpCanceled(InputAction.CallbackContext context) => speedUpRepeat.Release();

    /// <summary>배속 키를 누른 순간: 한 번 바꾸고 반복을 시작한다. 팝업이 열려 있으면 무시한다 (반복도 시작하지 않는다).</summary>
    private void PressSpeedKey(KeyRepeat repeat, int delta)
    {
        if (isIntroPlaying) { LogIntroBlocked(delta > 0 ? "배속 올림" : "배속 내림"); return; }
        if (!CanChangeSpeed) return;

        repeat.Press(Time.realtimeSinceStartupAsDouble);
        ChangeSpeed(delta);
    }

    /// <summary>누르고 있는 배속 키의 반복 (매 프레임).</summary>
    private void UpdateSpeedRepeat()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        int down = speedDownRepeat.Tick(now);
        int up = speedUpRepeat.Tick(now);
        if (down + up == 0 || !CanChangeSpeed) return;
        ChangeSpeed(up - down);
    }

    /// <summary>배속을 바꿀 수 있으면 true. 팝업(일시정지·확인)이 열려 있으면 false (재개 카운트다운 중에는 true)</summary>
    private bool CanChangeSpeed => isReady && isPlaying && !isFinished && !(UIManager.HasInstance && GameManager.UI.HasOpenPopup);

    /// <summary>
    /// 배속을 delta 단계(0.1배)만큼 바꾼다. 범위(1.0 ~ 8.0) 끝에서는 멈춘다.
    /// 노트 낙하 속도에 바로 반영하고, 진입 데이터에 남겨 재시작·다시 하기·곡 선택·에디터 복귀로 넘긴다.
    /// </summary>
    private void ChangeSpeed(int delta)
    {
        if (delta == 0 || !CanChangeSpeed) return;

        float next = ScrollSpeedRules.StepMultiplier(noteLayer.ScrollMultiplier, delta);
        if (Mathf.Approximately(next, noteLayer.ScrollMultiplier)) return;

        noteLayer.SetScrollMultiplier(next);
        entry.scrollMultiplier = noteLayer.ScrollMultiplier;
        canvas.SetSpeed(noteLayer.ScrollMultiplier);
        // 테스트 플레이 · 자동 테스트: 에디터 테스트 플레이 배속에 바로 저장한다 (에디터 ◀ ▶와 같은 값, 일반 플레이 배속과 따로)
        if (PlayerDataManager.HasInstance && PlayerDataRules.ShouldSaveEditorTestPlayMultiplier(IsTestPlay))
            GameManager.PlayerData.SetLastEditorTestPlayMultiplier(noteLayer.ScrollMultiplier);
        Debug.Log($"[InGameScene] 배속 x{noteLayer.ScrollMultiplier:0.0} → 낙하 속도 {noteLayer.ScrollSpeed:0.###}유닛/초 (보이는 시간 {ScrollSpeedRules.VisibleSeconds(noteLayer.ScrollMultiplier):0.###}초)", this);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 전용 (Unity 에디터): 배속 키를 한 번 눌렀다 뗀 것과 같다 (키 콜백과 같은 PressSpeedKey 경로, 팝업 확인 포함).
    /// </summary>
    /// <param name="up">true면 2(올림), false면 1(내림)</param>
    public void TestTapSpeedKey(bool up)
    {
        KeyRepeat repeat = up ? speedUpRepeat : speedDownRepeat;
        PressSpeedKey(repeat, up ? 1 : -1);
        repeat.Release();
    }
#endif

    // ───── 배경 밝기 (PgUp · PgDn) ─────

    /// <summary>밝기 키 구독을 시작한다 (OnEnter). 액션은 여러 곳이 같이 쓰므로 Disable하지 않고 구독만 끊는다.</summary>
    private void EnableBrightnessInput()
    {
        if (isBrightnessInputEnabled) return;
        if (brightnessUpAction == null || brightnessDownAction == null)
        {
            Debug.LogWarning("[InGameScene] brightnessUpAction·brightnessDownAction이 연결되지 않아 배경 밝기 키를 받지 않습니다.", this);
            return;
        }

        brightnessUpAction.action.started += OnBrightnessUpStarted;
        brightnessDownAction.action.started += OnBrightnessDownStarted;
        brightnessUpAction.action.Enable();
        brightnessDownAction.action.Enable();
        isBrightnessInputEnabled = true;
    }

    /// <summary>밝기 키 구독을 끊는다 (OnExit, OnDestroy).</summary>
    private void DisableBrightnessInput()
    {
        if (!isBrightnessInputEnabled) return;
        brightnessUpAction.action.started -= OnBrightnessUpStarted;
        brightnessDownAction.action.started -= OnBrightnessDownStarted;
        isBrightnessInputEnabled = false;
    }

    private void OnBrightnessUpStarted(InputAction.CallbackContext context) => ChangeBrightness(1);
    private void OnBrightnessDownStarted(InputAction.CallbackContext context) => ChangeBrightness(-1);

    /// <summary>밝기를 바꿀 수 있으면 true: 플레이 중·재개 카운트다운 중·결과 대기 중. 팝업(일시정지·확인)이 열려 있으면 false</summary>
    private bool CanChangeBrightness => isReady && isPlaying && !isFinished && !(UIManager.HasInstance && GameManager.UI.HasOpenPopup);

    /// <summary>
    /// 배경 밝기를 delta 단계(25%)만큼 바꾼다. 끝값(0%·100%)에서는 그대로. 덮개·카드에 바로 반영하고 PlayerData.json에 저장한다.
    /// </summary>
    private void ChangeBrightness(int delta)
    {
        if (isIntroPlaying) { LogIntroBlocked(delta > 0 ? "밝기 올림" : "밝기 내림"); return; }
        if (delta == 0 || !CanChangeBrightness) return;

        int next = BackgroundBrightnessRules.Step(backgroundBrightness, delta);
        if (next == backgroundBrightness) return;

        backgroundBrightness = next;
        if (background != null) background.SetBrightness(next);
        canvas.SetBrightness(next);
        if (PlayerDataManager.HasInstance) GameManager.PlayerData.SetLastBackgroundBrightness(next);
        Debug.Log($"[InGameScene] 배경 밝기 {next}% (덮개 알파 {BackgroundBrightnessRules.DimAlpha(next):0.##})", this);
    }

#if UNITY_EDITOR
    /// <summary>테스트 전용 (Unity 에디터): 밝기 키를 한 번 누른 것과 같다 (키 콜백과 같은 ChangeBrightness 경로, 팝업 확인 포함)</summary>
    /// <param name="up">true면 PgUp(밝게), false면 PgDn(어둡게)</param>
    public void TestTapBrightnessKey(bool up)
    {
        ChangeBrightness(up ? 1 : -1);
    }
#endif

    /// <summary>
    /// 사용자의 라인 키 뗌 (InGameInput). 자동 플레이 중에는 무시한다.
    /// </summary>
    private void OnUserLaneReleased(int lane, double releaseSongTime)
    {
        if (isAutoPlay) return;
        OnLaneReleased(lane, releaseSongTime);
    }

    /// <summary>
    /// 사용자의 라인 키 누름·뗌 (라인 빛남). 자동 플레이 중에는 자동 플레이가 빛남을 맡으므로 무시한다.
    /// </summary>
    private void OnUserLaneHeld(int lane, bool pressed)
    {
        if (isAutoPlay || isFinished) return;
        gear.SetPressed(lane, pressed);
    }

    /// <summary>
    /// 라인 키 입력 (InGameInput의 키 눌림 콜백, 자동 플레이). 누를 때마다 키음을 바로 내고(빈 타격 포함) 판정한다.
    /// 판정 범위 밖이면 빈 타격으로 키음만 난다. 일시정지·카운트다운 중에는 소리도 판정도 없다.
    /// </summary>
    /// <param name="inputSongTime">입력 시각 (곡 시간, 초)</param>
    private void OnLanePressed(int lane, double inputSongTime)
    {
        if (!isPlaying || isPaused || isFinished) return;

        // 개발용 F1 패널에서 키음을 끄면 소리만 내지 않는다 (판정은 그대로)
        if (DevPlaySettings.KeySoundEnabled) GameManager.Sound.PlaySfx(keySound);

        if (judge.TryHit(lane, inputSongTime, out JudgeResult result))
        {
            // 롱노트 시작(LongStart)은 누르는 동안 계속 그리고, 시작 MISS는 회색으로 내려보낸다
            if (result.Kind == JudgeKind.Short) noteLayer.OnNoteHit(result.NoteIndex);
            ApplyJudge(result);
        }
    }

    /// <summary>
    /// 라인 키 뗌 (InGameInput의 키 뗌 콜백, 자동 플레이). 누르고 있던 롱노트가 있으면 뗀 시각까지의 틱과 끝·종합 판정을 낸다.
    /// 일시정지·카운트다운 중에 뗀 것은 무시한다 (재개하는 순간 키 상태로 다시 본다, 세부 규칙 5).
    /// </summary>
    /// <param name="releaseSongTime">뗀 시각 (곡 시간, 초)</param>
    private void OnLaneReleased(int lane, double releaseSongTime)
    {
        if (!isPlaying || isPaused || isFinished) return;

        releaseResults.Clear();
        if (!judge.TryRelease(lane, releaseSongTime, releaseResults)) return;

        for (int i = 0; i < releaseResults.Count; i++) ApplyJudge(releaseResults[i]);
    }

    /// <summary>
    /// 판정 결과를 점수·화면·소리에 반영한다.
    /// - 판정 글자는 숏노트와 롱노트 종합 판정 때만, 롱노트 시작·틱은 콤보·점수만 바꾼다.
    /// - 롱노트 끝 판정(시작 MISS는 끝 판정이 없어 빼고)은 키음을 내고 노트를 바로 돌려놓는다.
    /// </summary>
    private void ApplyJudge(JudgeResult result)
    {
#if UNITY_EDITOR
        TestJudgeObserver?.Invoke(result);
#endif
        score.Apply(result);
        longReleaseStats.Add(result);
        // 모든 결과(숏노트·롱노트 시작·유지 틱·롱노트 종합)가 판정 글자를 처음부터 다시 재생한다. 등급은 JudgeResult.JudgeTextType
        // (틱은 시작 판정). FAST/SLOW는 대상일 때만 새로 띄우고(틱은 항상 None), 아니면 떠 있던 것이 남은 시간만큼 그대로 남는다.
        // 같은 프레임에 여러 결과가 오면 마지막 것이 보인다 (매번 처음부터라 화면상 문제 없음).
        canvas.ShowJudge(result.JudgeTextType, FastSlowRules.GetDisplay(result), score.Combo, score.Score);
        // 판정 이펙트 (MISS 없음. 롱노트는 머리 · 유지 틱(머리 판정 색) · 꼬리(꼬리 판정 색))
        if (hitFx != null) hitFx.Play(result, GameManager.Sound.SongTime);
        // 판정 패널은 판정 개수가 바뀌는 숏노트·롱노트 종합 때만
        if (result.CountsAsJudgement) canvas.RefreshJudgePanel(score);

        if (result.Kind == JudgeKind.LongFinal && judge.GetLongState(result.NoteIndex) == LongNoteState.Done)
        {
            // 끝 판정 키음: 뗄 때, 또는 끝 + LongReleaseMs에서 자동 GOOD이 나는 순간
            if (DevPlaySettings.KeySoundEnabled) GameManager.Sound.PlaySfx(keySound);
            noteLayer.OnNoteHit(result.NoteIndex);
            longEndKeySoundCount++;
        }

        // 판정 오차 기록은 누른 판정(숏노트, 롱노트 시작)만 센다
        if (!result.IsHit || (result.Kind != JudgeKind.Short && result.Kind != JudgeKind.LongStart)) return;

        double error = System.Math.Abs(result.DeltaMs);
        hitCount++;
        hitErrorSumMs += error;
        if (error > hitErrorMaxMs) hitErrorMaxMs = error;
    }

    /// <summary>
    /// 모든 노트 판정 뒤 2.5초 (FC/AP 3.5초, InGameEndTimeline.FadeStartSeconds): 암전 로딩으로 결과에 간다 (기획서 3-10). 결과 데이터는 지금 만든다 (이 뒤로 판정·점수는 바뀌지 않는다).
    /// - 화면(ClearBanner · 판정 이펙트 · 라인 빛)은 열기 0.5초 동안 계속 갱신하고(isPlaying 유지), 입력만 막는다 (isFinished: 레인 키 · 키 칸 눌림 ·
    ///   배속 · 밝기 · F5 · 일시정지). ESC는 UIManager가 씬 로딩 중이라 무시한다. 노래는 열기 동안 암전 로딩이 줄이고 OnExit에서 멈춘다.
    /// - 오버레이가 없거나 테스트 건너뛰기면 아무것도 하지 않고, 결과 시각(3.0 · FC/AP 4.0초)에 Finish()가 바로 Load한다.
    /// </summary>
    private void StartFadeToResult()
    {
        isFadeTried = true;
        double nowSongTime = GameManager.Sound.SongTime;
        ResultData result = BuildResult(nowSongTime);
        GetFinishTarget(result, out string targetScene, out object targetData);
        if (!GameManager.Scene.LoadWithFadeLoading(targetScene, targetData, allJudgedRealtime, "마지막 판정")) return;

        isFinished = true;
        isFadingToResult = true;
        finishedAfterJudged = nowSongTime - allJudgedSongTime;
        input.DisableInput();
        SaveLastScrollMultiplier();
        Debug.Log($"[InGameScene] 암전 로딩 시작: 모든 노트 판정 뒤 곡 시간 {finishedAfterJudged:0.000}초 · 실제 {Time.unscaledTimeAsDouble - allJudgedRealtime:0.000}초", this);
    }

    /// <summary>
    /// 곡이 끝나면 결과 씬으로 바로 넘어간다 (암전 로딩을 쓰지 않을 때: 오버레이 없음 · 테스트 건너뛰기). 돌아갈 곳은 여기서 정해 넘긴다.
    /// </summary>
    private void Finish()
    {
        if (isFinished) return;

        isFinished = true;
        isPlaying = false;
        input.DisableInput();
        double finishSongTime = GameManager.Sound.SongTime;
        finishedAfterJudged = finishSongTime - allJudgedSongTime;
        GameManager.Sound.StopMusic();

        ResultData result = BuildResult(finishSongTime);
        SaveLastScrollMultiplier();
        GetFinishTarget(result, out string targetScene, out object targetData);
        GameManager.Scene.Load(targetScene, targetData);
    }

    /// <summary>
    /// 곡 끝에 갈 곳: 보통은 결과. 테스트 플레이(자동 테스트 포함)에서 「테스트 후 결과 보기」가 꺼져 있으면 결과를 거치지 않고 바로 에디터
    /// (일시정지 → 나가기와 같은 돌아갈 곳 · 테스트 시작 위치, CreateReturnTarget). 결과 씬을 거치지 않으므로 기록도 없다 (테스트 플레이는 원래 기록하지 않는다).
    /// </summary>
    private void GetFinishTarget(ResultData result, out string sceneName, out object data)
    {
        if (IsTestPlay && !entry.testPlay.showResult)
        {
            sceneName = result.returnTarget.sceneName;
            data = result.returnTarget.sceneData;
            Debug.Log($"[InGameScene] 테스트 후 결과 보기 꺼짐 → 바로 {sceneName}", this);
            return;
        }
        sceneName = GameConstants.Scenes.Result;
        data = result;
    }

    /// <summary>
    /// 결과 데이터를 만들고 판 요약 로그를 남긴다 (결과 씬은 에디터·곡 선택을 직접 알지 않으므로 돌아갈 곳도 여기서 정한다).
    /// </summary>
    private ResultData BuildResult(double finishSongTime)
    {
        Debug.Log($"[InGameScene] 결과 (모든 노트 판정 뒤 곡 시간 {finishSongTime - allJudgedSongTime:0.000}초): 점수 {score.Score}, 랭크 {score.Rank}, P/G/Go/M {score.PerfectCount}/{score.GreatCount}/{score.GoodCount}/{score.MissCount}, FAST/SLOW {score.FastCount}/{score.SlowCount}, " +
                  $"최대 콤보 {score.MaxCombo}/{score.MaxPossibleCombo} (노트 {score.TotalNotes} + 유지 틱 {score.TotalTicks}), 롱노트 끝 키음 {longEndKeySoundCount}번, 정확도 {score.Accuracy:0.00}%, FC={score.IsFullCombo}, AP={score.IsAllPerfect}, " +
                  $"판정 오차(친 노트 {hitCount}개) 평균 {(hitCount > 0 ? hitErrorSumMs / hitCount : 0):0.###}ms · 최대 {hitErrorMaxMs:0.###}ms, " +
                  $"노트 풀 {noteLayer.PooledCount}개(추가 생성 {noteLayer.GrowCount}), 마디선 풀 {measureLineLayer.PooledCount}개(추가 생성 {measureLineLayer.GrowCount})", this);
        Debug.Log($"[InGameScene] 프레임: 평균 {frameStats.AverageFps:0.0}fps, 최저 {frameStats.MinFps:0.0}fps (가장 긴 프레임 {frameStats.MaxSeconds * 1000:0.0}ms), " +
                  $"프레임 {frameStats.Count}개 / {frameStats.TotalSeconds:0.0}초, vSyncCount {QualitySettings.vSyncCount}, targetFrameRate {Application.targetFrameRate}", this);
        LogLongReleaseStats();
#if UNITY_EDITOR
        Debug.Log($"[InGameScene] 싱크 진단: 곡 시간과 음원 재생 위치 차이 최대 {maxSyncErrorSeconds * 1000:0.#}ms (경고 기준 {GameConstants.Play.SyncWarningSeconds * 1000:0}ms)", this);
#endif

        ResultData result = ResultData.FromScore(score);
        result.songId = song.SongId;
        result.songTitle = song.Title;
        result.artist = song.Artist;
        result.emotionKeyword = song.EmotionKeyword;
        result.cover = song.Cover;
        result.background = song.Background;
        result.chartType = entry.chartType;
        result.difficulty = chart.difficulty;
        result.chartName = chart.chartName;
        result.level = chart.level;
        result.scrollMultiplier = entry.scrollMultiplier;
        result.isTestPlay = IsTestPlay;
        result.isAutoPlay = isAutoPlay;
        result.retryEntry = entry.CloneForRetry();
        result.returnTarget = CreateReturnTarget();
        return result;
    }

    /// <summary>
    /// 롱노트 끝 판정 통계를 한 줄로 남긴다 (Finish, 결과로 가기 전 한 번).
    /// </summary>
    private void LogLongReleaseStats()
    {
        LongReleaseStats s = longReleaseStats;
        float r = GameConstants.Play.LongReleaseMs;
        float p = GameConstants.Play.DefaultPerfectMs;
        Debug.Log($"[InGameScene] 롱노트 끝: 롱노트 {s.TotalCount}개{(isAutoPlay ? " (자동 플레이)" : "")}{(IsTestPlay ? " (테스트 플레이)" : "")} — " +
                  $"일찍 MISS(<−{r:0}) {s.EarlyMissCount} / −{r:0}~−{p:0} {s.EarlyCount} / −{p:0}~+{p:0} {s.OnTimeCount} / +{p:0}~+{r:0} {s.LateCount} / 자동 GOOD {s.AutoGoodCount}, " +
                  $"시작 MISS {s.StartMissCount}, 평균 뗀 오차 {s.AverageDeltaMs:+0.0;-0.0;0.0}ms ({s.ReleasedCount}개, 자동 GOOD·시작 MISS 제외)", this);
    }

    /// <summary>
    /// 결과 화면 돌아가기 버튼으로 갈 곳. 테스트 플레이면 에디터(편집 상태 복원), 아니면 곡 선택(같은 곡·탭·채보·배속).
    /// </summary>
    private ResultReturnTarget CreateReturnTarget()
    {
        if (IsTestPlay)
        {
            return new ResultReturnTarget
            {
                sceneName = GameConstants.Scenes.Editor,
                sceneData = entry.testPlay.CreateEditorEntry(entry.scrollMultiplier),
                buttonLabel = GameConstants.Play.ReturnToEditorLabel
            };
        }

        // 곡 선택으로 돌아가면 같은 곡·탭·채보·배속이 선택된 채로 시작한다
        return new ResultReturnTarget
        {
            sceneName = GameConstants.Scenes.SongSelect,
            sceneData = new SongSelectEntryData
            {
                songId = entry.songId,
                chartType = entry.chartType,
                chartId = chart.chartId,
                scrollMultiplier = entry.scrollMultiplier
            },
            buttonLabel = GameConstants.Play.ReturnToSongSelectLabel
        };
    }

    /// <summary>일시정지할 수 있으면 true. 시작하지 못했거나(채보 로딩 실패), 결과·다른 씬으로 넘어가는 중, 씬 로딩 중이면 false</summary>
    private bool CanPause => isReady && isPlaying && !isFinished && !isWaitingResult && !GameManager.Scene.IsLoading;

    /// <summary>
    /// ESC (팝업이 없을 때 UIManager가 부름). 보통·테스트 플레이 모두 일시정지 메뉴를 연다.
    /// 재개 카운트다운 중이면 카운트다운을 멈추고 일시정지 메뉴를 다시 연다.
    /// </summary>
    public override void OnBack()
    {
        if (isIntroPlaying)
        {
            LogIntroBlocked("ESC");
            return;
        }
        if (isWaitingResult || (canvas != null && canvas.IsClearPlaying))
        {
            Debug.Log($"[InGameScene] 곡 끝 연출 중 ESC 무시 (판정 뒤 곡 시간 {(isWaitingResult ? GameManager.Sound.SongTime - allJudgedSongTime : 0):0.00}초, 배너 {(canvas != null && canvas.Banner != null ? canvas.Banner.Elapsed : 0f):0.00}초)", this);
            return;
        }
        RequestPauseWithSound("ESC", true);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 전용 (Unity 에디터): true면 창 포커스를 잃거나 앱이 백그라운드로 가도 자동 일시정지하지 않는다.
    /// 테스트가 도는 동안 다른 창을 써도 판이 멈추지 않게 TestSpeedRunCallback이 켜고, 실행이 끝나면 끈다.
    /// </summary>
    public static bool IgnoreFocusPauseForTests;

    /// <summary>
    /// 테스트 전용 (Unity 에디터): null이 아니면 보통 플레이(테스트 플레이 아님)에서 파일 대신 이 채보를 쓴다.
    /// 곡 끝 연출처럼 보통 플레이에서만 나오는 것을 노트 몇 개짜리 채보로 확인할 때 쓰고, 테스트가 끝나면 null로 되돌린다.
    /// </summary>
    public static ChartData TestNormalChart;

    private static bool IsFocusPauseIgnored => IgnoreFocusPauseForTests;
#else
    private static bool IsFocusPauseIgnored => false;
#endif

    /// <summary>
    /// 창 포커스를 잃으면 자동으로 일시정지한다 (테스트 실행 중에는 하지 않는다).
    /// </summary>
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && !IsFocusPauseIgnored) RequestPause("창 포커스 잃음");
    }

    /// <summary>
    /// 앱이 백그라운드로 가면 자동으로 일시정지한다.
    /// </summary>
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && !IsFocusPauseIgnored) RequestPause("앱 일시정지");
    }

    /// <summary>
    /// 일시정지 메뉴를 연다 (소리 없음: 창 포커스 잃음 · 앱 일시정지 = 자동 일시정지). 이미 팝업(일시정지·확인)이 열려 있으면 그대로 둔다.
    /// </summary>
    private void RequestPause(string reason)
    {
        RequestPauseWithSound(reason, false);
    }

    /// <summary>
    /// 일시정지 메뉴를 연다. 사용자가 ESC로 연 경우만(playSound) 일시정지 소리를 노래를 멈춘 같은 프레임에 낸다.
    /// 일시정지할 수 없는 상태(곡 끝 연출 · 암전 · 로딩 중)는 팝업도 소리도 없다.
    /// </summary>
    /// <param name="playSound">ESC로 사용자가 직접 연 일시정지면 true</param>
    private void RequestPauseWithSound(string reason, bool playSound)
    {
        // 입장 연출 중에는 일시정지하지 않는다 (창 포커스 잃음 포함, 연출이 끝난 뒤에는 지금 규칙 그대로)
        if (isIntroPlaying) { LogIntroBlocked(reason); return; }
        if (!CanPause) return;
        if (UIManager.HasInstance && GameManager.UI.HasOpenPopup) return;

        bool wasCountingDown = countdownRoutine != null;
        StopCountdown();
        if (isAutoPlay) UpdateAutoGlows(true);

        if (!isPaused)
        {
            isPaused = true;
            GameManager.Sound.PauseMusic();
            // 아직 안 울린 시작 메트로놈 클릭은 취소한다 (재개해도 다시 예약하지 않는다). 그 클릭의 펄스도 뺀다
            GameManager.Sound.CancelScheduledSfx();
            DropPendingPulses(GameManager.Sound.SongTime);
        }
        // 재개 카운트다운 중 ESC면 노래는 이미 멈춰 있다 (메뉴를 다시 여는 것이므로 소리는 같이 낸다)
        if (playSound) GameManager.Sound.PlayPause();

        // 지금 곡 카드의 진행 시간은 열 때의 곡 시간으로 채운다 (진행 바는 진행 시계와 같은 진행률)
        pausePopup.SetTime(GameManager.Sound.SongTime, song.Length, ProgressAt(GameManager.Sound.SongTime));
        pausePopup.Open();
        Debug.Log($"[InGameScene] 일시정지 ({reason}{(wasCountingDown ? ", 카운트다운 중단" : "")}): 곡 시간 {GameManager.Sound.SongTime:0.###}초, " +
                  $"노래 정지 {GameManager.Sound.IsMusicPaused}, 남은 노트 {judge.TotalCount - judge.JudgedCount}개", this);
    }

    /// <summary>
    /// 계속 (버튼, ESC): 일시정지 메뉴를 닫고 3초 카운트다운 뒤 멈춘 위치에서 재개한다.
    /// </summary>
    private void OnClickResume()
    {
        if (isFinished || !isPaused || countdownRoutine != null) return;

        pausePopup.Close();
        countdownRoutine = StartCoroutine(CountdownAndResume());
    }

    /// <summary>
    /// 3 → 2 → 1을 1초씩(unscaled) 보여준 뒤 노래와 곡 시간을 이어서 재개한다. 카운트다운 동안 노트·판정은 멈춰 있다.
    /// </summary>
    private IEnumerator CountdownAndResume()
    {
        for (int count = GameConstants.Pause.CountdownSeconds; count > 0; count--)
        {
            canvas.ShowCountdown(count);
            yield return new WaitForSecondsRealtime(1f);
        }

        canvas.HideCountdown();
        countdownRoutine = null;
        isPaused = false;
        GameManager.Sound.ResumeMusic();

        // 누르고 있던 롱노트: 카운트다운이 끝난 이 순간 키가 안 눌려 있으면 지금 뗀 것으로 본다 (카운트다운 중 누름·뗌은 보지 않는다)
        double resumeSongTime = GameManager.Sound.SongTime;
        releaseResults.Clear();
        int released = judge.ResolveHeldOnResume(resumeSongTime, isLaneHeldForResume, releaseResults);
        for (int i = 0; i < releaseResults.Count; i++) ApplyJudge(releaseResults[i]);

        Debug.Log($"[InGameScene] 재개: 곡 시간 {resumeSongTime:0.###}초{(released > 0 ? $", 키를 뗀 롱노트 {released}개 끝 판정" : "")}", this);
    }

    /// <summary>
    /// 카운트다운을 멈추고 숫자를 숨긴다 (일시정지 상태는 그대로).
    /// </summary>
    private void StopCountdown()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }
        if (canvas != null) canvas.HideCountdown();
    }

    /// <summary>
    /// 재시작: 확인 팝업을 띄우고, 확인하면 같은 진입 데이터로 인게임을 다시 불러온다 (테스트 플레이면 같은 시작 위치부터).
    /// 취소하면 일시정지 메뉴로 돌아온다.
    /// </summary>
    private void OnClickRestart()
    {
        if (isFinished) return;

        GameManager.UI.Confirm(GameConstants.Confirm.RestartMessage, GameConstants.Confirm.RestartLabel, Restart, null,
            GameConstants.Confirm.RestartIsDanger);
    }

    /// <summary>
    /// 재시작 (F5 · 일시정지 → 다시 하기 확인 · 오프셋 재시작 확인, 11/28): 암전 로딩으로 같은 진입 데이터의 인게임을 다시 불러온다.
    /// - 암전 로딩을 먼저 연다 (열 때 노래가 재생 중인지 보고, 재생 중이면 덮기 0.5초 동안 음악 계수 1 → 0. 일시정지 중이면 멈춘 채로 둔다).
    /// - 그 뒤 판은 바로 멈춘다 (StopForLeave, 음악은 끄지 않음): 판정 · 노트 움직임 · 레인 키 · F5 · 1/2 · PgUp/PgDn (isFinished · isPlaying).
    ///   ESC는 UIManager가 씬 로딩 중이라 무시한다. 시작 메트로놈의 아직 안 울린 클릭은 바로 취소한다. 노래는 OnExit(덮기 끝 뒤)에서 멈춘다.
    /// - 일시정지 팝업은 덮는 동안 그대로 두고(암전이 위), 씬이 바뀔 때 닫힌다. 검은 화면은 덮기 끝부터 최소 0.4초 (RestartMinSeconds).
    /// - 오버레이가 없거나 테스트 실행 중 건너뛰기면 지금처럼 바로 Load한다.
    /// - 소리: 다시 하기가 실제로 시작됐을 때만(암전 로딩 시작 · 바로 Load 성공) 되감기 소리 한 번 (SoundManager.PlayRetry). 막히거나 실패하면 소리 없음.
    ///   확인 팝업 「확인」으로 왔으면 그 버튼의 클릭 소리는 같은 프레임이라 나지 않는다.
    /// </summary>
    private void Restart()
    {
        if (isFinished) return;

        if (GameManager.Scene.LoadWithFadeLoading(GameConstants.Scenes.InGame, entry.CloneForRetry(), Time.unscaledTimeAsDouble, "다시 하기",
                GameConstants.FadeLoading.RestartMinSeconds))
        {
            StopForLeave(false);
            if (SoundManager.HasInstance) GameManager.Sound.PlayRetry();
            Debug.Log($"[InGameScene] 재시작 (암전 로딩): 곡 시간 {GameManager.Sound.SongTime:0.###}초, 일시정지 {isPaused}, " +
                      $"음악 줄임 {(UIManager.HasInstance && GameManager.UI.FadeLoading != null && GameManager.UI.FadeLoading.FadesMusic)}", this);
            SaveLastScrollMultiplier();
            return;
        }

        StopForLeave();
        Debug.Log("[InGameScene] 재시작", this);
        SaveLastScrollMultiplier();
        if (GameManager.Scene.Load(GameConstants.Scenes.InGame, entry.CloneForRetry()) && SoundManager.HasInstance) GameManager.Sound.PlayRetry();
    }

    // ───── F5 즉시 다시 하기 ─────

    /// <summary>F5(Gameplay/Restart) 구독을 시작한다 (OnEnter). 액션은 Disable하지 않고 구독만 끊는다.</summary>
    private void EnableRestartInput()
    {
        if (isRestartInputEnabled) return;
        if (restartAction == null)
        {
            Debug.LogWarning("[InGameScene] restartAction이 연결되지 않아 F5 즉시 다시 하기를 받지 않습니다.", this);
            return;
        }

        restartAction.action.performed += OnRestartKey;
        restartAction.action.Enable();
        isRestartInputEnabled = true;
    }

    /// <summary>F5 구독을 끊는다 (OnExit, OnDestroy).</summary>
    private void DisableRestartInput()
    {
        if (!isRestartInputEnabled) return;
        restartAction.action.performed -= OnRestartKey;
        isRestartInputEnabled = false;
    }

    /// <summary>F5를 지금 받을 수 있으면 true (QuickRestartRules). 일시정지 메뉴가 맨 위일 때는 받고, 확인 팝업·설정 창이 맨 위면 받지 않는다</summary>
    private bool CanQuickRestart
    {
        get
        {
            bool hasPopup = UIManager.HasInstance && GameManager.UI.HasOpenPopup;
            bool pauseOnTop = hasPopup && GameManager.UI.TopPopup == pausePopup;
            return QuickRestartRules.CanQuickRestart(isReady, isPlaying, isFinished, GameManager.Scene.IsLoading, hasPopup, pauseOnTop);
        }
    }

    private void OnRestartKey(InputAction.CallbackContext context)
    {
        QuickRestart("F5");
    }

    /// <summary>
    /// 즉시 다시 하기 (확인 팝업 없음): 일시정지 메뉴의 재시작과 같은 경로(Restart)에서 확인 단계만 건너뛴다.
    /// 테스트 플레이면 같은 시작 위치부터. 결과 씬을 거치지 않으므로 기록은 남지 않는다.
    /// </summary>
    /// <returns>다시 시작했으면 true</returns>
    private bool QuickRestart(string reason)
    {
        if (isIntroPlaying) { LogIntroBlocked(reason); return false; }
        if (!CanQuickRestart) return false;

        Debug.Log($"[InGameScene] 즉시 다시 하기 ({reason})", this);
        Restart();
        return true;
    }

#if UNITY_EDITOR
    /// <summary>테스트 전용 (Unity 에디터): F5를 누른 것과 같다 (키 콜백과 같은 QuickRestart 경로)</summary>
    public bool TestPressRestartKey()
    {
        return QuickRestart("테스트");
    }
#endif

    /// <summary>
    /// 나가기: 보통 플레이는 확인 팝업 뒤, 테스트 플레이는 확인 없이 이전 화면으로 간다 (결과 씬은 거치지 않는다).
    /// </summary>
    private void OnClickExit()
    {
        if (isFinished) return;

        if (IsTestPlay)
            ExitToReturnTarget();
        else
            GameManager.UI.Confirm(GameConstants.Confirm.InGameExitMessage, GameConstants.Confirm.InGameExitLabel, ExitToReturnTarget, null,
                GameConstants.Confirm.InGameExitIsDanger);
    }

    /// <summary>
    /// 노래를 멈추고 진입 데이터로 정한 이전 화면(곡 선택 / 에디터)으로 간다.
    /// </summary>
    private void ExitToReturnTarget()
    {
        if (isFinished) return;

        ResultReturnTarget target = CreateReturnTarget();
        StopForLeave();
        Debug.Log($"[InGameScene] 나가기 → {target.sceneName}", this);
        SaveLastScrollMultiplier();
        GameManager.Scene.LoadWithLoading(target.sceneName, target.sceneData);
    }

    /// <summary>
    /// 인게임을 떠날 때(결과로 감·재시작·나가기) 지금 배속(1·2 키로 바꾼 값)을 PlayerData.json에 남긴다.
    /// 일반 플레이만 저장하고 테스트 플레이·자동 플레이는 저장하지 않는다. 값이 같으면 파일을 쓰지 않는다.
    /// (테스트 플레이 배속은 바꿀 때마다 ChangeSpeed에서 에디터 테스트 플레이 배속에 바로 저장한다)
    /// </summary>
    private void SaveLastScrollMultiplier()
    {
        if (entry == null || !PlayerDataManager.HasInstance) return;
        if (!PlayerDataRules.ShouldSaveLastScrollMultiplier(IsTestPlay, isAutoPlay)) return;
        GameManager.PlayerData.SetLastScrollMultiplier(entry.scrollMultiplier);
    }

    /// <summary>
    /// 씬을 떠나기 전에 플레이를 끝내고 노래를 멈춘다 (이후 ESC·버튼·포커스 이벤트를 무시한다).
    /// </summary>
    /// <param name="stopMusic">false면 노래는 두고(암전 로딩이 덮기 동안 줄이고 OnExit에서 멈춘다) 판만 멈춘다 (재시작 암전)</param>
    private void StopForLeave(bool stopMusic = true)
    {
        isFinished = true;
        isPlaying = false;
        StopCountdown();
        input.DisableInput();
        if (stopMusic) GameManager.Sound.StopMusic();
        GameManager.Sound.CancelScheduledSfx();
    }

    // ───── 시작 메트로놈 ─────

    /// <summary>
    /// 시작 메트로놈 클릭을 곡 시간 → DSP 시각으로 바꿔 예약한다 (OnEnter, 노래 예약 직후). 노래와 같은 시계라 재생 배율도 반영된다.
    /// 이미 지난 곡 시간의 클릭은 예약하지 않는다.
    /// </summary>
    private void ScheduleCountInClicks()
    {
        countInClickDspTimes.Clear();
        if (!usesCountIn || countInClickTimes.Length == 0) return;

        if (countInClick == null) countInClick = ClickSoundFactory.CreateMetronomeBeat();
        double now = GameManager.Sound.SongTime;
        foreach (double clickTime in countInClickTimes)
        {
            if (clickTime <= now) continue;
            double dsp = GameManager.Sound.GetDspTimeOfSongTime(clickTime);
            if (!GameManager.Sound.ScheduleSfx(countInClick, dsp)) continue;
            countInClickDspTimes.Add(dsp);
            pulseClickTimes.Add(clickTime);
        }
    }

    // ───── 메트로놈 펄스 ─────

    /// <summary>
    /// 곡 시간이 클릭 시각을 지나는 프레임부터 0.3초 동안 판정선 마름모 펄스 (InGameIntroTimeline.PulseAt). 클릭이 없으면 아무것도 하지 않는다.
    /// 일시정지 · 카운트다운 중에는 Update가 여기까지 오지 않아 멈춘다.
    /// </summary>
    private void UpdateMetronomePulse(double songTime)
    {
        if (pulseClickTimes.Count == 0) return;

        float pulse = InGameIntroTimeline.PulseAt(songTime, pulseClickTimes, out int index);
        if (index >= 0 && index != pulseClickIndex)
        {
            pulseStartSongTimes.Add(songTime);
            Debug.Log($"[InGameScene] 메트로놈 펄스 {index + 1}/{pulseClickTimes.Count}: 클릭 곡 시간 {pulseClickTimes[index]:0.000}초, 펄스 시작 곡 시간 {songTime:0.000}초", this);
        }
        if (index >= 0 || pulseClickIndex >= 0) gear.ApplyPulse(pulse);
        pulseClickIndex = index;
    }

    /// <summary>아직 울리지 않은 클릭(곡 시간이 지나지 않은 것)의 펄스를 뺀다 (일시정지가 클릭을 취소할 때). 진행 중인 펄스는 끝 모양으로 돌려놓는다</summary>
    private void DropPendingPulses(double songTime)
    {
        for (int i = pulseClickTimes.Count - 1; i >= 0; i--)
        {
            if (pulseClickTimes[i] > songTime) pulseClickTimes.RemoveAt(i);
        }
        if (pulseClickIndex >= 0) gear.ApplyPulse(-1f);
        pulseClickIndex = -1;
    }

    /// <summary>시각 목록을 "0.123/0.456" 꼴로 (로그용)</summary>
    private static string FormatTimes(double[] times)
    {
        string[] parts = new string[times.Length];
        for (int i = 0; i < times.Length; i++) parts[i] = times[i].ToString("0.###");
        return string.Join("/", parts);
    }

    /// <summary>
    /// 자동 플레이: 노트 시간이 된 라인에 키 입력과 같은 함수(OnLanePressed)로 입력을 넣어 판정·키음을 내고,
    /// 라인 빛남을 짧게(GameConstants.Play.AutoPlayGlowSeconds) 켠다. 입력 시각은 지금 곡 시간이라 오차는 1프레임 이내다.
    /// 롱노트는 끝 시간이 되면 OnLaneReleased로 떼고, 누르는 동안은 라인 빛남을 켜 둔다.
    /// 같은 라인에서 롱노트 끝과 다음 노트 시작이 같은 시각이면 뗌을 먼저 처리하고 같은 프레임에 다음 노트를 누른다.
    /// </summary>
    private void RunAutoPlay(double songTime)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        double inputTime = GameManager.Sound.GetSongTimeAtRealtime(now);
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
        {
            // 누르고 있는 롱노트: 끝 시간이 되면 뗀다. 그 전에는 빛남을 계속 켜 둔다 (일시정지로 꺼졌을 때도 다시 켠다)
            if (judge.TryGetHeld(lane, out int heldIndex))
            {
                if (judge.Notes[heldIndex].EndTime > songTime)
                {
                    gear.SetPressed(lane, true);
                    autoGlowOffAt[lane] = double.MaxValue;
                    continue;
                }

                OnLaneReleased(lane, inputTime);
                autoGlowOffAt[lane] = now + GameConstants.Play.AutoPlayGlowSeconds;
            }

            while (isPlaying && judge.TryPeekNext(lane, out int noteIndex) && judge.Notes[noteIndex].Time <= songTime)
            {
                // 판정 범위 밖이라 처리되지 않으면 같은 노트를 계속 보게 되므로 멈춘다 (놓침은 CollectTimeouts가 처리)
                OnLanePressed(lane, inputTime);
                if (judge.TryPeekNext(lane, out int after) && after == noteIndex) break;

                gear.SetPressed(lane, true);
                bool holding = judge.TryGetHeld(lane, out _);
                autoGlowOffAt[lane] = holding ? double.MaxValue : now + GameConstants.Play.AutoPlayGlowSeconds;
                if (holding) break;
            }
        }
    }

    /// <summary>재개할 때 라인 키가 눌려 있는지. 자동 플레이는 누르고 있던 롱노트를 계속 누르고 있는 것으로 본다.</summary>
    private bool IsLaneHeldForResume(int lane)
    {
        return isAutoPlay || input.IsLanePressed(lane);
    }

#if UNITY_EDITOR
    /// <summary>
    /// 싱크 진단 (Unity 에디터 전용): 곡 시간(MusicClock)과 실제 음원 재생 위치를 같은 순간 값으로 비교한다.
    /// 차이가 SyncWarningSeconds보다 크면 경고 로그를 남긴다 (같은 판에서 SyncWarningIntervalSeconds마다 한 번).
    /// 노래 시작 전, 음원이 멈췄을 때, 재개 직후 곡 시간을 붙잡아 두는 동안은 비교하지 않는다.
    /// </summary>
    private void CheckSync(double songTime)
    {
        SoundManager sound = GameManager.Sound;
        if (!sound.IsMusicSourcePlaying || sound.IsMusicPaused || sound.IsClockHolding) return;
        if (songTime < musicStartPosition) return;

        double now = Time.realtimeSinceStartupAsDouble;
        double clockTime = sound.GetSongTimeAtRealtime(now);
        double sourceTime = sound.MusicSourceTime;
        double error = sourceTime - clockTime;
        if (System.Math.Abs(error) > maxSyncErrorSeconds) maxSyncErrorSeconds = System.Math.Abs(error);

        if (System.Math.Abs(error) <= GameConstants.Play.SyncWarningSeconds || now < nextSyncWarningRealtime) return;

        nextSyncWarningRealtime = now + GameConstants.Play.SyncWarningIntervalSeconds;
        Debug.LogWarning($"[InGameScene] 싱크 진단: 곡 시간 {clockTime:0.000}초, 음원 위치 {sourceTime:0.000}초, 차이 {error * 1000:0}ms " +
                         $"(음원 시작 위치 {musicStartPosition:0.###}초, 테스트 플레이 {IsTestPlay}, 자동 플레이 {isAutoPlay})", this);
    }
#endif

    /// <summary>
    /// 자동 플레이가 켠 라인 빛남을 시간이 되면 끈다.
    /// </summary>
    /// <param name="forceOff">true면 시간과 상관없이 모두 끈다 (일시정지할 때)</param>
    private void UpdateAutoGlows(bool forceOff)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        for (int lane = 0; lane < autoGlowOffAt.Length; lane++)
        {
            if (autoGlowOffAt[lane] <= 0 || (!forceOff && now < autoGlowOffAt[lane])) continue;

            gear.SetPressed(lane, false);
            autoGlowOffAt[lane] = 0;
        }
    }

    private InGameEntryData CreateTestEntry()
    {
        Debug.LogWarning($"[InGameScene] 진입 데이터가 없어 테스트 값으로 시작합니다: songId={testSongId}, chartId={(string.IsNullOrEmpty(testChartId) ? "(첫 채보)" : testChartId)}", this);
        return new InGameEntryData { songId = testSongId, chartId = testChartId, chartType = testChartType, mode = InGameMode.Normal };
    }

    /// <summary>
    /// 곡과 채보를 준비한다. 테스트 플레이면 넘겨받은 채보를, 아니면 파일을 읽는다 (chartId가 비어 있으면 그 곡의 첫 채보).
    /// </summary>
    private bool TryLoad(out string error)
    {
        song = GameManager.Songs.Find(entry.songId);
        if (song == null) { error = $"곡 목록에 없는 곡입니다: {entry.songId}"; return false; }
        if (song.Clip == null) { error = $"곡에 음원이 없습니다: {entry.songId}"; return false; }

        if (IsTestPlay)
        {
            chart = entry.testPlay.chart;
            if (chart == null) { error = "테스트 플레이 채보가 없습니다."; return false; }
        }
#if UNITY_EDITOR
        else if (TestNormalChart != null)
        {
            // 테스트 전용: 보통 플레이를 코드로 만든 작은 채보로 (chartId가 비어 결과 기록은 남지 않는다)
            chart = TestNormalChart;
        }
#endif
        else
        {
            if (string.IsNullOrEmpty(entry.chartId))
            {
                List<ChartData> charts = ChartRepository.GetCharts(entry.songId, entry.chartType);
                if (charts.Count == 0) { error = $"{entry.songId}의 {ChartData.ToTypeString(entry.chartType)} 채보가 없습니다."; return false; }
                entry.chartId = charts[0].chartId;
            }

            if (!ChartRepository.TryLoad(entry.songId, entry.chartId, entry.chartType, out chart, out error)) return false;
        }

        // 사용자 판정 오프셋: + = 노트를 늦게, - = 노트를 빠르게. 노트 시간 전체(화면·판정·롱노트 틱·MISS)가 함께 움직이고 입력 시각은 그대로다
        appliedOffsetMs = SettingsManager.HasInstance ? GameManager.Settings.OffsetMs : 0;

        // BPM 구간이 없거나 0 이하인 구간이 있으면 TimingMap이 ArgumentException을 던진다
        try
        {
            timing = TimingMap.FromChart(chart, song.OffsetMs + appliedOffsetMs);
        }
        catch (System.ArgumentException e)
        {
            error = $"BPM이 없거나 0 이하입니다: {chart.chartId} ({e.Message})";
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>
    /// 채보 노트를 시간(초)으로 바꾼다. 에디터와 같은 TimingMap 변환 (곡 offsetMs + 사용자 판정 오프셋, timingPoints 전체 구간).
    /// 롱노트는 끝 시간과 유지 틱 시간도 같이 계산한다 (PlayNoteBuilder, 곡 선택의 최대 콤보와 같은 함수).
    /// 테스트 플레이면 시작 박 앞의 노트(시작이 앞인 롱노트 포함)는 건너뛴다 (전체 노트 수에도 넣지 않는다).
    /// </summary>
    private List<PlayNote> BuildNotes(out int longCount, out int skippedBefore)
    {
        IReadOnlyList<NoteData> source = chart.notes;
        skippedBefore = 0;
        if (IsTestPlay)
        {
            List<NoteData> filtered = TestPlayRules.FilterNotesFrom(chart.notes, entry.testPlay.startBeat);
            skippedBefore = chart.notes.Count - filtered.Count;
            source = filtered;
        }

        return PlayNoteBuilder.Build(source, timing, out longCount);
    }
}
