using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// 인게임 화면 UI (기획서 3-4, 배치 11/13 · 톤 11/18 라벤더 안개 · 11/19 배경·BGA 개편 · 12/3 정보 카드 리디자인). InGameScene이 Init()을 호출한다.
/// - 왼쪽 정보 카드 3장(곡 정보 · 점수·판정 · 배속·밝기)을 InfoCards(VerticalLayoutGroup, spacing 18)로 묶어 화면 왼쪽 세로 가운데(x 60~680, y 189~891)에 둔다.
///   카드는 #FAF8FD 94% + 흰 2px 테두리, 모서리 14 (배경 밝기와 상관없이 고정, 뒤 흐림 없음). 크기 · 좌표는 GameConstants.InGameInfoCard.
/// - 곡 정보 카드(Img_SongInfo, 150): Img_Album(118) + 오른쪽 3줄 (곡 제목 Bold 34 + 테스트 플레이 뱃지 / 난이도·CUSTOM 뱃지 + 채보 이름 + Lv. / "BPM" + 지금 곡 시간 위치의 BPM).
///   무엇을 보일지는 InGameHudRules.BuildSongInfo가 정한다. 진행 바는 없다 (12/3: 진행 시계로 옮김).
/// - 점수·판정 카드(Img_JudgePanel, 444): 위 270px 진행 시계(ProgressClock, 왼쪽) + RATE · SCORE(오른쪽) / 구분선 / 판정 4칸 가로 + FAST/SLOW 게이지 (Img_JudgePanel 스크립트, SCORE 숫자만 이 스크립트).
///   진행 시계: Img_ProgressTrack(#2C2838 16%) → Img_ProgressTicks → Img_ProgressArc(Filled Radial360, 위에서 시계 방향) → Txt_Progress → Img_ProgressHand + Img_ProgressHandCap
///   순서로 쌓아 바늘이 퍼센트 글자 위로 지나간다. fillAmount · 바늘 각도 · 퍼센트는 InGameHudRules.Clock…(곡 시간 기준 진행률).
/// - 배속·밝기 카드(Img_SpeedBrightnessCard, 72): 배속 · 배경 밝기 값과 키. 늘 보이고 값이 바뀌면 숫자·막대만 바뀐다.
/// - 기어 위쪽 콤보(Txt_Combo: 오름·쉬면 숨기기 애니메이션), 판정선 위 판정 글자 이미지(Img_Judge)와 그 위 FAST/SLOW 이미지(Img_FastSlow), 안내 문구, 재개 카운트다운.
///   판정 글자·FAST/SLOW는 색·그라데이션·빛이 들어 있는 이미지(JudgeSprites, Resources/Images/InGame/Judge/)라 색을 칠하지 않는다 (11/19).
/// - 재개 카운트다운 (기획서 3-7 ③): 일시정지 메뉴가 닫힌 뒤 블러 없이 덮개(Img_CountdownDim, rgba(36,32,46) 28%)만 깔고
///   기어 가운데에 흰 숫자(180, 하늘색 빛 = TMP Underlay) 3 → 2 → 1. 끝나면 덮개도 숨긴다.
///   보일 때마다 덮개·숫자를 맨 앞(마지막 형제)으로 옮긴다: 일시정지 팝업은 열 때마다 맨 앞으로 가므로(UIPopup.Open),
///   그대로 두면 닫히는 일시정지 팝업(뒤 화면 캡처 블러 + 패널)이 페이드 동안 숫자를 덮는다.
///   FAST/SLOW를 띄울지는 InGameScene이 FastSlowRules로 정해 넘긴다 (이 스크립트는 규칙을 판단하지 않는다).
///   콤보·판정 글자·FAST/SLOW 애니메이션은 TickAnimations로만 흐른다 (일시정지·카운트다운 중에는 InGameScene이 부르지 않아 멈춤).
/// - 색은 모두 UITheme에서 Init 때 읽는다 (씬에 색을 직렬화하지 않는다):
///   왼쪽 패널은 메뉴 묶음(글자·판정 이름·난이도 뱃지·포인트색) + 인게임 패널 색(inGamePanel 등), 기어 위 콤보는 인게임 묶음(밝은 색).
///   판정 패널 PERFECT 이름은 금 → 분홍 가로 그라데이션 (UIThemePaint.JudgeText).
///   바뀌지 않는 그래픽은 UIThemeColor 역할로 칠하고(UIThemeColor.ApplyAll), 바뀌는 색은 여기서 칠한다.
/// - 플레이 중 배속·배경 밝기를 바꾸면 배속·밝기 카드의 값만 바뀐다 (따로 뜨는 글자 없음).
/// - 결과는 결과 씬(ResultScene)이 보여준다.
/// - 플레이 중 숫자는 TMP SetText(형식, 숫자)로 바꿔 GC 할당을 만들지 않는다 (점수는 곡 선택·결과와 같은 FormatScore, 바뀔 때만).
///   진행 시계는 호의 fillAmount · 바늘 rotation만 바꾸고, 퍼센트 글자는 숫자가 바뀔 때만 쓴다.
/// </summary>
public class Canvas_InGame : UIBase
{
    [Header("⑧ 곡 정보 카드 (Img_SongInfo)")]
    [Tooltip("앨범 칸 (Img_Album, RoundedRect10 + Mask). 앨범이 없으면 이 칸의 빈 앨범 색이 보인다")]
    [SerializeField] private Image albumFrame;
    [Tooltip("앨범 이미지 (Img_Album/Img_AlbumCover). 진입 데이터 곡의 SongData.Cover")]
    [SerializeField] private Image albumImage;
    [Tooltip("곡 제목 (Txt_SongTitle, 넘치면 제목 칸 TitleViewport 안에서 흐른다)")]
    [SerializeField] private TMP_Text songTitleText;
    [Tooltip("채보 뱃지 배경 (Img_ChartBadge). 공식은 메뉴용 난이도 색, 나만의 채보는 CUSTOM 색")]
    [SerializeField] private Image chartBadgeImage;
    [Tooltip("채보 뱃지 글자 (Img_ChartBadge/Txt_ChartBadge, 흰색)")]
    [SerializeField] private TMP_Text chartBadgeText;
    [Tooltip("나만의 채보 이름 (Txt_ChartName). 나만의 채보일 때만 켜고, 넘치면 이 글자만 줄임표")]
    [SerializeField] private TMP_Text chartNameText;
    [Tooltip("레벨 (Txt_Level, \"Lv.3\"). 항상 보인다")]
    [SerializeField] private TMP_Text levelText;
    [Tooltip("3줄 BPM 라벨 (BpmRow/Txt_BpmTitle, \"BPM\" 14 보조 글자색)")]
    [SerializeField] private TMP_Text bpmTitleText;
    [Tooltip("3줄 BPM 값 (BpmRow/Txt_Bpm, \"150.61\" 22 기본 글자색). 지금 곡 시간 위치의 BPM")]
    [SerializeField] private TMP_Text bpmText;
    [Tooltip("테스트 플레이 뱃지 (Img_TestPlay, 포인트색). 테스트 플레이일 때만 켠다")]
    [SerializeField] private GameObject testPlayBadge;
    [Tooltip("테스트 플레이 뱃지 글자 (Img_TestPlay/Txt_TestPlay)")]
    [SerializeField] private TMP_Text testPlayText;

    [Header("진행 시계 (Img_JudgePanel/ProgressClock)")]
    [Tooltip("테두리 원 (Img_ProgressTrack, Progress_Track, #2C2838 16%)")]
    [SerializeField] private Image progressTrack;
    [Tooltip("12시각 눈금 (Img_ProgressTicks, Progress_Ticks, 색은 이미지)")]
    [SerializeField] private Image progressTicks;
    [Tooltip("진행 호 (Img_ProgressArc, Progress_Arc, Filled · Radial360 · Origin Top · Clockwise, 색은 이미지)")]
    [SerializeField] private Image progressArc;
    [Tooltip("퍼센트 글자 (Txt_Progress, \"37%\" Bold 28, 중심에서 아래로 44)")]
    [SerializeField] private TMP_Text progressText;
    [Tooltip("바늘 (Img_ProgressHand, Progress_Hand, pivot = 바늘 축, rotation z = −360 × 진행률)")]
    [SerializeField] private Image progressHand;
    [Tooltip("바늘 축 (Img_ProgressHandCap, Progress_HandCap)")]
    [SerializeField] private Image progressHandCap;
    [Tooltip("입장 연출 때 12시 눈금 왼쪽 반을 채우는 눈금 사본 (Img_ProgressTicksStart, Progress_Ticks, Filled · Radial360 · Origin Top · 반시계). 평소 꺼 둔다")]
    [SerializeField] private Image progressTicksStart;

    [Header("곡 끝 진행 시계 반짝 (12/3, 판정 뒤 0 ~ 0.4초, InGameEndTimeline). 평소 꺼 둔다")]
    [Tooltip("진행 호 빛 번짐 (Img_ProgressArcGlow × 5, Progress_Arc 사본을 반지름을 조금씩 바꿔 겹쳐 두께 16의 흐린 빛으로, 호 아래)")]
    [SerializeField] private Image[] progressArcGlows;
    [Tooltip("하늘색 링 (Img_EndFlashRing, Fx_Ring, 반지름 96 → 140)")]
    [SerializeField] private Image endFlashRing;
    [Tooltip("12시 네 갈래 별 (Img_EndFlashStarV · Img_EndFlashStarH, Fx_Diamond를 세로 · 가로로 겹침)")]
    [SerializeField] private Image endFlashStarVertical;
    [SerializeField] private Image endFlashStarHorizontal;
    [Tooltip("12시 흰 점 (Img_EndFlashDot, Clock_Dot, 지름 8)")]
    [SerializeField] private Image endFlashDot;

    /// <summary>마지막 SetEndTime의 판정 뒤 곡 시간 (초, 확인용, 아직이면 음수)</summary>
    public float EndWaited { get; private set; } = -1f;

    /// <summary>마지막으로 적용한 반짝 모습 (확인용)</summary>
    public InGameEndFlashFrame EndFlash { get; private set; } = InGameEndTimeline.Hidden;

    [Header("입장 연출 (12/3): 카드 3장 (위부터 Img_SongInfo · Img_JudgePanel · Img_SpeedBrightnessCard)")]
    [Tooltip("카드 묶음 (InfoCards, VerticalLayoutGroup). 연출 동안 레이아웃을 잠깐 꺼 카드 x 오프셋이 덮이지 않게 한다")]
    [SerializeField] private RectTransform infoCards;
    [Tooltip("카드 알파 (카드마다 CanvasGroup, 위부터)")]
    [SerializeField] private CanvasGroup[] cardGroups;

    /// <summary>카드 최종 위치 (PrepareIntro에서 레이아웃을 한 번 계산해 저장)</summary>
    private Vector2[] cardBasePositions = new Vector2[0];

    /// <summary>입장 연출 동안 끈 카드 묶음 레이아웃 (끝나면 다시 켠다)</summary>
    private VerticalLayoutGroup infoCardsLayout;

    [Header("곡 끝 FULL COMBO / ALL PERFECT 연출 (ClearBanner, 위쪽 맨 앞)")]
    [SerializeField] private ClearBanner clearBanner;

    [Header("배속·밝기 카드 (Img_SpeedBrightnessCard, 왼쪽 아래)")]
    [SerializeField] private Img_SpeedBrightnessCard speedBrightnessCard;

    [Header("⑥ 판정 패널 (Img_JudgePanel)")]
    [Tooltip("판정 개수·FAST/SLOW·RATE. 점수는 scoreText")]
    [SerializeField] private Img_JudgePanel judgePanel;
    [Tooltip("점수 (Img_JudgePanel/Img_ScoreBox/Txt_Score, 오른쪽 아래)")]
    [SerializeField] private TMP_Text scoreText;

    [Header("화면 가운데 (기어 위)")]
    [Tooltip("판정 글자 이미지 (Img_Judge, 판정선 위). 등장·유지·퇴장 애니메이션을 맡는다")]
    [FormerlySerializedAs("judgeText")]
    [SerializeField] private Img_Judge judgeImage;
    [Tooltip("판정 글자 위 FAST / SLOW 이미지 (Img_FastSlow, GREAT · GOOD일 때만). 자기 시간만큼 유지 뒤 사라진다")]
    [FormerlySerializedAs("fastSlowText")]
    [SerializeField] private Img_FastSlow fastSlowImage;
    [Tooltip("콤보 숫자 (Combo/Txt_Combo). 오름·쉬면 숨기기 애니메이션을 맡는다")]
    [SerializeField] private Txt_Combo comboText;
    [Tooltip("콤보 숫자 위 제목 (Combo/Txt_ComboTitle). 움직이지 않는다")]
    [SerializeField] private TMP_Text comboTitleText;
    [Tooltip("불러오기 실패 등 안내 문구 (Txt_Message)")]
    [SerializeField] private TMP_Text messageText;
    [Tooltip("일시정지 후 재개 카운트다운 숫자 (Txt_Countdown, 화면 가운데)")]
    [SerializeField] private TMP_Text countdownText;
    [Tooltip("카운트다운 덮개 (Img_CountdownDim, 화면 전체, UIThemeColor 역할 PopupCountdownDim)")]
    [SerializeField] private GameObject countdownDim;

    /// <summary>테스트 플레이 뱃지 글자 좌우 여백 (px)</summary>
    private const float BadgePaddingX = 12f;

    /// <summary>점수 칸에 마지막으로 쓴 값 (같으면 다시 쓰지 않는다)</summary>
    private int shownScore = -1;

    /// <summary>BPM 칸에 마지막으로 쓴 값 (같으면 다시 쓰지 않는다, 음수면 아직 안 씀)</summary>
    private float shownBpm = -1f;

    /// <summary>진행 시계에 마지막으로 쓴 진행률 (음수면 아직 안 씀)</summary>
    private float shownProgress = -1f;

    /// <summary>퍼센트 글자에 마지막으로 쓴 숫자 (음수면 아직 안 씀)</summary>
    private int shownPercent = -1;

    /// <summary>카운트다운 숫자 빛 (Underlay를 켠 머티리얼 사본, 처음 한 번 만든다)</summary>
    private Material countdownGlowMaterial;

    /// <summary>카운트다운 빛 퍼짐 · 부드러움 (TMP Underlay)</summary>
    private const float CountdownGlowDilate = 0.4f;
    private const float CountdownGlowSoftness = 0.7f;

    /// <summary>카운트다운이 보이는 중이면 true (확인용)</summary>
    public bool IsCountdownShown => countdownText != null && countdownText.gameObject.activeSelf;

    /// <summary>카운트다운 덮개 (확인용)</summary>
    public GameObject CountdownDim => countdownDim;

    /// <summary>카운트다운 숫자 (확인용)</summary>
    public TMP_Text CountdownText => countdownText;

    /// <summary>
    /// 테마 색을 칠하고, 곡 정보 카드·테스트 플레이 뱃지를 채우고, 점수·콤보·진행 시계를 비운다.
    /// </summary>
    /// <param name="cover">곡 앨범 (SongData.Cover). 없으면 빈 앨범 색</param>
    /// <param name="keys">배속·밝기 카드 키 이름 (입력 에셋 바인딩에서 읽은 것)</param>
    /// <param name="brightness">시작 배경 밝기 (%, 배속·밝기 카드에 표시)</param>
    /// <param name="bpm">시작 위치의 BPM (곡 정보 3줄)</param>
    /// <param name="chartType">채보 종류 (ChartData.type). 공식이면 난이도 뱃지, 나만의 채보면 CUSTOM 뱃지 + 채보 이름</param>
    /// <param name="difficulty">난이도 이름 (ChartData.difficulty)</param>
    /// <param name="isAutoPlay">자동 플레이면 테스트 플레이 표시에 "자동 플레이"를 함께 쓴다</param>
    /// <param name="scrollMultiplier">시작 배속 (배속·밝기 카드에 표시)</param>
    /// <param name="score">이번 판의 점수 계산 (판정 패널의 시작 값: 판정 0개, 정확도 0.00%)</param>
    public void Init(string songTitle, Sprite cover, ChartType chartType, string difficulty, string chartName, int level,
        bool isTestPlay, bool isAutoPlay, float scrollMultiplier, int brightness, float bpm, SpeedBrightnessKeys keys, ScoreCalculator score)
    {
        UITheme theme = UITheme.Current;
        UIThemeColor.ApplyAll(gameObject);

        SongInfoDisplay info = InGameHudRules.BuildSongInfo(chartType, difficulty, chartName, level, isTestPlay, isAutoPlay);
        SetAlbum(cover);
        songTitleText.text = songTitle ?? string.Empty;
        chartBadgeText.text = info.BadgeText;
        UIThemePaint.Badge(chartBadgeImage, chartBadgeText, GetBadgeColor(theme, info));
        chartNameText.text = info.ChartName;
        chartNameText.gameObject.SetActive(info.ShowChartName);
        levelText.text = info.LevelText;
        testPlayText.text = info.TestPlayText;
        testPlayBadge.SetActive(info.ShowTestPlay);
        // 줄 안에서 줄어들지 않을 것(테스트 플레이 뱃지·Lv.)은 글자 폭을 최소 폭으로 둔다.
        // 넘치면 최소 폭 0인 곡 제목 칸·채보 이름만 줄어든다 (제목은 칸 안에서 흐르고, 채보 이름은 줄임표)
        FitWidthToText(testPlayBadge, testPlayText, BadgePaddingX * 2f);
        FitWidthToText(levelText.gameObject, levelText, 0f);

        if (bpmTitleText != null)
        {
            bpmTitleText.text = GameConstants.Play.BpmLabel;
            FitWidthToText(bpmTitleText.gameObject, bpmTitleText, 0f);
        }
        shownBpm = -1f;
        SetBpm(bpm);
        if (speedBrightnessCard != null) speedBrightnessCard.Init(keys, scrollMultiplier, brightness);
        InitProgressClock(theme);
        shownProgress = -1f;
        shownPercent = -1;
        SetProgress(0f);
        judgeImage.ResetView();
        if (clearBanner != null) clearBanner.Init();
        if (fastSlowImage != null) fastSlowImage.ResetView();
        shownJudge = JudgeType.Miss;
        shownFastSlow = FastSlow.None;
        if (judgePanel != null) judgePanel.Init(score);
        if (comboTitleText != null)
        {
            comboTitleText.text = GameConstants.Play.ComboTitleText;
            comboTitleText.color = theme.comboTitle;
        }
        comboText.SetColor(theme.comboNumber);
        comboText.ResetView();
        shownScore = -1;
        SetScore(0);
        messageText.text = string.Empty;
        InitCountdown(theme);
        HideCountdown();
    }

    /// <summary>진행 시계 스프라이트(Resources)와 색을 넣는다: 테두리만 테마 색, 눈금 · 호 · 바늘 · 축은 색이 이미지에 있어 흰색</summary>
    private void InitProgressClock(UITheme theme)
    {
        SetClockImage(progressTrack, GameConstants.InGameInfoCard.ProgressTrackSprite, theme.inGameProgressTrack);
        SetClockImage(progressTicks, GameConstants.InGameInfoCard.ProgressTicksSprite, Color.white);
        SetClockImage(progressArc, GameConstants.InGameInfoCard.ProgressArcSprite, Color.white);
        SetClockImage(progressHand, GameConstants.InGameInfoCard.ProgressHandSprite, Color.white);
        SetClockImage(progressHandCap, GameConstants.InGameInfoCard.ProgressHandCapSprite, Color.white);
        if (progressArc != null)
        {
            progressArc.type = Image.Type.Filled;
            progressArc.fillMethod = Image.FillMethod.Radial360;
            progressArc.fillOrigin = (int)Image.Origin360.Top;
            progressArc.fillClockwise = true;
        }
        // 눈금은 입장 연출 때 12시부터 시계 방향으로 켠다 (Radial360 fill). 평소는 fill 1이라 Simple과 같다
        SetFilled(progressTicks, true, 1f);
        SetClockImage(progressTicksStart, GameConstants.InGameInfoCard.ProgressTicksSprite, Color.white);
        SetFilled(progressTicksStart, false, 0f);
        if (progressTicksStart != null) progressTicksStart.enabled = false;
        if (progressText != null) progressText.color = theme.textPrimary;
        InitEndFlash(theme);
    }

    /// <summary>곡 끝 진행 시계 반짝 이미지 · 색 · 크기를 넣고 숨긴다 (색은 UITheme inGameEnd…)</summary>
    private void InitEndFlash(UITheme theme)
    {
        if (progressArcGlows != null)
        {
            for (int i = 0; i < progressArcGlows.Length; i++)
            {
                Image glow = progressArcGlows[i];
                if (glow == null) continue;
                SetClockImage(glow, GameConstants.InGameInfoCard.ProgressArcSprite, theme.inGameEndArcGlow);
                SetFilled(glow, true, 0f);
                float scale = InGameEndTimeline.GlowLayerScale(i);
                glow.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }
        SetFlashImage(endFlashRing, GameConstants.InGameEnd.FxSpriteFolder + GameConstants.InGameEnd.RingSprite, theme.inGameEndRing);
        SetFlashImage(endFlashStarVertical, GameConstants.InGameEnd.FxSpriteFolder + GameConstants.InGameEnd.StarSprite, theme.inGameEndStar);
        SetFlashImage(endFlashStarHorizontal, GameConstants.InGameEnd.FxSpriteFolder + GameConstants.InGameEnd.StarSprite, theme.inGameEndStar);
        SetFlashImage(endFlashDot, GameConstants.Play.ClearSpriteFolder + GameConstants.InGameEnd.DotSprite, theme.inGameEndDot);
        if (endFlashDot != null)
            endFlashDot.rectTransform.sizeDelta = new Vector2(GameConstants.InGameEnd.DotSizePx, GameConstants.InGameEnd.DotSizePx);
        ApplyEndFlash(InGameEndTimeline.Hidden);
    }

    /// <summary>반짝 이미지 하나: Resources 경로의 스프라이트 · 색, 레이캐스트 끔</summary>
    private static void SetFlashImage(Image image, string path, Color color)
    {
        if (image == null) return;
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite == null) Debug.LogWarning($"[Canvas_InGame] Resources/{path} 이미지가 없습니다.");
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.preserveAspect = false;
    }

    /// <summary>Filled · Radial360 · 12시 시작으로 바꾸고 방향 · fillAmount를 넣는다</summary>
    private static void SetFilled(Image image, bool clockwise, float fill)
    {
        if (image == null) return;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Top;
        image.fillClockwise = clockwise;
        image.fillAmount = fill;
    }

    // ───── 입장 연출 (12/3, 기획서 3-4 「입장 연출」) ─────

    /// <summary>
    /// 입장 연출 0초 상태로 숨긴다 (InGameScene Init 끝, 곡 로딩 · 재시작 암전이 걷히기 전).
    /// 카드 묶음 레이아웃을 한 번 계산해 카드 최종 위치를 저장하고, 연출 동안 VerticalLayoutGroup을 꺼 x 오프셋이 레이아웃에 덮이지 않게 한다.
    /// </summary>
    public void PrepareIntro()
    {
        if (infoCards != null)
        {
            if (infoCardsLayout == null) infoCardsLayout = infoCards.GetComponent<VerticalLayoutGroup>();
            if (infoCardsLayout != null) infoCardsLayout.enabled = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(infoCards);
            if (infoCardsLayout != null) infoCardsLayout.enabled = false;
        }

        int count = cardGroups != null ? cardGroups.Length : 0;
        cardBasePositions = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            if (cardGroups[i] != null) cardBasePositions[i] = ((RectTransform)cardGroups[i].transform).anchoredPosition;
        }
        ApplyIntro(0f);
    }

    /// <summary>
    /// 입장 연출 t초(OnEnter부터 실제 초)의 카드 · 시계 모습 (InGameIntroTimeline 값을 적용만 한다).
    /// - 카드 n: x 오프셋 −40 → 0 · CanvasGroup 알파 0 → 1 / 시계 눈금: 켜진 개수만큼 fill / 바늘: 0° → −360°
    /// - t ≥ 1.3초면 끝 상태: 카드 최종 위치 · 알파 1, 레이아웃 다시 켬, 눈금 fill 1, 바늘 0° (연출 없이 시작했을 때와 같다)
    /// </summary>
    public void ApplyIntro(float t)
    {
        bool done = t >= GameConstants.InGameIntro.TotalSeconds;
        int count = cardGroups != null ? cardGroups.Length : 0;
        for (int i = 0; i < count; i++)
        {
            CanvasGroup group = cardGroups[i];
            if (group == null) continue;
            float p = InGameIntroTimeline.CardProgress(t, i);
            group.alpha = p;
            if (i < cardBasePositions.Length)
                ((RectTransform)group.transform).anchoredPosition = cardBasePositions[i] + new Vector2(InGameIntroTimeline.CardOffsetPx(p), 0f);
        }
        if (done && infoCardsLayout != null) infoCardsLayout.enabled = true;

        int lit = InGameIntroTimeline.TickCount(t);
        if (progressTicks != null) progressTicks.fillAmount = InGameIntroTimeline.TickFill(lit);
        if (progressTicksStart != null)
        {
            float half = InGameIntroTimeline.TickStartHalfFill(lit);
            progressTicksStart.fillAmount = half;
            progressTicksStart.enabled = half > 0f;
        }
        if (progressHand != null) progressHand.rectTransform.localEulerAngles = new Vector3(0f, 0f, InGameIntroTimeline.HandAngle(t));
    }

    /// <summary>카드 알파 (확인용, 위부터)</summary>
    public CanvasGroup GetCardGroup(int index) => cardGroups != null && index >= 0 && index < cardGroups.Length ? cardGroups[index] : null;

    /// <summary>시계 눈금 fillAmount (확인용)</summary>
    public float TicksFill => progressTicks != null ? progressTicks.fillAmount : 0f;

    /// <summary>12시 눈금 왼쪽 반 (확인용)</summary>
    public Image TicksStartHalf => progressTicksStart;

    /// <summary>카드 묶음 레이아웃이 켜져 있으면 true (확인용, 연출 동안 꺼짐)</summary>
    public bool IsCardLayoutEnabled => infoCardsLayout == null || infoCardsLayout.enabled;

    private static void SetClockImage(Image image, string spriteName, Color color)
    {
        if (image == null) return;
        Sprite sprite = Resources.Load<Sprite>(GameConstants.InGameInfoCard.SpriteFolder + spriteName);
        if (sprite == null) Debug.LogWarning($"[Canvas_InGame] Resources/{GameConstants.InGameInfoCard.SpriteFolder}{spriteName} 이미지가 없습니다.");
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary>카운트다운 숫자 색·크기·빛과 아래 문구</summary>
    private void InitCountdown(UITheme theme)
    {
        if (countdownText != null)
        {
            countdownText.color = theme.countdownNumber;
            countdownText.fontSize = GameConstants.Pause.CountdownFontSize;
            if (countdownGlowMaterial == null)
            {
                countdownGlowMaterial = countdownText.fontMaterial;
                countdownGlowMaterial.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                countdownGlowMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                countdownGlowMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                countdownGlowMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate, CountdownGlowDilate);
                countdownGlowMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, CountdownGlowSoftness);
                countdownText.UpdateMeshPadding();
            }
            countdownGlowMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, theme.countdownGlow);
        }
    }

    /// <summary>뱃지 색 (메뉴용 UITheme): 나만의 채보(테스트 플레이 포함)는 CUSTOM, 공식은 난이도 이름의 색 (모르는 이름도 CUSTOM). 글자는 흰색</summary>
    private static Color GetBadgeColor(UITheme theme, SongInfoDisplay info)
    {
        return info.IsCustom ? theme.difficultyCustom : theme.GetDifficulty(info.BadgeText);
    }

    /// <summary>
    /// 줄(HorizontalLayoutGroup) 안 항목의 최소·선호 폭을 글자 폭 + 여백으로 맞춘다 (LayoutElement가 있을 때만).
    /// </summary>
    private static void FitWidthToText(GameObject target, TMP_Text text, float padding)
    {
        if (target == null || text == null) return;
        LayoutElement element = target.GetComponent<LayoutElement>();
        if (element == null) return;
        float width = Mathf.Ceil(text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x + padding);
        element.minWidth = width;
        element.preferredWidth = width;
    }

    /// <summary>앨범을 넣는다. 없으면 앨범 이미지를 끄고 앨범 칸의 빈 앨범 색(UIThemeColor EmptyCover)이 보인다</summary>
    private void SetAlbum(Sprite cover)
    {
        if (albumImage == null) return;
        albumImage.sprite = cover;
        albumImage.color = Color.white;
        albumImage.preserveAspect = false;
        albumImage.gameObject.SetActive(cover != null);
    }

    /// <summary>점수를 쓴다 (곡 선택·결과와 같은 형식: 쉼표 없음). 같은 값이면 다시 쓰지 않는다</summary>
    private void SetScore(int score)
    {
        if (score == shownScore) return;
        shownScore = score;
        scoreText.text = SongSelectRecordFormat.FormatScore(score);
    }

    /// <summary>앨범 이미지 (확인용, 앨범이 없으면 null)</summary>
    public Sprite AlbumSprite => albumImage != null && albumImage.gameObject.activeSelf ? albumImage.sprite : null;

    /// <summary>채보 뱃지 바탕 색 (확인용)</summary>
    public Color ChartBadgeColor => chartBadgeImage != null ? chartBadgeImage.color : Color.clear;

    /// <summary>점수 글자 (확인용)</summary>
    public string ScoreText => scoreText != null ? scoreText.text : string.Empty;

    /// <summary>판정 패널 (확인용)</summary>
    public Img_JudgePanel JudgePanel => judgePanel;

    /// <summary>배속·밝기 카드 (확인용)</summary>
    public Img_SpeedBrightnessCard SpeedBrightnessCard => speedBrightnessCard;

    /// <summary>배속·밝기 카드의 배속 값을 바꾼다 (플레이 중 1 / 2 키)</summary>
    public void SetSpeed(float scrollMultiplier)
    {
        if (speedBrightnessCard != null) speedBrightnessCard.SetSpeed(scrollMultiplier);
    }

    /// <summary>배속·밝기 카드의 밝기 값·막대를 바꾼다 (플레이 중 PgUp·PgDn)</summary>
    public void SetBrightness(int brightness)
    {
        if (speedBrightnessCard != null) speedBrightnessCard.SetBrightness(brightness);
    }

    /// <summary>
    /// 곡 정보 3줄의 BPM을 바꾼다 (SongData.FormatBpm 형식). 값이 같으면 글자를 다시 만들지 않는다 (InGameScene이 매 프레임 불러도 된다).
    /// </summary>
    public void SetBpm(float bpm)
    {
        if (bpmText == null || bpm == shownBpm) return;
        shownBpm = bpm;
        bpmText.text = SongData.FormatBpm(bpm);
    }

    /// <summary>곡 정보 3줄 BPM 글자 (확인용, 예: "BPM 150.61")</summary>
    public string BpmLine => (bpmTitleText != null ? bpmTitleText.text : string.Empty) + " " + (bpmText != null ? bpmText.text : string.Empty);

    /// <summary>
    /// 진행 시계를 진행률(0~1, 곡 시간 기준 InGameHudRules.ProgressRatio)로 맞춘다: 호 fillAmount · 바늘 각도 · 퍼센트 글자.
    /// InGameScene이 플레이 중 매 프레임 부른다 (일시정지·카운트다운 중에는 부르지 않아 멈춘다).
    /// 바늘 끝이 1px 못 움직이는 변화는 건너뛰어 매 프레임 메시를 다시 만들지 않는다. 퍼센트 글자는 숫자가 바뀔 때만 쓴다.
    /// </summary>
    public void SetProgress(float ratio)
    {
        if (shownProgress >= 0f && Mathf.Abs(ratio - shownProgress) < ProgressStep && ratio < 1f) return;

        shownProgress = ratio;
        if (progressArc != null) progressArc.fillAmount = InGameHudRules.ClockFill(ratio);
        if (progressHand != null) progressHand.rectTransform.localEulerAngles = new Vector3(0f, 0f, InGameHudRules.ClockHandAngle(ratio));
        int percent = InGameHudRules.ClockPercent(ratio);
        if (progressText != null && percent != shownPercent)
        {
            shownPercent = percent;
            progressText.SetText(GameConstants.InGameInfoCard.ClockPercentFormat, percent);
        }
    }

    /// <summary>진행 시계를 다시 그리는 최소 변화 (지름 192 원둘레 약 600px 기준 약 1px)</summary>
    private const float ProgressStep = 1f / 600f;

    /// <summary>진행 시계 진행률 = 호 fillAmount (확인용)</summary>
    public float Progress => progressArc != null ? progressArc.fillAmount : 0f;

    /// <summary>진행 시계 바늘 rotation z (도, 확인용: −180 ~ 180으로 읽힌다)</summary>
    public float ProgressHandAngle => progressHand != null ? progressHand.rectTransform.localEulerAngles.z : 0f;

    /// <summary>진행 시계 퍼센트 글자 (확인용)</summary>
    public string ProgressText => progressText != null ? progressText.text : string.Empty;

    /// <summary>진행 시계 호 · 바늘 · 퍼센트 글자 (확인용)</summary>
    public Image ProgressArc => progressArc;
    public Image ProgressHand => progressHand;
    public TMP_Text ProgressLabel => progressText;

    /// <summary>
    /// 재개 카운트다운 숫자를 보여준다.
    /// </summary>
    public void ShowCountdown(int count)
    {
        countdownText.SetText("{0}", count);
        if (countdownDim != null)
        {
            countdownDim.SetActive(true);
            countdownDim.transform.SetAsLastSibling();
        }
        countdownText.gameObject.SetActive(true);
        countdownText.transform.SetAsLastSibling();
    }

    /// <summary>
    /// 재개 카운트다운 숫자를 숨긴다.
    /// </summary>
    public void HideCountdown()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        if (countdownDim != null) countdownDim.SetActive(false);
    }

    /// <summary>
    /// 안내 문구를 표시한다 (불러오기 실패 등). Init 전에도 쓸 수 있다.
    /// </summary>
    public void ShowMessage(string message)
    {
        messageText.text = message;
    }

    /// <summary>
    /// 판정 결과 하나를 표시한다 (판정 글자·FAST/SLOW·콤보·점수). 숏노트·롱노트 시작·유지 틱·롱노트 종합 모두 부른다.
    /// 판정 글자는 그 판정 이미지로 바꾸고 애니메이션을 처음부터 다시 재생한다. 어떤 등급을 띄울지는 InGameScene이 정해 넘긴다.
    /// </summary>
    /// <param name="judge">띄울 등급 (JudgeResult.JudgeTextType: 틱은 시작 판정)</param>
    /// <param name="fastSlow">판정 글자 위에 띄울 방향 (FastSlowRules.GetDisplay). None이면 앞의 FAST/SLOW를 건드리지 않는다</param>
    public void ShowJudge(JudgeType judge, FastSlow fastSlow, int combo, int score)
    {
        shownJudge = judge;
        judgeImage.Show(JudgeSprites.Get(judge));

        ShowFastSlow(fastSlow);
        ShowCombo(combo, score);
    }

    /// <summary>
    /// 판정 글자 위 FAST / SLOW를 띄운다: 이미지를 바꾸고 유지 시간을 처음부터 센다.
    /// None이면 아무것도 하지 않는다 (앞의 FAST/SLOW는 남은 시간만큼 그대로 떠 있다).
    /// 같은 프레임에 여러 번 부르면 마지막 것이 보인다.
    /// </summary>
    public void ShowFastSlow(FastSlow fastSlow)
    {
        if (fastSlowImage == null || fastSlow == FastSlow.None) return;
        shownFastSlow = fastSlow;
        fastSlowImage.Show(JudgeSprites.Get(fastSlow));
    }

    /// <summary>판정 패널 숫자(판정 개수·FAST/SLOW·정확도)를 바꾼다. 숏노트·롱노트 종합 판정 때 부른다</summary>
    public void RefreshJudgePanel(ScoreCalculator score)
    {
        if (judgePanel != null) judgePanel.Refresh(score);
    }

    private JudgeType shownJudge = JudgeType.Miss;
    private FastSlow shownFastSlow = FastSlow.None;

    /// <summary>마지막으로 띄운 판정 (확인용, 보이는지는 Judge.IsVisible)</summary>
    public JudgeType JudgeShown => shownJudge;

    /// <summary>지금 보이는 FAST / SLOW (확인용, 숨김이면 None)</summary>
    public FastSlow FastSlowShown => fastSlowImage != null && fastSlowImage.IsVisible ? shownFastSlow : FastSlow.None;

    /// <summary>판정 글자 이미지 (확인용)</summary>
    public Img_Judge Judge => judgeImage;

    /// <summary>FAST / SLOW 이미지 (확인용)</summary>
    public Img_FastSlow FastSlowImage => fastSlowImage;

    /// <summary>
    /// 판정 글자는 그대로 두고 콤보·점수만 바꾼다.
    /// </summary>
    public void ShowCombo(int combo, int score)
    {
        comboText.SetCombo(combo);
        SetScore(score);
    }

    /// <summary>
    /// 콤보·판정 글자·FAST/SLOW 애니메이션 시간을 진행한다. InGameScene이 플레이 중 매 프레임 부른다
    /// (일시정지·재개 카운트다운 중에는 부르지 않아 셋 다 멈추고, 풀리면 이어서 진행한다).
    /// </summary>
    public void TickAnimations(float deltaTime)
    {
        comboText.Tick(deltaTime);
        judgeImage.Tick(deltaTime);
        if (fastSlowImage != null) fastSlowImage.Tick(deltaTime);
    }

    /// <summary>
    /// 곡 끝 FULL COMBO / ALL PERFECT 연출을 준비한다 (모든 노트 판정 순간, InGameScene이 ClearBannerRules로 정해 넘긴다, 숨긴 채, 같은 프레임의 SetEndTime(0초)부터 보인다). None이면 띄우지 않는다.
    /// count = AP면 PERFECT 수, FC면 최대 콤보, total = 캡슐의 전체.
    /// </summary>
    public void PlayClear(ClearType type, int count, int total)
    {
        if (clearBanner != null) clearBanner.Play(type, count, total);
    }

    /// <summary>
    /// 곡 끝 화면을 맞춘다 (waited = 모든 노트 판정 뒤 지난 곡 시간, 초 = 결과 대기 시간):
    /// 모든 종류 0 ~ 0.4초 진행 시계 반짝, FC/AP는 같은 순간부터 배너 시간 = waited (InGameEndTimeline.BannerTime, 배너가 시계 위에 그려져 반짝은 배너 뒤).
    /// 배너가 보이는 동안 기어 위 콤보 알파도 배너가 정한다
    /// </summary>
    public void SetEndTime(ClearType type, float waited)
    {
        EndWaited = waited;
        ApplyEndFlash(InGameEndTimeline.EvaluateFlash(waited));
        if (clearBanner == null) return;
        clearBanner.SetTime(InGameEndTimeline.BannerTime(type, waited));
        if (clearBanner.Type != ClearType.None) comboText.SetAlphaOverride(clearBanner.Frame.Visible ? clearBanner.Frame.ComboAlpha : -1f);
    }

    /// <summary>진행 시계 반짝 계산값을 이미지에 적용한다 (빛 번짐 fill = 진행 호 fill, 별 · 점은 시계 12시)</summary>
    private void ApplyEndFlash(InGameEndFlashFrame f)
    {
        EndFlash = f;
        if (progressArcGlows != null)
        {
            float fill = progressArc != null ? progressArc.fillAmount : 1f;
            for (int i = 0; i < progressArcGlows.Length; i++)
            {
                Image glow = progressArcGlows[i];
                if (glow == null) continue;
                float alpha = f.GlowAlpha * InGameEndTimeline.GlowLayerWeight(i);
                glow.enabled = f.Visible && alpha > 0f;
                if (!glow.enabled) continue;
                glow.fillAmount = fill;
                glow.color = WithAlpha(glow.color, alpha);
            }
        }
        if (endFlashRing != null)
        {
            endFlashRing.enabled = f.Visible && f.RingAlpha > 0f;
            float size = InGameEndTimeline.RingImageSize(f.RingRadius);
            endFlashRing.rectTransform.sizeDelta = new Vector2(size, size);
            endFlashRing.color = WithAlpha(endFlashRing.color, f.RingAlpha);
        }
        Vector2 arm = InGameEndTimeline.StarArmImageSize(f.StarSize);
        ApplyStarArm(endFlashStarVertical, f, arm);
        ApplyStarArm(endFlashStarHorizontal, f, new Vector2(arm.y, arm.x));
        if (endFlashDot != null)
        {
            endFlashDot.enabled = f.Visible && f.DotAlpha > 0f;
            endFlashDot.color = WithAlpha(endFlashDot.color, f.DotAlpha);
        }
        if (progressText != null) progressText.rectTransform.localScale = new Vector3(f.PercentScale, f.PercentScale, 1f);
    }

    private static void ApplyStarArm(Image image, InGameEndFlashFrame f, Vector2 size)
    {
        if (image == null) return;
        image.enabled = f.Visible && f.StarAlpha > 0f;
        image.rectTransform.sizeDelta = size;
        image.color = WithAlpha(image.color, f.StarAlpha);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    /// <summary>반짝 이미지 (확인용)</summary>
    public IReadOnlyList<Image> ProgressArcGlows => progressArcGlows;
    public Image EndFlashRing => endFlashRing;
    public Image EndFlashStarVertical => endFlashStarVertical;
    public Image EndFlashDot => endFlashDot;

    /// <summary>곡 끝 연출이 재생 중이면 true (InGameScene.OnBack이 ESC를 무시한다)</summary>
    public bool IsClearPlaying => clearBanner != null && clearBanner.IsPlaying;

    /// <summary>곡 끝 FULL COMBO / ALL PERFECT 연출 (확인용)</summary>
    public ClearBanner Banner => clearBanner;

    /// <summary>콤보 표시 (확인용)</summary>
    public Txt_Combo Combo => comboText;
}
