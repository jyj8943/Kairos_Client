using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 오프셋 측정 팝업 (와이어프레임 27_Popup_OffsetMeasure, 기획서 3-7 「오프셋 측정 팝업」). UIManager 오버레이 Canvas 아래 공용 팝업으로 두고, UIManager가 Init()을 호출한다.
/// 여는 쪽은 GameManager.UI.OpenOffsetMeasure(적용 콜백) (설정 창 게임 탭 [오프셋 측정하기]). 설정 창 위에 한 겹 더 뜬다 (덮개 한 겹 더).
/// - 모양: 크레딧 팝업과 같은 틀 880×660 (x 520~1400 · y 190~850), 제목 "오프셋 측정" + "OFFSET" + 하늘색 짧은 선, 오른쪽 위 닫기(×), 본문은 옅은 회보라 상자(Img_Card).
///   상태마다 본문 묶음(Guide · Ready · Measure · Result)만 바꾸고, 함께 쓰는 시계(Clock) · 오차 막대(Bar) · 버튼 줄(Buttons) · 상자 높이는 상태에 맞게 옮긴다 (GameConstants.OffsetMeasure).
/// - 상태 전환은 OffsetMeasureFlow(순수 상태 기계), 계산은 OffsetMeasureRules (둘 다 EditMode 테스트).
/// - 시계 기준: 곡 시계(MusicClock)를 쓰지 않는다 (타이틀 · 곡 선택에는 노래가 없고, 인게임 일시정지 중 곡 시계를 건드리면 판이 어긋난다).
///   박은 지금 DSP + StartLeadSeconds부터 0.5초 간격으로 SoundManager.ScheduleSfx에 예약하고(예약 소스 8개를 다 쓰지 않게 ScheduleAheadSeconds만큼씩 앞서),
///   입력은 InGameInput처럼 이벤트 시각(context.time, realtime)을 잡아 SoundManager.DspTimeAtRealtime으로 DSP 시각으로 바꿔 같은 기준으로 비교한다.
///   재생 배율(테스트용 PlaybackRate)은 노래 · 곡 시계에만 걸리므로 측정은 늘 실제 시간이다.
/// - 박 소리: ClickSoundFactory.CreateMetronomeBeat로 이 팝업 전용 클립을 만들어 쓰고, 취소는 SoundManager.CancelScheduledSfx(그 클립)로 이 팝업이 예약한 것만 멈춘다.
/// - 입력: 입력 에셋 OffsetMeasure/Tap(A · S · ; · ' · Space, PassThrough)을 InputActionReference로 열 때 구독, 닫을 때 끊는다 (Disable하지 않는다).
///   준비 · 측정 상태에서만 누름(값 0 → 1)을 받고, 준비 4박 동안 · 측정 구간 밖 입력은 OffsetMeasureFlow가 버린다.
/// - 준비 · 측정 중에는 버튼 줄을 숨기고 닫기 버튼도 끄고 EventSystem 선택을 비운다 (Enter = Submit을 받을 곳이 없다). 박마다 화면이 빛나거나 커지지 않는다 (준비 점 4개만 예외).
/// - ESC(UIManager → OnCancelRequested): 안내 · 결과 = 닫기, 준비 · 측정 = 박 소리를 취소하고 안내로.
/// - [적용]: 설정 창 오프셋 값을 바꾸는 것과 같은 경로(GameManager.Settings.OffsetMs)로 넣고 설정 창 줄 표시를 바로 바꾼다 (적용 콜백).
/// - 인게임(일시정지 메뉴 → 설정)에서는 열지 않는다 (OffsetMeasureRules.IsBlockedScene). 설정 창이 버튼을 끄고, 다른 경로로 열려도 Show가 거절 · 열린 채 인게임이면 바로 닫고 경고 로그.
/// - 다른 소리: 열린 동안 SoundManager.MeasureMusicMultiplier = 0 (노래 · 미리 듣기 · BGM 소리만 끄고 재생 위치는 그대로), 닫을 때 1. 박 소리는 효과음 음량을 따른다.
/// - 닫으면 UIPopup이 이전 선택(설정 창 [오프셋 측정하기])으로 되돌린다. 열린 동안은 맨 위 팝업이라 뒤 설정 창의 Tab은 동작하지 않는다.
/// - 색은 UIThemeColor 역할(고정 글자 · 상자)과 UITheme 값(측정 색 · 판정 FAST/SLOW 색 · 버튼)으로 칠한다. 씬 · 프리팹에 색을 남기지 않는다.
/// </summary>
public class Popup_OffsetMeasure : UIPopup
{
    private const string LogPrefix = "[Popup_OffsetMeasure]";

    [Header("위")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text titleEnText;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text closeText;
    [Tooltip("패널 (Img_Panel, 880×660)")]
    [SerializeField] private RectTransform panelRect;
    [Tooltip("본문 상자 (Img_Card, 옅은 회보라). 높이는 상태마다 바꾼다")]
    [SerializeField] private RectTransform cardRect;

    [Header("입력")]
    [Tooltip("입력 에셋 OffsetMeasure/Tap (A · S · ; · ' · Space)")]
    [SerializeField] private InputActionReference tapAction;

    [Header("01 안내")]
    [SerializeField] private GameObject guideGroup;
    [SerializeField] private TMP_Text guideHeadingText;
    [SerializeField] private TMP_Text guideLineText;
    [SerializeField] private TMP_Text guideKeysLabelText;
    [Tooltip("누르는 키 줄 (Keys, HorizontalLayoutGroup). 키 칩은 바인딩을 읽어 Init에서 만든다")]
    [SerializeField] private RectTransform guideKeysRow;
    [Tooltip("키 칩 틀 (Img_KeyCap + Txt_Key, 꺼 둔다)")]
    [SerializeField] private RectTransform guideKeyCapTemplate;
    [SerializeField] private TMP_Text guideKeysOrText;
    [SerializeField] private TMP_Text guideSummaryText;
    [SerializeField] private TMP_Text guideCurrentOffsetLabelText;
    [SerializeField] private TMP_Text guideCurrentOffsetText;
    [SerializeField] private TMP_Text guideMusicNoticeText;
    [Tooltip("효과음 음량이 0일 때만 보이는 한 줄")]
    [SerializeField] private TMP_Text guideSfxWarningText;
    [Tooltip("시계 아래 음표 (♪ ♪ ♪ ♪)")]
    [SerializeField] private TMP_Text guideNotesText;

    [Header("02 준비")]
    [SerializeField] private GameObject readyGroup;
    [SerializeField] private TMP_Text readyHeadingText;
    [SerializeField] private TMP_Text readySubText;
    [SerializeField] private TMP_Text readyCountText;

    [Header("03 측정")]
    [SerializeField] private GameObject measureGroup;
    [SerializeField] private TMP_Text measureHeadingText;

    [Header("시계 (안내 · 준비 · 측정)")]
    [SerializeField] private RectTransform clockRect;
    [SerializeField] private Image clockTrack;
    [SerializeField] private Image clockArc;
    [SerializeField] private RectTransform clockHand;
    [SerializeField] private Image clockHandCap;
    [Tooltip("안내 시계 가운데 작은 원")]
    [SerializeField] private Image clockCenterDot;
    [Tooltip("둘레 점 틀 (Img_ClockDot, 꺼 둔다). 측정 박 수만큼 Init에서 만든다")]
    [SerializeField] private Image clockDotTemplate;
    [Tooltip("준비 점 틀 (Img_ReadyDot, 꺼 둔다). 준비 박 수만큼 12 · 3 · 6 · 9시에 만든다")]
    [SerializeField] private Image readyDotTemplate;
    [Tooltip("시계 가운데 큰 글자 (준비 / 누른 횟수)")]
    [SerializeField] private TMP_Text clockCenterText;
    [Tooltip("시계 가운데 작은 글자 (READY / / 20)")]
    [SerializeField] private TMP_Text clockSubText;

    [Header("오차 막대 (측정 · 결과)")]
    [SerializeField] private RectTransform barRect;
    [SerializeField] private Image barBackground;
    [SerializeField] private Image barGoodZone;
    [SerializeField] private Image barZeroLine;
    [Tooltip("50ms 눈금 틀 (Img_Tick, 꺼 둔다)")]
    [SerializeField] private Image barTickTemplate;
    [Tooltip("입력 점 틀 (Img_BarDot, 꺼 둔다)")]
    [SerializeField] private Image barDotTemplate;
    [Tooltip("마지막 점 흰 테두리 (Img_LastDotBorder)")]
    [SerializeField] private Image barLastDotBorder;
    [SerializeField] private Image barMedianLine;
    [SerializeField] private TMP_Text barMedianMark;
    [SerializeField] private TMP_Text barFastText;
    [SerializeField] private TMP_Text barFastEnText;
    [SerializeField] private TMP_Text barSlowText;
    [SerializeField] private TMP_Text barSlowEnText;
    [SerializeField] private TMP_Text barZeroText;

    [Header("04 ~ 06 결과")]
    [SerializeField] private GameObject resultGroup;
    [SerializeField] private TMP_Text resultHeadingText;
    [Tooltip("큰 숫자 (+10ms, Bold 58) · 실패면 \"다시 측정해 주세요\"(빨강)")]
    [SerializeField] private TMP_Text resultValueText;
    [SerializeField] private TMP_Text resultMessageText;
    [Tooltip("지금 → 적용하면 (적용 화면만)")]
    [SerializeField] private GameObject resultCompare;
    [SerializeField] private TMP_Text resultNowLabelText;
    [SerializeField] private TMP_Text resultNowValueText;
    [SerializeField] private TMP_Text resultArrowText;
    [SerializeField] private TMP_Text resultAfterLabelText;
    [SerializeField] private TMP_Text resultAfterValueText;
    [SerializeField] private TMP_Text resultDetailText;
    [SerializeField] private TMP_Text resultTipText;
    [SerializeField] private TMP_Text resultValidText;

    [Header("버튼 (상태마다 보이는 것 · 순서를 바꾼다)")]
    [SerializeField] private RectTransform buttonsRow;
    [SerializeField] private Button retryButton;
    [SerializeField] private TMP_Text retryText;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text cancelText;
    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text startText;
    [SerializeField] private Button applyButton;
    [SerializeField] private TMP_Text applyText;
    [SerializeField] private Button okButton;
    [SerializeField] private TMP_Text okText;

    [Header("아래")]
    [Tooltip("키 안내 줄 (안내: Enter 시작 · ESC 닫기 / 준비: ESC 취소 / 측정: 키 누르기 · ESC 취소 / 결과: 숨김)")]
    [SerializeField] private KeyGuideBar keyGuideBar;

    private readonly OffsetMeasureFlow flow = new OffsetMeasureFlow();
    private readonly List<Image> clockDots = new List<Image>();
    private readonly List<Image> readyDots = new List<Image>();
    private readonly List<Image> barDots = new List<Image>();
    private readonly List<GameObject> guideKeyCaps = new List<GameObject>();

    private AudioClip beatClip;
    private int nextBeatIndex;
    private bool isTapSubscribed;
    private Action onApplied;
    private string tapKeysText = string.Empty;

    // ───── 확인용 ─────

    /// <summary>지금 상태</summary>
    public OffsetMeasureState State => flow.State;

    /// <summary>상태 기계 (확인용)</summary>
    public OffsetMeasureFlow Flow => flow;

    /// <summary>마지막 결과 (State == Result일 때)</summary>
    public OffsetMeasureResult Result => flow.Result;

    /// <summary>이 팝업 전용 박 소리 클립 (확인용: 예약 수 세기)</summary>
    public AudioClip BeatClip => beatClip;

    /// <summary>예약한 박 수 (0 ~ 24, 확인용)</summary>
    public int ScheduledBeatCount => nextBeatIndex;

    /// <summary>패널 (확인용)</summary>
    public RectTransform Panel => panelRect;

    public Button CloseButton => closeButton;
    public Button StartButton => startButton;
    public Button RetryButton => retryButton;
    public Button CancelButton => cancelButton;
    public Button ApplyButton => applyButton;
    public Button OkButton => okButton;

    /// <summary>안내의 효과음 0 경고 줄 (확인용)</summary>
    public TMP_Text SfxWarningText => guideSfxWarningText;

    /// <summary>키 안내 줄 (확인용)</summary>
    public KeyGuideBar KeyGuide => keyGuideBar;

    /// <summary>오차 막대에 보이는 점 수 (확인용)</summary>
    public int VisibleBarDotCount
    {
        get
        {
            int count = 0;
            foreach (Image dot in barDots) if (dot.gameObject.activeSelf) count++;
            return count;
        }
    }

    /// <summary>켜진 둘레 점 수 (확인용)</summary>
    public int LitClockDotCount { get; private set; }

    /// <summary>
    /// 고정 문구 · 키 칩 · 점 · 키 안내 · 버튼 연결을 하고 닫힌 상태로 둔다.
    /// </summary>
    public void Init()
    {
        InitPopupTone();
        InitTexts();
        InitGuideKeys();
        InitClock();
        InitBar();
        InitKeyGuide();
        PaintColors();

        RemoveListeners();
        closeButton.onClick.AddListener(OnClickClose);
        startButton.onClick.AddListener(OnClickStart);
        retryButton.onClick.AddListener(OnClickStart);
        cancelButton.onClick.AddListener(OnClickClose);
        applyButton.onClick.AddListener(OnClickApply);
        okButton.onClick.AddListener(OnClickClose);
        closeButton.navigation = new Navigation { mode = Navigation.Mode.None };

        if (beatClip == null) beatClip = ClickSoundFactory.CreateMetronomeBeat();
        flow.Close();
        HideImmediate();
    }

    /// <summary>
    /// 연다 (UIManager.OpenOffsetMeasure). 안내 화면으로 시작하고 [측정 시작]을 선택한다. 음악은 끄고(위치 유지) 박 입력 구독을 켠다.
    /// </summary>
    /// <param name="applied">[적용] 뒤 부를 일 (설정 창 오프셋 줄 표시 갱신)</param>
    /// <returns>열었으면 true. 이미 열려 있거나 인게임이면 false (인게임은 경고 로그)</returns>
    public bool Show(Action applied)
    {
        if (IsOpen) return false;
        if (IsBlockedNow)
        {
            Debug.LogWarning($"{LogPrefix} 인게임에서는 오프셋 측정을 열지 않습니다 (지금 씬 {CurrentSceneName}). 곡 선택 · 타이틀의 설정에서 측정합니다.", this);
            return false;
        }

        onApplied = applied;
        flow.Open();
        SetMusicMuted(true);
        SubscribeTap();
        Open();
        ShowState();
        Debug.Log($"{LogPrefix} 열림: 지금 판정 오프셋 {CurrentOffsetMs:+0;-0;0}ms, 효과음 음량 {EffectiveSfxVolume:0.##}, " +
                  $"곡 시간 {(SoundManager.HasInstance ? GameManager.Sound.SongTime : 0):0.###}초 (노래 일시정지 {(SoundManager.HasInstance && GameManager.Sound.IsMusicPaused)})", this);
        return true;
    }

    /// <summary>지금 씬 이름 (씬 진입점의 씬, 없으면 null)</summary>
    private static string CurrentSceneName =>
        GameSceneManager.HasInstance && GameManager.Scene.Current != null ? GameManager.Scene.Current.gameObject.scene.name : null;

    /// <summary>지금 씬에서 오프셋 측정을 막으면 true (인게임, OffsetMeasureRules.IsBlockedScene). 설정 창도 이 값으로 버튼을 끈다</summary>
    public static bool IsBlockedNow => OffsetMeasureRules.IsBlockedScene(CurrentSceneName);

    /// <summary>
    /// 닫는다 (닫기 × · [취소] · [확인] · [적용] · ESC). 예약한 박 소리를 취소하고 음악을 되돌리고 입력 구독을 끊는다.
    /// </summary>
    public override void Close()
    {
        if (!IsOpen) return;

        StopBeats("닫기");
        flow.Close();
        UnsubscribeTap();
        SetMusicMuted(false);
        base.Close();
        Debug.Log($"{LogPrefix} 닫힘", this);
    }

    /// <summary>
    /// 준비 · 측정 중에는 선택을 비워 둔다 (뒤 화면 버튼이 다시 선택돼 Enter로 눌리지 않게)
    /// </summary>
    public override bool KeepsSelectionEmpty => IsOpen && flow.IsRunning;

    /// <summary>
    /// ESC: 안내 · 결과 = 닫기, 준비 · 측정 = 박 소리를 취소하고 안내로. 클릭 소리는 여기서 낸다 (버튼 클릭 · Enter는 버튼의 UIButtonSound).
    /// </summary>
    public override void OnCancelRequested()
    {
        if (!IsOpen) return;
        if (SoundManager.HasInstance) GameManager.Sound.PlayUiClick();

        OffsetMeasureState before = flow.State;
        if (flow.IsRunning)
        {
            StopBeats("ESC");
            flow.Cancel();
            Debug.Log($"{LogPrefix} ESC: {before} → {flow.State} (박 소리 취소)", this);
            ShowState();
            return;
        }

        Debug.Log($"{LogPrefix} ESC: {before} → 닫기", this);
        Close();
    }

    private void OnDestroy()
    {
        UnsubscribeTap();
        RemoveListeners();
        if (beatClip != null) Destroy(beatClip);
    }

    // ───── 매 프레임 ─────

    private void Update()
    {
        if (!IsOpen) return;
        if (IsBlockedNow)
        {
            // 다른 경로로 인게임에서 열려 있으면 바로 닫는다
            Debug.LogWarning($"{LogPrefix} 인게임에서 열려 있어 바로 닫습니다 (지금 씬 {CurrentSceneName}).", this);
            Close();
            return;
        }
        if (!flow.IsRunning || !SoundManager.HasInstance) return;

        double dspNow = GameManager.Sound.DspNow;
        if (flow.Tick(dspNow))
        {
            if (flow.State == OffsetMeasureState.Result) LogResult();
            Debug.Log($"{LogPrefix} 상태: {flow.State} (DSP {dspNow:0.0000})", this);
            ShowState();
            if (!flow.IsRunning) return;
        }
        ScheduleBeats();
        UpdateClock(dspNow);
    }

    /// <summary>
    /// 지금 DSP + ScheduleAheadSeconds 안에 드는 박을 예약한다 (준비 4 + 측정 20). 예약 시각 = 첫 박 + n × 0.5초.
    /// </summary>
    private void ScheduleBeats()
    {
        double dspActual = AudioSettings.dspTime;
        while (nextBeatIndex < OffsetMeasureRules.TotalBeats)
        {
            double beatDsp = OffsetMeasureRules.BeatDsp(flow.FirstBeatDsp, nextBeatIndex);
            if (beatDsp >= dspActual + GameConstants.OffsetMeasure.ScheduleAheadSeconds) break;

            bool scheduled = GameManager.Sound.ScheduleSfx(beatClip, beatDsp);
            string kind = nextBeatIndex < GameConstants.OffsetMeasure.ReadyBeats ? "준비" : "측정";
            Debug.Log($"{LogPrefix} 박 예약 {nextBeatIndex + 1}/{OffsetMeasureRules.TotalBeats} ({kind}): DSP {beatDsp:0.0000} " +
                      $"(지금 dspTime {dspActual:0.0000}, 앞서 {(beatDsp - dspActual) * 1000:0}ms){(scheduled ? "" : " 실패")}", this);
            nextBeatIndex++;
        }
    }

    /// <summary>이 팝업이 예약한 박 소리만 취소한다 (인게임 · 에디터가 예약한 다른 효과음은 그대로)</summary>
    private void StopBeats(string reason)
    {
        if (nextBeatIndex > 0 && SoundManager.HasInstance)
        {
            int stopped = GameManager.Sound.CancelScheduledSfx(beatClip);
            Debug.Log($"{LogPrefix} 박 소리 취소 ({reason}): 이 팝업 클립 예약 {stopped}개 멈춤, 예약했던 박 {nextBeatIndex}개", this);
        }
        nextBeatIndex = 0;
    }

    // ───── 측정 ─────

    /// <summary>[측정 시작] · [다시 측정]: 첫 박 = 지금 DSP + StartLeadSeconds. 버튼 줄을 숨기고 선택을 비운다</summary>
    private void OnClickStart()
    {
        if (!IsOpen || !SoundManager.HasInstance) return;

        StopBeats("다시 측정");
        double dspNow = GameManager.Sound.DspNow;
        if (!flow.Start(dspNow, CurrentOffsetMs)) return;

        nextBeatIndex = 0;
        Debug.Log($"{LogPrefix} 측정 시작: 비교 기준 = DSP 시각 (박: ScheduleSfx 예약 시각 = 첫 박 {flow.FirstBeatDsp:0.0000} + n × {OffsetMeasureRules.BeatInterval:0.###}초, " +
                  $"입력: context.time(realtime) → SoundManager.DspTimeAtRealtime), 지금 보간 DSP {dspNow:0.0000} · dspTime {AudioSettings.dspTime:0.0000}, " +
                  $"재생 배율 {SoundManager.CurrentPlaybackRate:0.##}(측정과 상관없음), 지금 오프셋 {CurrentOffsetMs:+0;-0;0}ms", this);
        ScheduleBeats();
        ShowState();
    }

    /// <summary>입력 에셋 OffsetMeasure/Tap (PassThrough): 누름(0 → 1)만 받는다</summary>
    private void OnTap(InputAction.CallbackContext context)
    {
        if (!IsOpen || !flow.IsRunning || !SoundManager.HasInstance) return;
        if (context.control == null || !context.control.IsPressed()) return;

        double dsp = GameManager.Sound.DspTimeAtRealtime(context.time);
        HandleTap(dsp, context.control.displayName, context.time);
    }

    /// <summary>
    /// 입력 하나를 DSP 시각으로 받는다 (키 입력 OnTap, 테스트는 정해진 지연으로 바로 부른다). 측정 구간 안이면 점 · 둘레 점 · 횟수를 바꾼다.
    /// </summary>
    /// <returns>측정 구간 안이라 모았으면 true</returns>
    public bool HandleTap(double inputDsp, string source = "test", double realtime = double.NaN)
    {
        if (!IsOpen || !flow.IsRunning) return false;

        OffsetMeasureState stateAtTap = flow.State;
        if (!flow.Press(inputDsp, out double deltaMs))
        {
            Debug.Log($"{LogPrefix} 입력 버림 ({stateAtTap}, 측정 구간 밖): {source} realtime {realtime:0.0000} → DSP {inputDsp:0.0000}", this);
            return false;
        }

        double first = OffsetMeasureRules.FirstMeasureBeatDsp(flow.FirstBeatDsp);
        double beatDsp = inputDsp - deltaMs / 1000.0;
        int beatNumber = (int)Math.Round((beatDsp - first) / OffsetMeasureRules.BeatInterval) + 1;
        Debug.Log($"{LogPrefix} 입력 {flow.PressCount}: {source} realtime {realtime:0.0000} → DSP {inputDsp:0.0000}, 가장 가까운 측정 박 {beatNumber} DSP {beatDsp:0.0000}, " +
                  $"차이 {deltaMs:+0.0;-0.0;0.0}ms{(OffsetMeasureRules.IsValid(deltaMs) ? "" : " (±150ms 밖, 버림)")}", this);
        RefreshMeasureMarks(false);
        return true;
    }

    private void LogResult()
    {
        OffsetMeasureResult r = flow.Result;
        Debug.Log($"{LogPrefix} 결과 {r.Outcome}: 누른 {r.PressCount} · 유효 {r.ValidCount} · 중앙값 {r.MedianMs:+0.0;-0.0;0.0}ms · 표준편차 {r.StdDevMs:0.0}ms · " +
                  $"권장 {r.RecommendedMs:+0;-0;0}ms (지금 {r.CurrentOffsetMs:+0;-0;0}ms)", this);
    }

    /// <summary>[적용]: 설정 창 오프셋을 바꾸는 것과 같은 경로로 넣고, 설정 창 줄을 바로 바꾸고 닫는다</summary>
    private void OnClickApply()
    {
        if (!IsOpen || flow.State != OffsetMeasureState.Result || flow.Result.Outcome != OffsetMeasureOutcome.Apply) return;

        int before = CurrentOffsetMs;
        if (SettingsManager.HasInstance) GameManager.Settings.OffsetMs = flow.Result.RecommendedMs;
        Debug.Log($"{LogPrefix} 적용: 판정 오프셋 {before:+0;-0;0}ms → {CurrentOffsetMs:+0;-0;0}ms", this);
        onApplied?.Invoke();
        Close();
    }

    private void OnClickClose()
    {
        Close();
    }

    // ───── 화면 ─────

    /// <summary>지금 상태에 맞게 본문 묶음 · 시계 · 막대 · 버튼 · 키 안내 · 상자 높이를 바꾼다</summary>
    private void ShowState()
    {
        OffsetMeasureState state = flow.State;
        bool running = flow.IsRunning;

        SetActive(guideGroup, state == OffsetMeasureState.Guide);
        SetActive(readyGroup, state == OffsetMeasureState.Ready);
        SetActive(measureGroup, state == OffsetMeasureState.Measuring);
        SetActive(resultGroup, state == OffsetMeasureState.Result);

        // 상자 높이 · 시계 · 막대 · 버튼 줄 자리
        float cardBottom = state == OffsetMeasureState.Guide ? GameConstants.OffsetMeasure.GuideCardBottom
            : state == OffsetMeasureState.Result ? GameConstants.OffsetMeasure.ResultCardBottom
            : GameConstants.OffsetMeasure.MeasureCardBottom;
        if (cardRect != null) cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, cardBottom - GameConstants.OffsetMeasure.CardTop);

        SetActive(clockRect != null ? clockRect.gameObject : null, state != OffsetMeasureState.Result);
        if (clockRect != null)
        {
            Vector2 center = state == OffsetMeasureState.Guide ? GameConstants.OffsetMeasure.GuideClockCenter
                : state == OffsetMeasureState.Ready ? GameConstants.OffsetMeasure.ReadyClockCenter
                : GameConstants.OffsetMeasure.MeasureClockCenter;
            clockRect.anchoredPosition = new Vector2(center.x, -center.y);
        }

        bool showBar = state == OffsetMeasureState.Measuring || state == OffsetMeasureState.Result;
        SetActive(barRect != null ? barRect.gameObject : null, showBar);
        if (barRect != null)
        {
            float y = state == OffsetMeasureState.Result ? GameConstants.OffsetMeasure.ResultBarY : GameConstants.OffsetMeasure.MeasureBarY;
            barRect.anchoredPosition = new Vector2(barRect.anchoredPosition.x, -y);
        }

        if (state == OffsetMeasureState.Guide) RefreshGuide();
        RefreshClockParts(state);
        RefreshMeasureMarks(state == OffsetMeasureState.Result);
        if (state == OffsetMeasureState.Result) RefreshResult();

        ShowButtons(state);
        closeButton.interactable = !running;
        RefreshKeyGuide(state);

        if (running && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    /// <summary>안내: 지금 판정 오프셋 · 효과음 0 경고</summary>
    private void RefreshGuide()
    {
        SetText(guideCurrentOffsetText, OffsetMeasureRules.FormatValue(CurrentOffsetMs));
        bool muted = EffectiveSfxVolume <= 0f;
        SetActive(guideSfxWarningText != null ? guideSfxWarningText.gameObject : null, muted);
        if (muted) Debug.Log($"{LogPrefix} 효과음 음량이 0이라 경고 줄을 보인다 (메인 {GameManager.Sound.MasterVolume:0.##} × 효과음 {GameManager.Sound.SfxVolume:0.##})", this);
    }

    /// <summary>시계 부품: 안내 = 빈 원 + 가운데 점, 준비 = 점 4개 + "준비 READY", 측정 = 진행 호 · 바늘 · 둘레 점 20개 + 누른 횟수</summary>
    private void RefreshClockParts(OffsetMeasureState state)
    {
        bool guide = state == OffsetMeasureState.Guide;
        bool ready = state == OffsetMeasureState.Ready;
        bool measuring = state == OffsetMeasureState.Measuring;

        SetActive(clockCenterDot != null ? clockCenterDot.gameObject : null, guide);
        SetActive(clockArc != null ? clockArc.gameObject : null, measuring);
        SetActive(clockHand != null ? clockHand.gameObject : null, measuring);
        SetActive(clockHandCap != null ? clockHandCap.gameObject : null, measuring);
        foreach (Image dot in clockDots) dot.gameObject.SetActive(measuring);
        foreach (Image dot in readyDots) dot.gameObject.SetActive(ready);
        SetActive(clockCenterText != null ? clockCenterText.gameObject : null, ready || measuring);
        SetActive(clockSubText != null ? clockSubText.gameObject : null, ready || measuring);

        if (ready)
        {
            SetText(clockCenterText, GameConstants.OffsetMeasure.ReadyCenter);
            SetText(clockSubText, GameConstants.OffsetMeasure.ReadyCenterEn);
            SetTextY(clockCenterText, GameConstants.OffsetMeasure.ClockCenterTextReadyY);
            SetTextY(clockSubText, GameConstants.OffsetMeasure.ClockSubTextReadyY);
        }
        else if (measuring)
        {
            SetText(clockSubText, string.Format(GameConstants.OffsetMeasure.MeasureTotalFormat, GameConstants.OffsetMeasure.MeasureBeats));
            SetTextY(clockCenterText, GameConstants.OffsetMeasure.ClockCenterTextMeasureY);
            SetTextY(clockSubText, GameConstants.OffsetMeasure.ClockSubTextMeasureY);
        }
        if (SoundManager.HasInstance && flow.IsRunning) UpdateClock(GameManager.Sound.DspNow);
    }

    /// <summary>매 프레임: 준비 점 · "n / 4", 측정 진행 호 · 바늘 (박과 상관없이 시간 비율로 일정하게)</summary>
    private void UpdateClock(double dspNow)
    {
        UITheme theme = UITheme.Current;
        if (flow.State == OffsetMeasureState.Ready)
        {
            int passed = OffsetMeasureRules.ReadyBeatsPassed(dspNow, flow.FirstBeatDsp);
            for (int i = 0; i < readyDots.Count; i++)
                readyDots[i].color = i < passed ? theme.offsetMeasureDotOn : theme.offsetMeasureDotOff;
            SetText(readyCountText, string.Format(GameConstants.OffsetMeasure.ReadyCountFormat, passed, GameConstants.OffsetMeasure.ReadyBeats));
        }
        else if (flow.State == OffsetMeasureState.Measuring)
        {
            float progress = OffsetMeasureRules.MeasureProgress(dspNow, flow.FirstBeatDsp);
            if (clockArc != null) clockArc.fillAmount = progress;
            if (clockHand != null) clockHand.localEulerAngles = new Vector3(0f, 0f, -360f * progress);
        }
    }

    /// <summary>측정 · 결과: 오차 막대 점 · 둘레 점 · 누른 횟수 · 중앙값</summary>
    private void RefreshMeasureMarks(bool isResult)
    {
        UITheme theme = UITheme.Current;
        IReadOnlyList<double> deltas = flow.Deltas;

        // 둘레 점: 누를 때마다 하나씩 (측정 박 수까지)
        LitClockDotCount = Mathf.Min(deltas.Count, clockDots.Count);
        for (int i = 0; i < clockDots.Count; i++)
            clockDots[i].color = i < LitClockDotCount ? theme.offsetMeasureDotOn : theme.offsetMeasureDotOff;
        if (flow.State == OffsetMeasureState.Measuring) clockCenterText.text = deltas.Count.ToString();

        // 막대 점: ±150ms 안만, 최근 BarDotPoolSize개. 측정 중에는 마지막 점만 크게 + 흰 테두리, 오래된 점은 옅게
        List<double> onBar = new List<double>();
        for (int i = 0; i < deltas.Count; i++) if (OffsetMeasureRules.IsOnBar(deltas[i])) onBar.Add(deltas[i]);
        int start = Mathf.Max(0, onBar.Count - barDots.Count);
        int shown = onBar.Count - start;
        bool lastIsNewest = deltas.Count > 0 && OffsetMeasureRules.IsOnBar(deltas[deltas.Count - 1]);
        for (int i = 0; i < barDots.Count; i++)
        {
            Image dot = barDots[i];
            if (i >= shown)
            {
                dot.gameObject.SetActive(false);
                continue;
            }

            double delta = onBar[start + i];
            int age = shown - 1 - i;
            bool isLast = !isResult && age == 0 && lastIsNewest;
            float size = isLast ? GameConstants.OffsetMeasure.BarLastDotSize : GameConstants.OffsetMeasure.BarDotSize;
            float alpha = isResult ? GameConstants.OffsetMeasure.BarResultDotAlpha
                : age < GameConstants.OffsetMeasure.BarRecentDotCount ? 1f : GameConstants.OffsetMeasure.BarOldDotAlpha;
            Color color = delta < 0 ? theme.judgeFast : theme.judgeSlow;
            color.a *= alpha;

            dot.gameObject.SetActive(true);
            dot.color = color;
            dot.rectTransform.sizeDelta = new Vector2(size, size);
            dot.rectTransform.anchoredPosition = new Vector2(OffsetMeasureRules.BarX(delta), 0f);
            dot.transform.SetAsLastSibling();
            if (isLast && barLastDotBorder != null)
            {
                float border = size + GameConstants.OffsetMeasure.BarLastDotBorder * 2f;
                barLastDotBorder.rectTransform.sizeDelta = new Vector2(border, border);
                barLastDotBorder.rectTransform.anchoredPosition = dot.rectTransform.anchoredPosition;
            }
        }

        bool showBorder = !isResult && shown > 0 && lastIsNewest;
        if (barLastDotBorder != null)
        {
            barLastDotBorder.gameObject.SetActive(showBorder);
            // 테두리는 마지막 점 바로 뒤(아래)에 그린다. 테두리를 맨 끝으로 보낸 뒤 마지막 점을 그 다음으로 보낸다
            // (SetSiblingIndex(마지막 점 순서)로 넣으면 테두리가 앞에 있을 때 점이 한 칸 밀려 테두리가 점을 덮는다)
            if (showBorder)
            {
                barLastDotBorder.transform.SetAsLastSibling();
                barDots[shown - 1].transform.SetAsLastSibling();
            }
        }

        bool showMedian = isResult && flow.Result.ValidCount > 0 && flow.Result.Outcome != OffsetMeasureOutcome.Fail;
        SetActive(barMedianLine != null ? barMedianLine.gameObject : null, showMedian);
        SetActive(barMedianMark != null ? barMedianMark.gameObject : null, showMedian);
        if (showMedian)
        {
            float x = OffsetMeasureRules.BarX(flow.Result.MedianMs);
            barMedianLine.rectTransform.anchoredPosition = new Vector2(x, barMedianLine.rectTransform.anchoredPosition.y);
            barMedianMark.rectTransform.anchoredPosition = new Vector2(x, barMedianMark.rectTransform.anchoredPosition.y);
            barMedianLine.transform.SetAsLastSibling();
        }
    }

    /// <summary>결과 글자: 적용 / 같음 / 실패</summary>
    private void RefreshResult()
    {
        UITheme theme = UITheme.Current;
        OffsetMeasureResult r = flow.Result;
        bool fail = r.Outcome == OffsetMeasureOutcome.Fail;
        bool same = r.Outcome == OffsetMeasureOutcome.Same;

        SetText(resultValueText, fail ? GameConstants.OffsetMeasure.ResultFailTitle : OffsetMeasureRules.FormatValue(r.RecommendedMs));
        resultValueText.color = fail ? theme.danger : theme.textPrimary;
        resultValueText.fontSize = fail ? GameConstants.OffsetMeasure.ResultFailTitleFontSize : GameConstants.OffsetMeasure.ResultValueFontSize;

        if (fail) SetText(resultMessageText, GameConstants.OffsetMeasure.ResultFailMessage);
        else if (same) SetText(resultMessageText, GameConstants.OffsetMeasure.ResultSameMessage);
        else SetText(resultMessageText, OffsetMeasureRules.BuildResultLine(r));
        resultMessageText.color = same ? theme.offsetMeasureSuccess : theme.textSecondary;

        SetActive(resultCompare, r.Outcome == OffsetMeasureOutcome.Apply);
        SetText(resultNowValueText, OffsetMeasureRules.FormatValue(r.CurrentOffsetMs));
        SetText(resultAfterValueText, OffsetMeasureRules.FormatValue(r.RecommendedMs));

        SetActive(resultDetailText != null ? resultDetailText.gameObject : null, !(r.Outcome == OffsetMeasureOutcome.Apply));
        SetText(resultDetailText, fail ? OffsetMeasureRules.BuildFailDetail(r) : GameConstants.OffsetMeasure.ResultSameDetail);
        resultDetailText.color = fail ? theme.textSecondary : theme.textDescription;
        SetActive(resultTipText != null ? resultTipText.gameObject : null, fail);
        SetActive(resultValidText != null ? resultValidText.gameObject : null, !fail);
        SetText(resultValidText, same ? string.Format(GameConstants.OffsetMeasure.ResultValidFormat, r.ValidCount, r.PressCount) : OffsetMeasureRules.BuildValidLine(r));
    }

    /// <summary>
    /// 버튼 줄: 안내 [취소][측정 시작], 적용 [다시 측정][취소][적용], 같음 [다시 측정][확인], 실패 [취소][다시 측정]. 준비 · 측정은 숨긴다.
    /// 오른쪽 끝 버튼이 강조(하늘) · 처음 선택이고, ←→는 보이는 버튼 사이만 오간다 (끝에서 멈춤).
    /// </summary>
    private void ShowButtons(OffsetMeasureState state)
    {
        List<Button> order = new List<Button>();
        if (state == OffsetMeasureState.Guide) { order.Add(cancelButton); order.Add(startButton); }
        else if (state == OffsetMeasureState.Result)
        {
            switch (flow.Result.Outcome)
            {
                case OffsetMeasureOutcome.Apply: order.Add(retryButton); order.Add(cancelButton); order.Add(applyButton); break;
                case OffsetMeasureOutcome.Same: order.Add(retryButton); order.Add(okButton); break;
                default: order.Add(cancelButton); order.Add(retryButton); break;
            }
        }

        bool show = order.Count > 0;
        SetActive(buttonsRow != null ? buttonsRow.gameObject : null, show);
        if (buttonsRow != null)
        {
            float y = state == OffsetMeasureState.Guide ? GameConstants.OffsetMeasure.GuideButtonsY : GameConstants.OffsetMeasure.ResultButtonsY;
            buttonsRow.anchoredPosition = new Vector2(buttonsRow.anchoredPosition.x, -y);
        }

        foreach (Button button in AllButtons)
        {
            bool visible = order.Contains(button);
            button.gameObject.SetActive(visible);
            button.interactable = visible;
        }

        for (int i = 0; i < order.Count; i++)
        {
            Button button = order[i];
            button.transform.SetSiblingIndex(i);
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? order[i - 1] : null,
                selectOnRight = i < order.Count - 1 ? order[i + 1] : null
            };
            bool primary = i == order.Count - 1;
            UIThemePaint.PopupButton(button.targetGraphic, FindBorder(button), LabelOf(button), primary ? PopupButtonStyle.Accent : PopupButtonStyle.Normal);
        }
        SetText(retryText, order.Count > 0 && order[order.Count - 1] == retryButton
            ? string.Format(GameConstants.OffsetMeasure.ButtonEnFormat, GameConstants.OffsetMeasure.ButtonRetry, GameConstants.OffsetMeasure.ButtonRetryEn)
            : GameConstants.OffsetMeasure.ButtonRetry);

        if (show && buttonsRow != null) LayoutRebuilder.ForceRebuildLayoutImmediate(buttonsRow);
        if (show && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(order[order.Count - 1].gameObject);
    }

    /// <summary>키 안내: 안내 = Enter 시작 · ESC 닫기, 준비 = ESC 취소, 측정 = 키 누르기 · ESC 취소, 결과 = 숨김 (버튼 자리)</summary>
    private void RefreshKeyGuide(OffsetMeasureState state)
    {
        if (keyGuideBar == null) return;
        bool show = state != OffsetMeasureState.Result;
        keyGuideBar.gameObject.SetActive(show);
        if (!show) return;

        keyGuideBar.SetVisible(GameConstants.OffsetMeasure.KeyTapId, state == OffsetMeasureState.Measuring);
        keyGuideBar.SetVisible(GameConstants.OffsetMeasure.KeyStartId, state == OffsetMeasureState.Guide);
        keyGuideBar.SetVisible(GameConstants.OffsetMeasure.KeyCloseId, state == OffsetMeasureState.Guide);
        keyGuideBar.SetVisible(GameConstants.OffsetMeasure.KeyCancelId, state == OffsetMeasureState.Ready || state == OffsetMeasureState.Measuring);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)keyGuideBar.transform);
    }

    // ───── Init ─────

    private void InitTexts()
    {
        SetText(titleText, GameConstants.OffsetMeasure.Title);
        SetText(titleEnText, GameConstants.OffsetMeasure.TitleEn);
        SetText(closeText, GameConstants.Settings.CloseLabel);

        SetText(guideHeadingText, GameConstants.OffsetMeasure.GuideHeading);
        SetText(guideLineText, GameConstants.OffsetMeasure.GuideLine);
        SetText(guideKeysLabelText, GameConstants.OffsetMeasure.GuideKeysLabel);
        SetText(guideKeysOrText, GameConstants.OffsetMeasure.GuideKeysOr);
        SetText(guideSummaryText, OffsetMeasureRules.BuildGuideSummary());
        SetText(guideCurrentOffsetLabelText, GameConstants.OffsetMeasure.GuideCurrentOffsetLabel);
        SetText(guideMusicNoticeText, GameConstants.OffsetMeasure.GuideMusicNotice);
        SetText(guideSfxWarningText, GameConstants.OffsetMeasure.GuideSfxMutedWarning);
        SetText(guideNotesText, GameConstants.OffsetMeasure.GuideNotes);

        SetText(readyHeadingText, GameConstants.OffsetMeasure.ReadyHeading);
        SetText(readySubText, GameConstants.OffsetMeasure.ReadySub);
        SetText(measureHeadingText, GameConstants.OffsetMeasure.MeasureHeading);

        SetText(barFastText, GameConstants.OffsetMeasure.BarFast);
        SetText(barFastEnText, GameConstants.OffsetMeasure.BarFastEn);
        SetText(barSlowText, GameConstants.OffsetMeasure.BarSlow);
        SetText(barSlowEnText, GameConstants.OffsetMeasure.BarSlowEn);
        SetText(barZeroText, GameConstants.OffsetMeasure.BarZero);
        SetText(barMedianMark, GameConstants.OffsetMeasure.MedianMark);

        SetText(resultHeadingText, GameConstants.OffsetMeasure.ResultHeading);
        SetText(resultNowLabelText, GameConstants.OffsetMeasure.ResultNowLabel);
        SetText(resultAfterLabelText, GameConstants.OffsetMeasure.ResultAfterLabel);
        SetText(resultArrowText, GameConstants.OffsetMeasure.ResultArrow);
        SetText(resultTipText, GameConstants.OffsetMeasure.ResultFailTip);

        SetText(cancelText, GameConstants.OffsetMeasure.ButtonCancel);
        SetText(startText, string.Format(GameConstants.OffsetMeasure.ButtonEnFormat, GameConstants.OffsetMeasure.ButtonStart, GameConstants.OffsetMeasure.ButtonStartEn));
        SetText(retryText, GameConstants.OffsetMeasure.ButtonRetry);
        SetText(applyText, string.Format(GameConstants.OffsetMeasure.ButtonEnFormat, GameConstants.OffsetMeasure.ButtonApply, GameConstants.OffsetMeasure.ButtonApplyEn));
        SetText(okText, string.Format(GameConstants.OffsetMeasure.ButtonEnFormat, GameConstants.OffsetMeasure.ButtonOk, GameConstants.OffsetMeasure.ButtonOkEn));
    }

    /// <summary>
    /// 누르는 키 칩: 입력 에셋 OffsetMeasure/Tap의 키보드 바인딩 이름을 읽어 마지막(Space) 앞에 "또는"을 둔다. 키 안내 줄의 키 글자도 여기서 만든다.
    /// </summary>
    private void InitGuideKeys()
    {
        List<string> names = ReadTapKeyNames();
        foreach (GameObject cap in guideKeyCaps) if (cap != null) Destroy(cap);
        guideKeyCaps.Clear();
        if (guideKeyCapTemplate == null || guideKeysRow == null)
        {
            Debug.LogWarning($"{LogPrefix} 누르는 키 줄(Keys · Img_KeyCap)이 연결되지 않았습니다.", this);
        }
        else
        {
            guideKeyCapTemplate.gameObject.SetActive(false);
            for (int i = 0; i < names.Count; i++)
            {
                GameObject cap = Instantiate(guideKeyCapTemplate.gameObject, guideKeysRow);
                cap.name = guideKeyCapTemplate.name;
                cap.SetActive(true);
                TMP_Text label = cap.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = names[i];
                guideKeyCaps.Add(cap);
            }
            // "또는"은 마지막 키 앞에
            if (guideKeysOrText != null && names.Count > 1)
                guideKeysOrText.transform.SetSiblingIndex(guideKeyCaps[names.Count - 1].transform.GetSiblingIndex());
        }

        List<string> lanes = names.Count > 1 ? names.GetRange(0, names.Count - 1) : names;
        tapKeysText = string.Join(GameConstants.OffsetMeasure.KeyJoin, lanes) +
                      (names.Count > 1 ? GameConstants.OffsetMeasure.KeySpaceJoin + names[names.Count - 1] : string.Empty);
    }

    /// <summary>Tap 액션의 키보드 바인딩 이름 (A · S · ; · ' · Space). 못 읽으면 GameConstants의 대체 이름</summary>
    private List<string> ReadTapKeyNames()
    {
        List<string> names = new List<string>();
        InputAction action = tapAction != null ? tapAction.action : null;
        if (action != null)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || binding.isPartOfComposite) continue;
                if (string.IsNullOrEmpty(binding.effectivePath) || !binding.effectivePath.StartsWith("<Keyboard>")) continue;
                string text = KeyGuideBar.ShortKeyName(action.GetBindingDisplayString(i));
                if (!string.IsNullOrEmpty(text)) names.Add(text);
            }
        }
        if (names.Count == 0)
        {
            Debug.LogWarning($"{LogPrefix} OffsetMeasure/Tap 바인딩을 읽지 못해 대체 키 이름을 씁니다.", this);
            names.AddRange(GameConstants.OffsetMeasure.TapKeyFallbacks);
        }
        return names;
    }

    /// <summary>둘레 점 20개(12시부터 시계 방향) · 준비 점 4개(12 · 3 · 6 · 9시)를 만든다</summary>
    private void InitClock()
    {
        CreateRingDots(clockDotTemplate, clockDots, GameConstants.OffsetMeasure.MeasureBeats, GameConstants.OffsetMeasure.ClockDotSize);
        CreateRingDots(readyDotTemplate, readyDots, GameConstants.OffsetMeasure.ReadyBeats, GameConstants.OffsetMeasure.ReadyDotSize);

        if (clockArc != null)
        {
            clockArc.type = Image.Type.Filled;
            clockArc.fillMethod = Image.FillMethod.Radial360;
            clockArc.fillOrigin = (int)Image.Origin360.Top;
            clockArc.fillClockwise = true;
            clockArc.fillAmount = 0f;
        }
        if (clockHand != null) clockHand.localEulerAngles = Vector3.zero;
    }

    private void CreateRingDots(Image template, List<Image> list, int count, float size)
    {
        foreach (Image dot in list) if (dot != null) Destroy(dot.gameObject);
        list.Clear();
        if (template == null) return;

        template.gameObject.SetActive(false);
        for (int i = 0; i < count; i++)
        {
            Image dot = Instantiate(template, template.transform.parent);
            dot.name = template.name;
            float angle = OffsetMeasureRules.DotAngle(i, count) * Mathf.Deg2Rad;
            float r = GameConstants.OffsetMeasure.ClockDotRadius;
            // 12시 = (0, r), 시계 방향 = x 증가 (각도는 − 방향)
            dot.rectTransform.anchoredPosition = new Vector2(-Mathf.Sin(angle) * r, Mathf.Cos(angle) * r);
            dot.rectTransform.sizeDelta = new Vector2(size, size);
            dot.gameObject.SetActive(false);
            list.Add(dot);
        }
    }

    /// <summary>막대 눈금(50ms마다, 0 제외)과 입력 점 틀을 만든다</summary>
    private void InitBar()
    {
        float halfWidth = GameConstants.OffsetMeasure.BarWidth * 0.5f;
        if (barGoodZone != null)
        {
            float zone = OffsetMeasureRules.BarX(GameConstants.OffsetMeasure.BarGoodZoneMs) * 2f;
            barGoodZone.rectTransform.sizeDelta = new Vector2(zone, barGoodZone.rectTransform.sizeDelta.y);
        }

        if (barTickTemplate != null)
        {
            barTickTemplate.gameObject.SetActive(false);
            Transform parent = barTickTemplate.transform.parent;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child != barTickTemplate.transform && child.name == barTickTemplate.name) Destroy(child.gameObject);
            }
            double step = GameConstants.OffsetMeasure.BarTickMs;
            for (double ms = -GameConstants.OffsetMeasure.BarRangeMs + step; ms < GameConstants.OffsetMeasure.BarRangeMs - 0.5; ms += step)
            {
                if (Math.Abs(ms) < 0.5) continue;
                Image tick = Instantiate(barTickTemplate, parent);
                tick.name = barTickTemplate.name;
                tick.rectTransform.anchoredPosition = new Vector2(OffsetMeasureRules.BarX(ms), 0f);
                tick.gameObject.SetActive(true);
            }
        }

        foreach (Image dot in barDots) if (dot != null) Destroy(dot.gameObject);
        barDots.Clear();
        if (barDotTemplate != null)
        {
            barDotTemplate.gameObject.SetActive(false);
            for (int i = 0; i < GameConstants.OffsetMeasure.BarDotPoolSize; i++)
            {
                Image dot = Instantiate(barDotTemplate, barDotTemplate.transform.parent);
                dot.name = barDotTemplate.name;
                dot.gameObject.SetActive(false);
                barDots.Add(dot);
            }
        }
        if (barLastDotBorder != null) barLastDotBorder.gameObject.SetActive(false);
        if (halfWidth <= 0f) Debug.LogWarning($"{LogPrefix} 막대 폭이 0입니다.", this);
    }

    private void InitKeyGuide()
    {
        if (keyGuideBar == null)
        {
            Debug.LogWarning($"{LogPrefix} keyGuideBar가 연결되지 않았습니다.", this);
            return;
        }
        keyGuideBar.Init(new List<KeyGuideEntry>
        {
            new KeyGuideEntry(GameConstants.OffsetMeasure.KeyTap, KeyGuideKey.Fixed(tapKeysText)).WithId(GameConstants.OffsetMeasure.KeyTapId),
            new KeyGuideEntry(GameConstants.OffsetMeasure.KeyStart, KeyGuideKey.Fixed(GameConstants.KeyGuide.EnterKey)).WithId(GameConstants.OffsetMeasure.KeyStartId),
            new KeyGuideEntry(GameConstants.OffsetMeasure.KeyClose, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey)).WithId(GameConstants.OffsetMeasure.KeyCloseId),
            new KeyGuideEntry(GameConstants.OffsetMeasure.KeyCancel, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey)).WithId(GameConstants.OffsetMeasure.KeyCancelId)
        });
    }

    /// <summary>측정 전용 색 (UITheme): 막대 · 눈금 · 0 선 · 초록 칸 · 중앙값 · 시계 · 음표 · FAST/SLOW 글자</summary>
    private void PaintColors()
    {
        UITheme theme = UITheme.Current;
        if (barBackground != null) barBackground.color = theme.offsetMeasureBar;
        if (barGoodZone != null) barGoodZone.color = theme.offsetMeasureGoodZone;
        if (barZeroLine != null) barZeroLine.color = theme.offsetMeasureZeroLine;
        if (barTickTemplate != null)
        {
            foreach (Transform child in barTickTemplate.transform.parent)
                if (child.name == barTickTemplate.name && child.TryGetComponent(out Image tick)) tick.color = theme.offsetMeasureTick;
        }
        if (barLastDotBorder != null) barLastDotBorder.color = theme.offsetMeasureLastDotBorder;
        if (barMedianLine != null) barMedianLine.color = theme.offsetMeasureMedian;
        if (barMedianMark != null) barMedianMark.color = theme.offsetMeasureMedian;
        if (barFastText != null) barFastText.color = theme.judgeFast;
        if (barFastEnText != null) barFastEnText.color = theme.judgeFast;
        if (barSlowText != null) barSlowText.color = theme.judgeSlow;
        if (barSlowEnText != null) barSlowEnText.color = theme.judgeSlow;

        if (clockTrack != null) clockTrack.color = theme.offsetMeasureClockTrack;
        if (clockArc != null) clockArc.color = Color.white;   // 색은 이미지 (인게임 진행 시계와 같음)
        if (clockHand != null && clockHand.TryGetComponent(out Image hand)) hand.color = Color.white;
        if (clockHandCap != null) clockHandCap.color = Color.white;
        if (clockCenterDot != null) clockCenterDot.color = theme.offsetMeasureNote;
        if (guideNotesText != null) guideNotesText.color = theme.offsetMeasureNote;
        if (guideSfxWarningText != null) guideSfxWarningText.color = theme.danger;
        if (resultAfterLabelText != null) resultAfterLabelText.color = theme.accent;
        if (resultAfterValueText != null) resultAfterValueText.color = theme.accent;
        foreach (Image dot in clockDots) dot.color = theme.offsetMeasureDotOff;
        foreach (Image dot in readyDots) dot.color = theme.offsetMeasureDotOff;
    }

    // ───── 입력 · 소리 ─────

    private void SubscribeTap()
    {
        if (isTapSubscribed) return;
        if (tapAction == null || tapAction.action == null)
        {
            Debug.LogWarning($"{LogPrefix} tapAction(OffsetMeasure/Tap)이 연결되지 않아 박 입력을 받을 수 없습니다.", this);
            return;
        }
        tapAction.action.performed += OnTap;
        tapAction.action.Enable();
        isTapSubscribed = true;
    }

    /// <summary>액션은 입력 에셋의 것이라 Disable하지 않고 구독만 끊는다</summary>
    private void UnsubscribeTap()
    {
        if (!isTapSubscribed) return;
        if (tapAction != null && tapAction.action != null) tapAction.action.performed -= OnTap;
        isTapSubscribed = false;
    }

    /// <summary>열린 동안 노래 · 미리 듣기 · BGM 소리만 끈다 (재생 위치 · 곡 시간은 그대로)</summary>
    private void SetMusicMuted(bool muted)
    {
        if (!SoundManager.HasInstance) return;
        SoundManager sound = GameManager.Sound;
        sound.MeasureMusicMultiplier = muted ? 0f : 1f;
        Debug.Log($"{LogPrefix} 음악 {(muted ? "줄임 (계수 0)" : "복귀 (계수 1)")}: 노래 위치 {sound.MusicSourceTime:0.###}초 · 곡 시간 {sound.SongTime:0.###}초 · " +
                  $"미리 듣기 위치 {sound.PreviewPosition:0.###}초 · BGM 위치 {sound.BgmPosition:0.###}초, " +
                  $"실제 음량 노래 {sound.MusicSourceVolume:0.###} · 미리 듣기 {sound.PreviewSourceVolume:0.###} · BGM {sound.BgmSourceVolume(sound.BgmActiveIndex):0.###}", this);
    }

    // ───── 도우미 ─────

    private static int CurrentOffsetMs => SettingsManager.HasInstance ? GameManager.Settings.OffsetMs : 0;

    /// <summary>박 소리에 실제로 걸리는 음량 = 메인 × 효과음</summary>
    private static float EffectiveSfxVolume => SoundManager.HasInstance ? GameManager.Sound.MasterVolume * GameManager.Sound.SfxVolume : 1f;

    private IEnumerable<Button> AllButtons
    {
        get
        {
            yield return retryButton;
            yield return cancelButton;
            yield return startButton;
            yield return applyButton;
            yield return okButton;
        }
    }

    private TMP_Text LabelOf(Button button)
    {
        if (button == retryButton) return retryText;
        if (button == cancelButton) return cancelText;
        if (button == startButton) return startText;
        if (button == applyButton) return applyText;
        return okText;
    }

    private static Graphic FindBorder(Button button)
    {
        Transform border = button.transform.Find(GameConstants.OffsetMeasure.ButtonBorderName);
        return border != null ? border.GetComponent<Graphic>() : null;
    }

    private static void SetTextY(TMP_Text text, float y)
    {
        if (text != null) text.rectTransform.anchoredPosition = new Vector2(text.rectTransform.anchoredPosition.x, y);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active) target.SetActive(active);
    }

    private void SetText(TMP_Text text, string value)
    {
        if (text == null)
        {
            Debug.LogWarning($"{LogPrefix} 글자 칸이 연결되지 않았습니다: \"{value}\"", this);
            return;
        }
        text.text = value;
    }

    private void RemoveListeners()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(OnClickClose);
        if (startButton != null) startButton.onClick.RemoveListener(OnClickStart);
        if (retryButton != null) retryButton.onClick.RemoveListener(OnClickStart);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(OnClickClose);
        if (applyButton != null) applyButton.onClick.RemoveListener(OnClickApply);
        if (okButton != null) okButton.onClick.RemoveListener(OnClickClose);
    }
}
