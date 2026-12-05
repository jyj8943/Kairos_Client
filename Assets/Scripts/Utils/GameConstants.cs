using UnityEngine;

/// <summary>
/// 게임 전체에서 쓰는 상수 모음. 문자열·경로·수치를 코드 곳곳에 직접 쓰지 않고 여기서 관리한다.
/// </summary>
public static class GameConstants
{
    /// <summary>Resources.Load 경로 (Assets/Resources 기준, 확장자 제외)</summary>
    public static class ResourcePaths
    {
        /// <summary>전역 매니저 프리팹: Assets/Resources/Prefabs/Manager/Managers_DontDestroy.prefab</summary>
        public const string ManagersPrefab = "Prefabs/Manager/Managers_DontDestroy";
    }

    /// <summary>씬 이름 (Build Profiles에 등록된 씬 파일 이름과 같아야 한다)</summary>
    public static class Scenes
    {
        public const string Title = "TitleScene";
        public const string SongSelect = "SongSelectScene";
        public const string Editor = "EditorScene";
        public const string InGame = "InGameScene";
        public const string Result = "ResultScene";
    }

    /// <summary>
    /// 인게임 기어(SpriteRenderer 월드 오브젝트) 그리는 순서 (sortingOrder, 11/20 · 12/5 판정선 마름모 · 펄스 링을 판정선과 노트 빛 사이에 넣고 뒤를 2씩 올림). 같은 순서 안에서 겹치는 것이 없게 한 칸씩 나눈다.
    /// 기어 위 판정 글자·콤보는 Screen Space Overlay Canvas(Canvas_InGame)라 이 값과 상관없이 항상 위다.
    /// </summary>
    public static class InGameSort
    {
        public const int LaneBackground = 0;
        /// <summary>테두리 · 라인 구분선 · 마디선</summary>
        public const int Lines = 1;
        public const int LaneGlow = 2;
        public const int JudgeLine = 3;
        /// <summary>판정선 양옆 마름모 Gear_JudgeDiamond (판정선 위, 노트 빛 아래. 기어 바깥이지만 바깥 라인 노트 빛 · 롱노트 몸통과 x가 조금 겹쳐 노트보다 뒤에 둔다)</summary>
        public const int JudgeDiamond = 4;
        /// <summary>메트로놈 펄스 흰 테두리 마름모 (판정선 마름모 위, 노트 빛 아래)</summary>
        public const int JudgeDiamondPulseRing = 5;
        /// <summary>숏노트 · 롱노트 머리 뒤 빛</summary>
        public const int NoteGlow = 6;
        /// <summary>롱노트 몸통 (반투명)</summary>
        public const int LongNoteBody = 7;
        /// <summary>롱노트 몸통 가운데 흰 선</summary>
        public const int LongNoteCenterLine = 8;
        /// <summary>숏노트 · 롱노트 머리 · 꼬리 본체</summary>
        public const int Note = 9;
        /// <summary>숏노트 · 롱노트 머리 광택</summary>
        public const int NoteShine = 10;
        /// <summary>판정 이펙트 (판정선·노트 위)</summary>
        public const int HitFx = 11;
        /// <summary>키 칸 받침 Key_Plate (12/3 리디자인, 노트·판정 이펙트 위)</summary>
        public const int KeyPlate = 12;
        /// <summary>받침 위 라인 사이 칸막이</summary>
        public const int KeyPlateDivider = 13;
        /// <summary>키 칸 Key_Slot (평소 #16131F, 누르면 라인 색)</summary>
        public const int KeyCell = 14;
        /// <summary>누를 때 겹치는 흰 그라데이션 Key_SlotShine</summary>
        public const int KeySlotShine = 15;
        /// <summary>키 칸 테두리 Key_SlotFrame</summary>
        public const int KeyCellFrame = 16;
        /// <summary>키 칸 마름모 (Key_DiamondLine · Key_Diamond) · 키 이름 글자판 Key_LabelPlate (서로 겹치지 않는다)</summary>
        public const int KeyDiamond = 17;
        /// <summary>키 이름 글자 (TMP, 글자판 위)</summary>
        public const int KeyLabel = 18;
    }

    /// <summary>
    /// 인게임 왼쪽 정보 카드 3장 (기획서 3-4 「인게임 리디자인 (12/3)」 A4안, 1920×1080 기준 px).
    /// 카드 3장을 InfoCards(VerticalLayoutGroup)로 묶어 화면 왼쪽 세로 가운데에 둔다. 카드 안 좌표는 카드 왼쪽 위 기준.
    /// </summary>
    public static class InGameInfoCard
    {
        /// <summary>진행 시계 스프라이트 폴더 (Resources 기준). 이미지는 2배 크기로 만들어 Image 크기로 줄여 쓴다</summary>
        public const string SpriteFolder = "Images/InGame/InfoCard/";
        public const string ProgressTrackSprite = "Progress_Track";
        public const string ProgressTicksSprite = "Progress_Ticks";
        public const string ProgressArcSprite = "Progress_Arc";
        public const string ProgressHandSprite = "Progress_Hand";
        public const string ProgressHandCapSprite = "Progress_HandCap";

        /// <summary>묶음 왼쪽 x · 폭 · 높이 (x 60~680, y 189~891)</summary>
        public const float GroupLeftPx = 60f;
        public const float GroupWidthPx = 620f;
        public const float GroupHeightPx = 702f;
        /// <summary>카드 사이 간격</summary>
        public const float SpacingPx = 18f;
        /// <summary>카드 높이: 곡 정보 · 점수·판정 · 배속·밝기</summary>
        public const float SongInfoHeightPx = 150f;
        public const float ScoreJudgeHeightPx = 444f;
        public const float SpeedBrightnessHeightPx = 72f;

        /// <summary>카드 모서리 · 테두리 (RoundedRect12 · RoundedRect12Frame2를 Pixels Per Unit Multiplier로 늘려 쓴다)</summary>
        public const float CornerPx = 14f;
        public const float BorderPx = 2f;
        /// <summary>카드에 쓰는 둥근 사각형 원본의 모서리 (RoundedRect12 · RoundedRect12Frame2)</summary>
        public const float CornerSourcePx = 12f;

        // ───── 곡 정보 카드 ─────
        /// <summary>앨범 크기 · 카드 안 여백 (왼쪽 위 16)</summary>
        public const float AlbumSizePx = 118f;
        public const float AlbumInsetPx = 16f;
        /// <summary>곡 이름 글자 크기 (Bold)</summary>
        public const float SongTitleFontPx = 34f;

        // ───── 점수 · 판정 카드 ─────
        /// <summary>위 칸(진행 시계 + RATE · SCORE) 높이. 이 높이에 구분선 (화면 y 627)</summary>
        public const float TopAreaHeightPx = 270f;
        /// <summary>
        /// 진행 시계 중심 (카드 안). x는 기준 그림 00_최종(화면 x 196 = 카드 안 136)에 맞춘다, y = 카드 위 + 135.
        /// </summary>
        public const float ClockCenterXPx = 136f;
        public const float ClockCenterYPx = 135f;
        /// <summary>시계 지름 (Progress_Track 원 지름)</summary>
        public const float ClockDiameterPx = 192f;
        /// <summary>시계 이미지(Track · Ticks · Arc) 크기: 원본 400px × 0.5 (원 바깥 여백 4px 포함)</summary>
        public const float ClockImageSizePx = 200f;
        /// <summary>바늘 Progress_Hand 크기 (길이 72 · 두께 4로 보이게 6×76, pivot = 바늘 축) · 축 Progress_HandCap 지름 14 (이미지 16)</summary>
        public const float ClockHandWidthPx = 6f;
        public const float ClockHandHeightPx = 76f;
        public const float ClockHandCapImagePx = 16f;
        /// <summary>퍼센트 글자: 중심에서 아래로 44, Bold 28</summary>
        public const float ClockPercentOffsetYPx = 44f;
        public const float ClockPercentFontPx = 28f;
        /// <summary>퍼센트 글자 형식 ({0} = 0 ~ 100 정수)</summary>
        public const string ClockPercentFormat = "{0}%";

        /// <summary>RATE · SCORE 칸: 왼쪽 x · 오른쪽 끝 x (카드 안, 화면 330 · 650)</summary>
        public const float StatLeftPx = 270f;
        public const float StatRightPx = 590f;
        /// <summary>RATE 라벨 · RATE 숫자 · 구분선 · SCORE 라벨 · SCORE 숫자 세로 중심 (카드 위에서)</summary>
        public const float RateTitleCenterYPx = 44f;
        public const float RateCenterYPx = 92f;
        public const float StatDividerYPx = 135f;
        public const float ScoreTitleCenterYPx = 162f;
        public const float ScoreCenterYPx = 210f;
        /// <summary>라벨 Bold 16 자간 4px (TMP characterSpacing = 4 ÷ 16 × 100 = 25) · 숫자 Bold 54</summary>
        public const float StatTitleFontPx = 16f;
        public const float StatTitleLetterSpacingPx = 4f;
        public const float StatNumberFontPx = 54f;
        public const float StatNumberHeightPx = 64f;

        /// <summary>가로 구분선 좌우 여백 (카드 안 24 ~ 596)</summary>
        public const float DividerInsetPx = 24f;
        /// <summary>판정 4칸: 판정 이름 · 숫자 세로 중심 (카드 위에서), 숫자 Bold 40</summary>
        public const float JudgeTitleCenterYPx = 305f;
        public const float JudgeCountCenterYPx = 356f;
        public const float JudgeCountFontPx = 40f;
        /// <summary>판정 칸 사이 세로 구분선 위 · 아래 (카드 위에서)</summary>
        public const float JudgeColumnDividerTopPx = 293f;
        public const float JudgeColumnDividerBottomPx = 378f;
        /// <summary>판정 4칸 아래 가로 구분선 (카드 위에서)</summary>
        public const float FastSlowDividerYPx = 394f;
        /// <summary>
        /// FAST/SLOW 줄 세로 중심 · 막대 좌우 (카드 안 124 ~ 484) · 막대 높이 10 (직사각형).
        /// 기준 그림(119 ~ 489)보다 양쪽 5px 좁혀 개수 칸에 네 자리(9999)가 들어가게 했다.
        /// </summary>
        public const float FastSlowCenterYPx = 419f;
        public const float FastSlowBarLeftPx = 124f;
        public const float FastSlowBarRightPx = 484f;
        public const float FastSlowBarHeightPx = 10f;
        /// <summary>FAST/SLOW 개수 칸 폭 · 막대와 사이 (개수는 FAST 막대 왼쪽 · SLOW 막대 오른쪽에 붙는다)</summary>
        public const float FastSlowCountWidthPx = 50f;
        public const float FastSlowCountGapPx = 4f;
        /// <summary>FAST/SLOW 개수 글자 크기 (Bold, 네 자리 9999가 개수 칸 50px에 들어가는 크기)</summary>
        public const float FastSlowCountFontPx = 20f;
    }

    /// <summary>
    /// 인게임 입장 연출 (12/3, 기획서 3-4 「입장 연출」 · 26_InGame_Intro). 시각은 OnEnter = 0초부터 지난 실제 초(Time.unscaledTime), 곡 시간과 따로 센다.
    /// 1.3초(TotalSeconds)에 판을 시작한다 (노래 · 메트로놈 예약). 메트로놈 펄스 시간만 곡 시간(초)이다. 계산은 InGameIntroTimeline.
    /// </summary>
    public static class InGameIntro
    {
        /// <summary>연출 길이 (초). 이 시각에 판을 시작한다</summary>
        public const float TotalSeconds = 1.3f;

        /// <summary>기어 바탕: 판정선 높이에서 위아래로 펼쳐짐 (세로 크기 0 → 1), 알파 0 → 1</summary>
        public const float GearStart = 0f;
        public const float GearDuration = 0.3f;

        /// <summary>판정선: 가운데에서 양옆으로 (폭 0 → 기어 폭)</summary>
        public const float JudgeLineStart = 0.1f;
        public const float JudgeLineDuration = 0.3f;

        /// <summary>양옆 틀: 위에서 아래로 그어짐 (위 피벗 세로 크기 0 → 1)</summary>
        public const float SideFrameStart = 0.15f;
        public const float SideFrameDuration = 0.35f;

        /// <summary>키 받침 · 칸 · 글자판: 아래 KeyRisePx에서 올라오며 알파 0 → 1</summary>
        public const float KeyPlateStart = 0.3f;
        public const float KeyPlateDuration = 0.3f;
        public const float KeyRisePx = 40f;

        /// <summary>키 칸 마름모: 라인 0 → 3 차례로 KeyDiamondStepSeconds 간격, KeyDiamondDuration씩 알파 0 → 1</summary>
        public const float KeyDiamondStart = 0.45f;
        public const float KeyDiamondStepSeconds = 0.05f;
        public const float KeyDiamondDuration = 0.15f;

        /// <summary>판정선 마름모: 크기 0.4 → 1 (OutCubic + sin으로 0.15 넘쳤다 돌아옴), 알파 0 → 1</summary>
        public const float JudgeDiamondStart = 0.45f;
        public const float JudgeDiamondDuration = 0.2f;
        public const float JudgeDiamondStartScale = 0.4f;
        public const float JudgeDiamondOvershoot = 0.15f;

        /// <summary>왼쪽 카드 3장: 위부터 CardStepSeconds 간격, CardDuration씩 x −CardSlidePx → 0, 알파 0 → 1</summary>
        public const float CardStart = 0.4f;
        public const float CardStepSeconds = 0.08f;
        public const float CardDuration = 0.35f;
        public const float CardSlidePx = 40f;

        /// <summary>시계 눈금 12개: 12시부터 시계 방향으로 TickStepSeconds 간격 켜짐</summary>
        public const float TickStart = 0.75f;
        public const float TickStepSeconds = 0.03f;
        public const int TickCount = 12;

        /// <summary>시계 바늘: 12시에서 한 바퀴(−360°) 돌아 12시에 멈춤 (InOutCubic)</summary>
        public const float HandStart = 0.75f;
        public const float HandDuration = 0.45f;
        public const float HandTurnDegrees = -360f;

        /// <summary>메트로놈 펄스 (곡 시간 초): 클릭마다 판정선 마름모 1 → PulsePeakScale → 1 (sin), 흰 테두리 마름모 1 → PulseRingEndScale배로 퍼지며 사라짐</summary>
        public const float PulseDuration = 0.3f;
        public const float PulsePeakScale = 1.25f;
        public const float PulseRingEndScale = 1.9f;
    }

    /// <summary>
    /// 곡 끝 → 결과 (12/3, 기획서 3-4 「곡 끝 → 결과」 · 26_InGame_Intro 20 · 21 · 22 · 23). 시각은 마지막 노트 판정 = 0초부터 지난 곡 시간(초).
    /// 이 동안 노래는 계속 흐르고 일시정지 · 입력은 받지 않는다 (결과로 넘어가는 중). 계산은 InGameEndTimeline.
    /// - 모든 종류: 0 ~ FlashSeconds 진행 시계 반짝
    /// - FC/AP: 같은 0초(판정 순간)에 ClearBanner 연출 · 소리도 시작 (반짝은 배너 뒤에 그려진다. 12/3 결정: 반짝 뒤 연출은 끊겨 보여서 같이 시작)
    /// - 암전 로딩(FadeLoading.OpenSeconds) 시작 = 결과 시각 − 열기 시간: 일반 2.5 → 3.0, FC/AP 3.5 → 4.0
    /// </summary>
    public static class InGameEnd
    {
        /// <summary>일반 (FC/AP 아님 · 테스트 · 자동 플레이): 판정 뒤 결과 씬으로 바뀌는 시각 (초)</summary>
        public const double NormalResultDelaySeconds = 3.0;

        /// <summary>FULL COMBO · ALL PERFECT: 판정 뒤 결과 씬으로 바뀌는 시각 (초). 연출이 3.1초에 멈춘 뒤 남아 보이는 시간 포함</summary>
        public const double ClearResultDelaySeconds = 4.0;

        /// <summary>진행 시계 반짝 길이 (초, 판정 0초부터, 모든 종류). p = sin(π × 진행도)</summary>
        public const float FlashSeconds = 0.4f;

        /// <summary>반짝 진행 호 빛 번짐: 최고 알파 (× p) · 번짐 두께 (px, 호 Progress_Arc 두께 약 5px를 이만큼으로 넓힌다)</summary>
        public const float ArcGlowPeakAlpha = 0.9f;
        public const float ArcGlowThicknessPx = 16f;

        /// <summary>
        /// 빛 번짐을 만드는 Progress_Arc 복제 수 (반지름을 조금씩 바꿔 겹친다, 가운데 1장 + 안쪽 · 바깥쪽 같은 수).
        /// 흐린 호 이미지가 따로 없어 같은 호를 겹쳐 두께 16의 흐린 띠로 보이게 한다
        /// </summary>
        public const int ArcGlowLayerCount = 5;

        /// <summary>진행 호 Progress_Arc의 호 가운데 반지름 · 두께 (표시 px: 400px 이미지의 182 ~ 191px 호를 200px로 그림)</summary>
        public const float ArcRadiusPx = 93.25f;
        public const float ArcThicknessPx = 5f;

        /// <summary>반짝 링 (하늘색, Fx_Ring): 반지름 96 → 140 (OutCubic) · 두께 4 · 알파 0.9 → 0</summary>
        public const float RingStartRadiusPx = 96f;
        public const float RingEndRadiusPx = 140f;
        public const float RingThicknessPx = 4f;
        public const float RingStartAlpha = 0.9f;

        /// <summary>Fx_Ring 이미지(264px)의 링 가운데 반지름 (px). 표시 크기 = 264 × 반지름 ÷ 이 값</summary>
        public const float RingSpriteRadiusPx = 122f;
        public const float RingSpriteSizePx = 264f;
        public const string RingSprite = "Fx_Ring";

        /// <summary>12시 네 갈래 별 (보라, Fx_Diamond 두 장을 가로 · 세로로 겹침): 크기 8 → 22 → 8 (끝에서 끝, px) · 갈래 폭 비율</summary>
        public const float StarMinSizePx = 8f;
        public const float StarMaxSizePx = 22f;
        public const float StarArmWidthRatio = 0.3f;
        /// <summary>Fx_Diamond 이미지(128px)에서 마름모가 차지하는 폭 (px). 표시 크기 = 원하는 크기 × 128 ÷ 이 값</summary>
        public const float StarSpriteDiamondPx = 120f;
        public const float StarSpriteSizePx = 128f;
        public const string StarSprite = "Fx_Diamond";

        /// <summary>12시 흰 점 지름 (px, Clear/Clock_Dot)</summary>
        public const float DotSizePx = 8f;
        public const string DotSprite = "Clock_Dot";

        /// <summary>반짝 별 · 점이 놓이는 반지름 (px, 시계 가운데 → 12시) = 진행 시계 반지름</summary>
        public const float StarRadiusPx = InGameInfoCard.ClockDiameterPx * 0.5f;

        /// <summary>"100%" 글자 최고 크기 (1 → 이 값 → 1)</summary>
        public const float PercentPeakScale = 1.15f;

        /// <summary>반짝 이미지 폴더 (Resources 안): 링 · 별은 판정 이펙트(Fx), 점은 곡 끝 연출(Clear)</summary>
        public const string FxSpriteFolder = "Images/InGame/Fx/";
    }

    /// <summary>인게임 플레이 규칙 (기획서 2-1). 판정 범위 기본값은 잠정치이며 InGameScene 인스펙터에서 조정한다</summary>
    public static class Play
    {
        /// <summary>판정 범위 기본값 (±ms). MISS 범위 안에서 누르면 MISS 판정, 밖이면 빈 타격</summary>
        public const float DefaultPerfectMs = 40f;
        public const float DefaultGreatMs = 80f;
        public const float DefaultGoodMs = 120f;
        public const float DefaultMissMs = 160f;

        /// <summary>
        /// 롱노트를 뗄 때 시작 판정을 그대로 인정하는 범위 ±ms. 이보다 일찍 떼면 끝 MISS, 이보다 오래 누르면 끝 GOOD.
        /// (DJMAX RESPECT 방식. 기획서 2-1의 "끝 판정 범위 = 숏노트와 같은 범위"와 일부러 다르게 간다)
        /// </summary>
        public const float LongReleaseMs = DefaultGoodMs;

        /// <summary>만점</summary>
        public const int MaxScore = 1000000;

        /// <summary>판정별 점수 비율 (%). 정확도 계산에도 같은 값을 쓴다</summary>
        public const int PerfectRatio = 100;
        public const int GreatRatio = 70;
        public const int GoodRatio = 30;
        public const int MissRatio = 0;
        public const int RatioBase = 100;

        /// <summary>랭크 기준 점수 (이상)</summary>
        public const int RankSScore = 950000;
        public const int RankAScore = 900000;
        public const int RankBScore = 800000;
        public const int RankCScore = 700000;
        public const int RankDScore = 600000;

        /// <summary>
        /// 랭크·FC 이미지 (기획서 3-3 「랭크·FC 표시 (11/18 개정)」, Resources 안 경로). 랭크 이미지 이름 = RankSpritePrefix + PlayRank 이름 (Rank_AP, Rank_S ~ Rank_F).
        /// S~F는 542×542 정사각형, AP·FC는 737×477로 가로로 길다.
        /// </summary>
        public const string RankSpriteFolder = "Images/Rank/";
        public const string RankSpritePrefix = "Rank_";
        public const string FullComboSpriteName = "Clear_FC";

        /// <summary>
        /// 기어 판정 글자·FAST/SLOW 이미지 폴더 (Resources 기준, 11/19). 이름 = JudgeSpritePrefix + JudgeType 또는 FastSlow 이름 (Judge_Perfect, Judge_Fast 등).
        /// 색·PERFECT 그라데이션·빛이 이미지 안에 있다.
        /// </summary>
        public const string JudgeSpriteFolder = "Images/InGame/Judge/";
        public const string JudgeSpritePrefix = "Judge_";

        /// <summary>판정 이미지 표시 배율: 이미지를 화면 크기의 2배로 만들었으므로 원본 크기 × 0.5로 그린다</summary>
        public const float JudgeSpriteDisplayScale = 0.5f;

        /// <summary>
        /// 인게임 왼쪽 판정 패널의 판정 이름 이미지 배율 (11/19, 기어 판정 글자와 같은 이미지).
        /// 판정 4개 (12/3 리디자인: 판정 4칸 가로): 이미지 안 글자 높이 약 93px → 26px (26 ÷ 93 ≈ 0.28).
        /// FAST·SLOW: 이미지 안 글자 높이 약 34px × 0.405 ≈ 13.8px (바꾸기 전 TMP 16의 대문자 높이 13.8px).
        /// </summary>
        public const float PanelJudgeImageScale = 26f / 93f;
        public const float PanelFastSlowImageScale = 0.405f;

        /// <summary>첫 노트 전 최소 준비 시간 (초)</summary>
        public const double LeadInSeconds = 2.0;

        /// <summary>노래 시작 지연의 최소값 (초). 첫 노트가 늦어도 이만큼은 기다린다</summary>
        public const double MinStartDelaySeconds = 1.0;

        /// <summary>
        /// 시작 메트로놈 (기획서 3-4, CountInRules): −1마디(곡 첫 박 앞 4박)에 클릭을 이만큼 울린다.
        /// 클릭 소리는 에디터 메트로놈 박 소리(ClickSoundFactory.CreateMetronomeBeat)와 같다
        /// </summary>
        public const int CountInBeats = 4;

        /// <summary>시작 메트로놈: 첫 클릭(−4박) 앞에 두는 여유 (초, 곡 시간). 판은 (−4박 시각 − 여유)부터 흐른다</summary>
        public const double CountInMarginSeconds = 0.3;

        /// <summary>곡 끝 FC/AP 연출 이미지 폴더 (Resources 안)</summary>
        public const string ClearSpriteFolder = "Images/InGame/Clear/";

        /// <summary>곡 끝 연출 개수 캡슐 라벨 (ALL PERFECT)</summary>
        public const string ClearPerfectLabel = "PERFECT";

        /// <summary>곡 끝 연출 개수 캡슐 라벨 (FULL COMBO)</summary>
        public const string ClearComboLabel = "COMBO";

        /// <summary>곡 끝 연출 개수 캡슐 전체 글자 형식 ("/ 329")</summary>
        public const string ClearTotalFormat = "/ {0}";

        /// <summary>곡 끝 연출 개수 칸의 자릿수당 폭 (px, NEXON Lv2 Gothic Bold 48 숫자 폭). 칸 폭 = 전체 자릿수 × 이 값</summary>
        public const float ClearCountDigitWidth = 29f;

        /// <summary>
        /// 곡 시간(MusicClock)과 실제 음원 재생 위치의 차이가 이보다 크면 진단 경고를 남긴다 (초, 약 2프레임. Unity 에디터 전용 진단)
        /// </summary>
        public const double SyncWarningSeconds = 0.034;

        /// <summary>싱크 진단 경고를 같은 판에서 다시 남기기까지의 간격 (초, realtime)</summary>
        public const double SyncWarningIntervalSeconds = 1.0;

        /// <summary>
        /// 1.0배에서 노트 중심이 화면 위 끝 → 판정선까지 걸리는 시간 (초). DJMAX RESPECT V x5.5 측정 기반 (0.489초 × 5.5).
        /// 배속 s의 보이는 시간 = 2.69 ÷ s, 낙하 속도 = (화면 위 끝 y − 판정선 y) ÷ 2.69 × s (ScrollSpeedRules).
        /// </summary>
        public const float BaseVisibleSeconds = 2.69f;

        /// <summary>
        /// 배속 범위·단위·기본값 (기획서 2-1). 곡 선택·에디터에서 정해 InGameEntryData로 넘기고, 플레이 중에도 1 / 2 키로 바꾼다.
        /// 0.1 단위 오차가 쌓이지 않게 배속 × ScrollMultiplierScale(정수 단계)로 계산한다 (ScrollSpeedRules).
        /// </summary>
        public const float MinScrollMultiplier = 1f;
        public const float MaxScrollMultiplier = 8f;
        public const float ScrollMultiplierStep = 0.1f;
        public const float DefaultScrollMultiplier = 1f;

        /// <summary>배속을 정수로 계산할 때 곱하는 값 (0.1 단위 → 10)</summary>
        public const int ScrollMultiplierScale = 10;

        /// <summary>
        /// 인게임 마디선 굵기 (1080 화면 기준 px, 기획서 3-4 마디선). 월드 굵기 = 이 값 × GearView.UnitsPerReferencePx.
        /// 살짝 보일 정도로 얇게 둔다. 색(불투명도)은 UITheme.measureLine
        /// </summary>
        public const float MeasureLineThickness = 2f;

        /// <summary>인게임 배속 키(1 / 2)를 누르고 있을 때: 이 시간 뒤부터 반복 (초)</summary>
        public const double SpeedKeyRepeatDelaySeconds = 0.4;

        /// <summary>인게임 배속 키 반복 간격 (초)</summary>
        public const double SpeedKeyRepeatIntervalSeconds = 0.08;

        /// <summary>인게임 배속·밝기 카드(Img_SpeedBrightnessCard) 배속 값: {0} 배속 "x5.5" (플레이 중 1 / 2 키로 바꾸면 다시 쓴다)</summary>
        public const string InGameSpeedFormat = "x{0:0.0}";

        /// <summary>인게임 배속·밝기 카드 왼쪽 칸 이름 (위 줄 한글, Txt_SpeedTitle)</summary>
        public const string SpeedCardLabel = "배속";

        /// <summary>인게임 배속·밝기 카드 왼쪽 칸 이름 아래 영문 (Txt_SpeedTitleEn)</summary>
        public const string SpeedCardLabelEn = "SPEED";

        /// <summary>인게임 배속·밝기 카드 오른쪽 칸 이름 (위 줄 한글, Txt_BrightnessTitle)</summary>
        public const string BrightnessCardLabel = "밝기";

        /// <summary>인게임 배속·밝기 카드 오른쪽 칸 이름 아래 영문 (Txt_BrightnessTitleEn)</summary>
        public const string BrightnessCardLabelEn = "BG";

        /// <summary>인게임 배속·밝기 카드 밝기 값: {0} 밝기 % "100%"</summary>
        public const string BrightnessFormat = "{0}%";

        /// <summary>인게임 곡 정보 카드 3줄 BPM 라벨 (값은 SongData.FormatBpm, 지금 곡 시간 위치의 BPM)</summary>
        public const string BpmLabel = "BPM";

        /// <summary>
        /// 인게임 배경 밝기 단계 (%, 기획서 3-4 「배경 · BGA (11/19)」). PgUp 밝게 · PgDn 어둡게 한 단계씩, 끝값에서 더 누르면 그대로.
        /// 배경 위 검은 덮개 알파 = 1 − 밝기 (BackgroundBrightnessRules)
        /// </summary>
        public static readonly int[] BackgroundBrightnessSteps = { 0, 25, 50, 75, 100 };

        /// <summary>인게임 배경 밝기 기본값 (%, 저장값이 없을 때)</summary>
        public const int DefaultBackgroundBrightness = 100;

        /// <summary>배속·밝기 카드 밝기 단계 막대 칸 수 (25%마다 한 칸)</summary>
        public const int BrightnessBarCount = 4;

        /// <summary>배경 밝기 키 이름 (입력 에셋 바인딩에서 읽지 못했을 때 쓴다)</summary>
        public const string BrightnessDownKeyFallback = "PgDn";
        public const string BrightnessUpKeyFallback = "PgUp";

        /// <summary>인게임 곡 정보 카드 배속 키 (입력 에셋 바인딩에서 읽지 못했을 때 쓴다)</summary>
        public const string SpeedDownKeyFallback = "1";
        public const string SpeedUpKeyFallback = "2";

        /// <summary>인게임 곡 정보 패널 레벨: {0} 레벨</summary>
        public const string InGameLevelFormat = "Lv.{0}";

        /// <summary>인게임 곡 정보 패널: 나만의 채보 뱃지 문구 (공식 채보는 난이도 이름을 쓴다)</summary>
        public const string ChartBadgeCustomText = "CUSTOM";


        /// <summary>키 칸 글자 (입력 에셋 바인딩에서 읽지 못했을 때 쓴다). Lane0 ~ Lane3 순서</summary>
        public static readonly string[] LaneKeyLabels = { "A", "S", ";", "'" };

        /// <summary>
        /// 키 칸 크기 (1080 화면 기준 px). 화면 아래 끝에 붙이고, 칸 폭 = 라인 폭 − 양옆 여백 × 2.
        /// 월드 크기는 카메라 높이(orthographicSize × 2)를 KeyCellReferenceHeightPx로 나눠 바꾼다 (해상도가 바뀌어도 같은 비율)
        /// </summary>
        public const float KeyCellHeightPx = 120f;
        /// <summary>키 칸(Key_Slot)을 라인 양옆에서 띄우는 거리 (px, 12/3)</summary>
        public const float KeyCellSidePaddingPx = 6f;
        /// <summary>키 칸(Key_Slot)을 키 칸 영역 위아래에서 띄우는 거리 (px, 12/3)</summary>
        public const float KeyCellVerticalPaddingPx = 8f;
        public const float KeyCellReferenceHeightPx = 1080f;

        /// <summary>
        /// 판정선 두께 (1080 화면 기준 px, 기획서 3-4 「인게임 리디자인 (12/3)」: 24 → 18). 세로 중심은 씬의 JudgeLine 위치(y 900) 그대로이고
        /// (노트가 닿는 높이 · 판정 타이밍은 그대로), 폭은 기어 폭(라인 폭 × 라인 수, 양옆 테두리 안쪽 끝까지). GearView가 Init에서 SpriteRenderer.size를 맞춘다.
        /// JudgeLine.png 9-slice는 좌우만이라 두께를 바꿔도 끝 모양은 그대로다.
        /// </summary>
        public const float JudgeLineThicknessPx = 18f;

        /// <summary>
        /// 판정 패널 · 결과용 판정 이미지 폴더 (밝은 바탕용 진한 색, 11/20). 이름은 기어용(JudgeSpriteFolder)과 같다.
        /// </summary>
        public const string JudgeMenuSpriteFolder = "Images/InGame/JudgeMenu/";

        // ───── 노트 모양 (11/20, 1080 화면 기준 px) ─────

        /// <summary>숏노트 광택(ShortNote_Shine): 좌우로 노트 안쪽 이만큼(px)</summary>
        public const float NoteShineSideInsetPx = 3f;
        /// <summary>숏노트 광택: 노트 위 끝에서 이만큼(px) 아래가 광택 위 끝</summary>
        public const float NoteShineTopInsetPx = 2f;
        /// <summary>숏노트 광택 두께 (px)</summary>
        public const float NoteShineHeightPx = 4f;
        /// <summary>인게임 숏노트 높이 (px)</summary>
        public const float ShortNoteHeightPx = 22f;
        /// <summary>
        /// 롱노트 몸통 위 끝을 끝 시각 위치보다 이만큼(px) 아래에서 끊는다. 그림만 바꾸고 판정 시각(EndTime)은 그대로다. 배속과 상관없이 같은 px이다.
        /// 11/25 결정 변경: 끝 키음과 박자를 맞추려고 0 (끝 키음은 손을 뗀 순간 울리고, 플레이어는 몸통 위 끝이 판정선에 닿을 때 뗀다), DJMAX식으로 되돌리려면 ShortNoteHeightPx / 2
        /// </summary>
        public const float LongNoteEndInsetPx = 0f;
        /// <summary>롱노트 몸통 폭 (px, 라인 x+16 ~ x+92). 숏노트(머리)보다 좁은 평평한 띠이고, 꼬리는 따로 그리지 않는다 (몸통 위 끝 = 끝 시각 − LongNoteEndInsetPx)</summary>
        public const float LongNoteBodyWidthPx = 76f;
        /// <summary>롱노트 몸통 가운데 흰 선 폭 (px)</summary>
        public const float LongNoteCenterLineWidthPx = 2f;

        // ───── 판정 이펙트 R2 (11/20, 기획서 3-4 「노트 · 판정 이펙트」) ─────

        /// <summary>판정 이펙트 스프라이트 폴더 (Resources 기준)</summary>
        public const string HitFxSpriteFolder = "Images/InGame/Fx/";
        /// <summary>라인마다 미리 만들어 두는 이펙트 수. 다 쓰고 있으면 가장 오래된 것을 다시 쓴다</summary>
        public const int HitFxPoolPerLane = 6;

        // ───── 키 칸 (11/20 마름모, 12/3 리디자인 K4: 받침 · 칸 · 마름모 · 키 이름) ─────

        /// <summary>키 칸 스프라이트 폴더 (Resources 기준)</summary>
        public const string KeyCellSpriteFolder = "Images/InGame/KeyCell/";
        /// <summary>키 칸 마름모 세로 중심 (1080 화면 위에서 px, 12/3: 1020 → 1004)</summary>
        public const float KeyDiamondCenterYPx = 1004f;
        /// <summary>Key_DiamondLine · Key_Diamond 반대각 (px, 이미지 76px = 표시 38px)</summary>
        public const float KeyDiamondHalfDiagonalPx = 16f;
        /// <summary>Key_Diamond 이미지의 반대각 (원본 px)</summary>
        public const float KeyDiamondSourceHalfDiagonalPx = 32f;
        /// <summary>평소 가운데 점(Key_Diamond) 배율 (반대각 16 × 0.375 = 6)</summary>
        public const float KeyDiamondDotScale = 0.375f;
        /// <summary>키 이름 글자 크기 (px, Bold, 늘 보인다). 글자는 InGameInput.GetLaneKeyLabels()</summary>
        public const float KeyLabelFontPx = 18f;
        /// <summary>키 이름 글자 · 글자판 세로 중심 (1080 화면 위에서 px)</summary>
        public const float KeyLabelCenterYPx = 1048f;
        /// <summary>키 이름 글자판 Key_LabelPlate 크기 (px)</summary>
        public const float KeyLabelPlateWidthPx = 32f;
        public const float KeyLabelPlateHeightPx = 24f;
        /// <summary>받침 Key_Plate: 키 칸 위 끝보다 이만큼(px) 위에서 시작해 화면 아래 끝까지</summary>
        public const float KeyPlateTopAbovePx = 6f;
        /// <summary>받침 Key_Plate: 양옆 테두리 가운데에서 바깥으로 나가는 거리 (px, 양옆 틀 폭과 같아 틀과 이어진다)</summary>
        public const float KeyPlateOverhangPx = 18f;
        /// <summary>받침 위 라인 사이 칸막이 폭 (px)</summary>
        public const float KeyPlateDividerWidthPx = 2f;
        /// <summary>누른 라인 빛 기둥 LaneGlow 위 끝 = 판정선 + 이만큼(px). 아래 끝을 받침까지 내려도 위 끝은 예전 길이(월드 3.0 = 324px) 그대로</summary>
        public const float LaneGlowAboveJudgePx = 324f;
        /// <summary>라인 빛 기둥 아래 끝을 받침 위 끝보다 이만큼(px) 아래로 겹친다 (받침이 덮어 틈이 보이지 않게)</summary>
        public const float LaneGlowPlateOverlapPx = 1f;

        // ───── 기어 테두리 · 양옆 틀 (12/3 리디자인 G1 · F1) ─────

        /// <summary>기어 꾸밈 스프라이트 폴더 (Resources 기준): Gear_SideFrame · Gear_JudgeDiamond</summary>
        public const string GearSpriteFolder = "Images/InGame/Gear/";
        public const string GearSideFrameSprite = "Gear_SideFrame";
        public const string GearJudgeDiamondSprite = "Gear_JudgeDiamond";
        /// <summary>양옆 테두리 폭 (px, 흰색). 테두리 가운데 x = ±(라인 폭 × 2 + 폭 ÷ 2) (GearLayoutRules.BorderCenterX)</summary>
        public const float GearBorderWidthPx = 2f;
        /// <summary>테두리 안쪽 라벤더 빛 번짐 폭 (px)</summary>
        public const float GearBorderGlowWidthPx = 14f;
        /// <summary>양옆 바깥 틀 Gear_SideFrame 폭 (px, 화면 높이 전체, 오른쪽은 flipX)</summary>
        public const float GearSideFrameWidthPx = 18f;
        /// <summary>판정선 높이 마름모 Gear_JudgeDiamond 반대각 (px)</summary>
        public const float GearJudgeDiamondHalfDiagonalPx = 16f;
        /// <summary>Gear_JudgeDiamond 이미지의 반대각 (원본 px, 2배 크기로 만든 이미지)</summary>
        public const float GearJudgeDiamondSourceHalfDiagonalPx = 32f;
        /// <summary>판정선 높이 마름모 중심: 테두리 가운데에서 바깥으로 이만큼(px)</summary>
        public const float GearJudgeDiamondOffsetPx = 10f;

        /// <summary>테스트 플레이: 시작 위치 이만큼(초) 앞의 음악부터 들려준다 (첫 노트 전 준비 시간)</summary>
        public const double TestPlayLeadInSeconds = 2.0;

        /// <summary>음원 중간부터 예약 재생할 때 두는 최소 지연 (초). 오디오 버퍼보다 길어야 시작이 늦지 않는다</summary>
        public const double ScheduleLatencySeconds = 0.1;

        /// <summary>테스트 플레이 표시와 결과 화면 돌아가기 버튼 문구</summary>
        public const string TestPlayLabel = "테스트 플레이";
        public const string AutoTestPlayLabel = "테스트 플레이 · 자동 플레이";

        /// <summary>인게임 개발용 F1 패널 상태 한 줄 ({0} 빛기둥, {1} 키음에 켬·끔이 들어간다)</summary>
        public const string DebugStatusFormat = "빛기둥 {0} · 키음 {1}";
        public const string DebugOnLabel = "켬";
        public const string DebugOffLabel = "끔";

        /// <summary>자동 플레이가 노트를 칠 때 라인 빛남을 켜 두는 시간 (초, realtime)</summary>
        public const double AutoPlayGlowSeconds = 0.08;
        public const string ReturnToEditorLabel = "에디터로 돌아가기";
        public const string ReturnToSongSelectLabel = "곡 선택으로";
        public const string RetryLabel = "다시 하기";

        /// <summary>판정 글자</summary>
        public const string PerfectText = "PERFECT";
        public const string GreatText = "GREAT";
        public const string GoodText = "GOOD";
        public const string MissText = "MISS";

        /// <summary>FAST / SLOW 글자 (판정 글자 위, 판정 패널 라벨). GREAT · GOOD에서만 쓴다</summary>
        public const string FastText = "FAST";
        public const string SlowText = "SLOW";

        public const string FullComboText = "FULL COMBO";
        public const string AllPerfectText = "ALL PERFECT";

        /// <summary>인게임 콤보 숫자 위 제목 (Txt_ComboTitle)</summary>
        public const string ComboTitleText = "COMBO";

        /// <summary>인게임 판정 패널 맨 아래 박스 라벨 (정확도 표기 이름 RATE, 곡 선택·결과와 같음)</summary>
        public const string RateTitleText = "RATE";
        public const string ScoreTitleText = "SCORE";

        /// <summary>결과 화면 신기록 표시 (기획서 3-5 ③, SCORE · RATE · MAX COMBO 각각 옆)</summary>
        public const string NewRecordText = "NEW RECORD";
    }

    /// <summary>타이틀 화면 (기획서 3-2, 11/17 개편)</summary>
    public static class Title
    {
        /// <summary>메뉴 버튼의 영문 작은 글씨 (한글 이름 옆)</summary>
        public const string PlayEn = "PLAY";
        public const string EditorEn = "EDITOR";
        public const string SettingsEn = "SETTINGS";
        public const string QuitEn = "EXIT";

        /// <summary>로고 "KAIROS" 글자 간격 (TMP Character Spacing, 와이어프레임 폭에 맞춤)</summary>
        public const float LogoCharacterSpacing = 15f;

        /// <summary>메뉴 영문 글자 간격 (TMP Character Spacing)</summary>
        public const float MenuEnCharacterSpacing = 20f;

        /// <summary>오른쪽 아래 버전 표시 형식 ({0} = Application.version, Player Settings의 Version). 씬에는 버전 숫자를 적지 않는다</summary>
        public const string VersionFormat = "v{0}";
    }

    /// <summary>
    /// 크레딧 (와이어프레임 23_Popup_Credits, 12/1). 팝업(Popup_Credits) · zip 안 README.txt(tools/README_template.txt) · 스토어 소개문이 같은 문구를 쓴다.
    /// - 넥슨 서체 안내 원문(NexonNotice)은 라이선스 조건이라 줄이지 않는다. README_template.txt와 내용이 같은지 CreditsTests가 비교한다.
    /// - 곡 이름 줄은 곡 목록(SongDatabase) 순서의 곡 제목 + 타이틀 · 결과 테마곡(TitleThemeName · ResultThemeName)으로 만든다 (CreditsRules).
    /// - 효과음(Pixabay)은 표기 의무가 없고 길어져서 넣지 않는다.
    /// </summary>
    public static class Credits
    {
        public const string Title = "크레딧";
        public const string TitleEn = "CREDITS";

        /// <summary>게임 이름 · 개발 줄 (README: "KAIROS — 개발 JYJStudio")</summary>
        public const string GameName = "KAIROS";
        public const string DeveloperLabel = "개발";
        public const string DeveloperName = "JYJStudio";

        /// <summary>구역 제목 (한글 + 영문 작은 글씨)</summary>
        public const string FontsHeading = "서체";
        public const string FontsHeadingEn = "FONTS";
        public const string MusicHeading = "음악";
        public const string MusicHeadingEn = "MUSIC";

        /// <summary>서체 이름 (README: "서체: 넥슨 Lv.2 고딕, 넥슨 카트 고딕")</summary>
        public static readonly string[] FontNames = { "넥슨 Lv.2 고딕", "넥슨 카트 고딕" };

        /// <summary>넥슨 서체 저작권 안내 원문 (줄이지 않는다, 줄바꿈은 \n). README_template.txt와 같아야 한다</summary>
        public const string NexonNotice =
            "넥슨 서체의 지적 재산권을 포함한 모든 권리는 넥슨코리아에 있습니다.\n" +
            "넥슨 서체는 개인 및 기업 사용자를 포함한 모든 사용자에게 무료로 제공되며 자유롭게 사용 및 배포하실 수 있습니다. (상업적인 용도로 사용 가능) 단, 임의로 폰트 파일을 수정 편집하여 재배포할 수 없습니다.\n" +
            "글꼴 자체를 유료로 판매하는 것은 금지되며, 서체의 본 저작권 안내를 포함해서 다른 소프트웨어와 번들하거나 임베디드 폰트로 사용하실 수 있습니다.";

        /// <summary>곡 목록에 없는 타이틀 · 결과 화면 BGM 이름 (곡 이름 줄 끝에 붙는다)</summary>
        public const string TitleThemeName = "Kairos Title Theme";
        public const string ResultThemeName = "Kairos Result Theme";

        /// <summary>음원 출처</summary>
        public const string MusicSource = "Suno AI로 제작 (Suno Pro 구독 중 생성 · 상업적 이용 권한)";

        /// <summary>팝업 안 이름 구분자 (서체 · 곡 이름 사이)</summary>
        public const string PopupSeparator = " · ";
        /// <summary>README · 스토어 소개문 이름 구분자</summary>
        public const string TextSeparator = ", ";
        /// <summary>팝업 개발 줄 이름 사이 (와이어프레임 "개발  JYJStudio")</summary>
        public const string PopupLabelGap = "  ";

        /// <summary>팝업 곡 이름 한 줄에 넣는 곡 수 (넘치면 다음 줄, 테마곡은 늘 마지막 줄). 곡이 늘어 한 줄이 칸보다 길면 TMP가 줄을 바꾼다</summary>
        public const int PopupSongsPerLine = 3;

        /// <summary>팝업 본문을 ↑↓로 굴릴 때 한 번에 움직이는 양 (px, 본문이 상자보다 길 때만)</summary>
        public const float ScrollStep = 60f;
    }

    /// <summary>
    /// 타이틀 입장 연출 (11/30, 와이어프레임 22_Title_Intro). 시각은 타이틀 BGM 재생 위치(초) 기준이고 박자로 계산한다 (TitleIntroRules).
    /// 마디 시작 = FirstBeat + 4 × 60/Bpm × (마디 − 1), 반 박 = 30/Bpm.
    /// </summary>
    public static class TitleIntro
    {
        /// <summary>Title_Theme 템포 (BPM)</summary>
        public const float Bpm = 122.5f;
        /// <summary>1마디 첫 박 (BGM 위치, 초)</summary>
        public const float FirstBeat = 0.86f;
        /// <summary>한 마디 박 수</summary>
        public const int BeatsPerBar = 4;

        /// <summary>로고가 나타나는 마디</summary>
        public const int LogoBar = 2;
        /// <summary>메뉴 버튼이 나타나기 시작하는 마디 (버튼마다 반 박씩 늦게)</summary>
        public const int MenuBar = 3;
        /// <summary>키 안내 · 버전 표시: 메뉴 마디 시작 + 반 박 × 이 값</summary>
        public const int KeyGuideHalfBeats = 4;

        /// <summary>검정 → 배경 페이드 인 (초)</summary>
        public const float BackgroundFadeSeconds = 0.8f;
        /// <summary>배경 처음 크기 (로고 마디까지 1.0으로 줄어든다, OutCubic)</summary>
        public const float BackgroundStartScale = 1.04f;

        /// <summary>로고 + 밑줄: 길이 (초) · 아래에서 올라오는 거리 (px)</summary>
        public const float LogoSeconds = 0.55f;
        public const float LogoRise = 14f;

        /// <summary>메뉴 버튼: 길이 (초) · 왼쪽에서 오는 거리 · 아래에서 오는 거리 (px)</summary>
        public const float ButtonSeconds = 0.35f;
        public const float ButtonFromLeft = 30f;
        public const float ButtonRise = 24f;

        /// <summary>키 안내 줄 + 버전 표시: 길이 (초) · 아래에서 오는 거리 (px)</summary>
        public const float KeyGuideSeconds = 0.35f;
        public const float KeyGuideRise = 24f;
    }

    /// <summary>
    /// 선택 강조 (UISelectHighlight) 색. 선택된 버튼: 하늘색 반투명 바탕 + 왼쪽 포인트색 막대 + 흰 Bold 한글 + 포인트색 영문.
    /// 선택 안 된 버튼: 바탕·막대 없이 흐린 흰 글자만.
    /// </summary>
    public static class SelectHighlight
    {
        /// <summary>포인트색 하늘색 #7CC4FA (캐릭터 디자인 포인트색)</summary>
        public static readonly Color32 AccentColor = new Color32(0x7C, 0xC4, 0xFA, 0xFF);

        /// <summary>선택된 버튼 바탕 불투명도 (포인트색 위에 곱함)</summary>
        public const float SelectedBackgroundAlpha = 0.18f;

        /// <summary>선택 안 된 버튼의 한글·영문 글자 불투명도 (흰색)</summary>
        public const float NormalMainTextAlpha = 0.7f;
        public const float NormalSubTextAlpha = 0.45f;

        /// <summary>왼쪽 막대 폭 (px)</summary>
        public const float AccentBarWidth = 4f;
    }

    /// <summary>UI 공통 값 (UIManager, UIBase)</summary>
    public static class UI
    {
        /// <summary>열고 닫는 연출 시간 (초, unscaled)</summary>
        public const float TransitionSeconds = 0.15f;

        /// <summary>열 때 패널 시작 크기 (→ 1.0)</summary>
        public const float TransitionStartScale = 0.9f;

        /// <summary>오버레이 Canvas의 Sort Order (씬 Canvas는 0)</summary>
        public const int OverlaySortOrder = 100;
    }

    /// <summary>
    /// 팝업 공통 톤 크기 (기획서 3-7 「팝업 공통 톤 (11/18)」). 색은 UITheme 팝업 묶음에 둔다.
    /// 크기는 1920×1080 기준 px.
    /// </summary>
    public static class Popup
    {
        /// <summary>뒤 화면 블러 세기 (기준 해상도 px, 가우시안 표준편차). 채도·밝기 보정은 하지 않는다 (100%)</summary>
        public const float BlurRadiusPx = 6f;

        /// <summary>블러 반복 횟수 (가로·세로 한 쌍). 곡 선택 배경(BlurIterations 2)보다 약하게 한 번</summary>
        public const int BlurIterations = 1;

        /// <summary>패널 모서리 · 테두리 두께</summary>
        public const float PanelRadius = 20f;
        public const float PanelBorder = 1f;

        /// <summary>패널 그림자: 아래로 24 · 퍼짐 64 (부드러운 가장자리 스프라이트 PopupShadow를 패널 뒤에 둔다)</summary>
        public const float ShadowOffsetY = 24f;
        public const float ShadowSpread = 64f;

        /// <summary>제목: 한글 30 (NEXON Lv2 Gothic Bold) + 영문 13 (포인트색) + 짧은 선 56×3 (포인트색)</summary>
        public const float TitleFontSize = 30f;
        public const float TitleEnFontSize = 13f;
        public const float TitleEnCharacterSpacing = 15f;
        public const float TitleLineWidth = 56f;
        public const float TitleLineHeight = 3f;

        /// <summary>버튼 높이 · 모서리 · 글자</summary>
        public const float ButtonHeight = 56f;
        public const float ButtonRadius = 12f;
        public const float ButtonFontSize = 20f;

        /// <summary>버튼 선택 링: 안쪽 흰 링 3 + 바깥 포인트색 링 3 (버튼 바깥에 그린다)</summary>
        public const float RingWidth = 3f;

        /// <summary>메뉴·항목 선택: 왼쪽 막대 폭</summary>
        public const float SelectBarWidth = 4f;
    }

    /// <summary>
    /// 확인 팝업 문구 (기획서 3-7 ② 사용처 표). 화면 스크립트에 문구를 직접 쓰지 않고 여기 모은다.
    /// - 사용처마다 위험 표시(…IsDanger)를 둔다: true면 확인 버튼·선택 링·"!" 원이 위험 빨강 (나가기·삭제). 호출하는 쪽은 이 값을 Confirm의 isDanger로 넘긴다.
    /// - 문구에 보조 문구가 필요하면 본문과 SubSeparator로 나눠 쓴다 (Popup_Confirm이 나눈다). 지금 문구는 모두 본문만.
    /// </summary>
    public static class Confirm
    {
        /// <summary>취소 버튼 기본 이름</summary>
        public const string CancelLabel = "취소";

        /// <summary>본문과 보조 문구를 나누는 글자 (이 글자 뒤는 보조 문구: 15, 흐린 글자). 없으면 본문만</summary>
        public const char SubSeparator = '|';

        /// <summary>문구 크기: 본문 21 굵게 (1~3줄) · 보조 15</summary>
        public const float MessageFontSize = 21f;
        public const float SubMessageFontSize = 15f;

        /// <summary>팝업 폭 · "!" 원 지름</summary>
        public const float Width = 560f;
        public const float IconSize = 44f;
        public const string IconText = "!";

        /// <summary>위험 표시 (게임 종료 · 나가기 · 삭제만 true)</summary>
        public const bool QuitIsDanger = true;
        public const bool OfficialOverwriteIsDanger = false;
        public const bool EditorExitIsDanger = true;
        public const bool RestartIsDanger = false;
        public const bool InGameExitIsDanger = true;
        public const bool OffsetRestartIsDanger = false;
        public const bool BpmSectionRemoveIsDanger = true;
        public const bool BpmResetIsDanger = false;

        /// <summary>타이틀 게임 종료</summary>
        public const string QuitMessage = "게임을 종료하시겠습니까?";
        public const string QuitLabel = "종료하기";

        /// <summary>F1 패널 공식 채보로 추가: 그 난이도 파일이 이미 있을 때 ({0} 곡 제목, {1} 난이도)</summary>
        public const string OfficialOverwriteMessageFormat = "{0} {1} 공식 채보가 이미 있습니다.\n덮어쓰시겠습니까?";
        public const string OfficialOverwriteLabel = "덮어쓰기";

        /// <summary>에디터 나가기 (저장하지 않은 변경이 있을 때만)</summary>
        public const string EditorExitMessage = "저장하지 않은 변경이 있습니다.\n저장하지 않고 나가시겠습니까?";
        public const string EditorExitLabel = "나가기";

        /// <summary>인게임 재시작 (일시정지 메뉴)</summary>
        public const string RestartMessage = "처음부터 다시 시작하시겠습니까?";
        public const string RestartLabel = "재시작";

        /// <summary>인게임 나가기 (일시정지 메뉴, 보통 플레이만. 테스트 플레이는 확인 없이 에디터로)</summary>
        public const string InGameExitMessage = "플레이를 그만두고 나가시겠습니까?\n이번 기록은 저장되지 않습니다.";
        public const string InGameExitLabel = "나가기";

        /// <summary>일시정지 중 설정 창에서 판정 오프셋을 바꾸고 닫았을 때 (확인하면 바로 재시작, 취소하면 다음 판부터 적용)</summary>
        public const string OffsetRestart = "판정 오프셋이 바뀌었습니다.\n지금 재시작해야 이번 판에 적용됩니다.\n재시작하시겠습니까?";
        public const string OffsetRestartLabel = "재시작";

        /// <summary>에디터 BPM 구간 삭제 (그 구간 뒤에 노트가 있을 때만): {0} 시간이 바뀌는 노트 수</summary>
        public const string BpmSectionRemoveMessageFormat = "이 BPM 구간을 삭제하시겠습니까?\n뒤에 있는 노트 {0}개의 시간이 바뀝니다.";

        /// <summary>BPM 구간 삭제로 앞뒤 BPM이 같아질 때 덧붙이는 줄</summary>
        public const string BpmSectionRemoveMergedLine = "\n같은 BPM이 된 다음 구간도 함께 삭제됩니다.";
        public const string BpmSectionRemoveLabel = "삭제";

        /// <summary>에디터 곡 BPM 구간으로 되돌리기: {0} 곡 BPM 구간 수, {1} 곡 시작 BPM</summary>
        public const string BpmResetMessageFormat = "편집한 BPM 구간을 모두 지우고 곡의 BPM 구간({0}개, 시작 {1})으로 되돌리시겠습니까?";
        public const string BpmResetLabel = "되돌리기";

        /// <summary>
        /// 곡 선택 나만의 채보 삭제 (12/1, Del · 휴지통): {0} 「채보 이름」(말줄임), {1} 곡 제목, {2} 레벨, {3} 위험 빨강(UITheme.danger, RRGGBB).
        /// 본문 2줄(물음 · 「채보 이름」) | 보조 2줄(곡 제목 · Lv / 빨간 경고). 보조 문구는 마지막 SubSeparator 뒤라 채보 이름에 '|'가 있어도 나뉘지 않는다.
        /// </summary>
        public const string DeleteChartMessageFormat = "이 채보를 삭제하시겠습니까?\n{0}|{1} · Lv. {2}\n<color=#{3}>삭제한 채보와 기록은 되돌릴 수 없습니다.</color>";
        public const string DeleteChartLabel = "삭제";
        public const bool DeleteChartIsDanger = true;

        /// <summary>채보 삭제 완료 알림 (GameManager.UI.Alert): {0} 「채보 이름」(말줄임)</summary>
        public const string DeleteChartDoneFormat = "채보를 삭제했습니다.\n{0}";

        /// <summary>채보 삭제 실패 알림 (파일을 지우지 못해 아무것도 지우지 않은 상태)</summary>
        public const string DeleteChartFailed = "채보를 삭제하지 못했습니다.";

        /// <summary>채보 이름 한 줄: 「」로 감싸고, 본문 글꼴(21 굵게)로 잰 폭이 이 값을 넘으면 「…」 안에서 줄인다 (TextEllipsisRules)</summary>
        public const string ChartNameOpen = "「";
        public const string ChartNameClose = "」";
        public const string Ellipsis = "…";
        public const float ChartNameMaxWidth = 480f;

        /// <summary>사용자가 지은 이름(채보 이름)을 TMP 서식 태그로 읽지 않게 감싸는 태그</summary>
        public const string NoParseOpen = "<noparse>";
        public const string NoParseClose = "</noparse>";

        /// <summary>알림 모드 (GameManager.UI.Alert): [확인] 하나, 폭 520 · 확인 버튼 폭 240, 성공이면 "!" 대신 하늘색 체크</summary>
        public const string AlertLabel = "확인";
        public const float AlertWidth = 520f;
        public const float AlertButtonWidth = 240f;
    }

    /// <summary>인게임 일시정지 메뉴 (기획서 3-7 ③, 2-1 재개 3초 카운트다운)</summary>
    public static class Pause
    {
        /// <summary>팝업 제목 (한글 + 영문)</summary>
        public const string Title = "일시정지";
        public const string TitleEn = "PAUSE";

        /// <summary>테스트 플레이 뱃지 (제목 오른쪽, 포인트색)</summary>
        public const string TestPlayBadge = "테스트 플레이";

        /// <summary>메뉴 이름 (위에서부터 계속 · 재시작 · 설정 · 나가기): 한글 22 + 영문 12</summary>
        public const string ResumeLabel = "계속";
        public const string RestartLabel = "재시작";
        public const string SettingsLabel = "설정";
        public const string ExitLabel = "나가기";
        public const string ResumeLabelEn = "RESUME";
        public const string RestartLabelEn = "RESTART";
        public const string SettingsLabelEn = "SETTINGS";
        public const string ExitLabelEn = "EXIT";

        /// <summary>메뉴 오른쪽 안내: 계속 "3초 후 재개", 나가기는 가는 곳</summary>
        public const string ResumeHint = "3초 후 재개";
        public const string ExitHintSongSelect = "곡 선택으로";
        public const string ExitHintEditor = "에디터로";

        /// <summary>진행 시간 "1:04 / 2:31" ({0} 지금, {1} 곡 길이, 둘 다 m:ss)</summary>
        public const string ProgressFormat = "{0} / {1}";

        /// <summary>
        /// 팝업 폭 · 위치: 패널을 화면 한가운데(가로 x 960 = 기어 가운데, 세로 y 540)에 둔다 (씬에서 가운데 앵커·피벗, 11/19).
        /// 폭 600: 아래 키 안내 줄(↑↓ 이동 · Enter 선택 · F5 다시 하기 · ESC 계속)이 안쪽 여백(좌우 32) 안에 들어가는 폭.
        /// 곡 카드·메뉴는 패널 안쪽 폭을 따라 늘어난다 (씬에서 좌우 늘이기 앵커).
        /// </summary>
        public const float Width = 600f;

        /// <summary>메뉴 줄 높이 · 간격</summary>
        public const float MenuHeight = 60f;
        public const float MenuSpacing = 14f;

        /// <summary>카운트다운 숫자 크기</summary>
        public const float CountdownFontSize = 180f;

        /// <summary>패널 안쪽 좌우 여백 (곡 카드·메뉴·키 안내 줄이 이 안에 들어간다)</summary>
        public const float PanelPadding = 32f;

        /// <summary>재개 카운트다운 (초, unscaled). 1초마다 숫자 하나씩 3 → 2 → 1</summary>
        public const int CountdownSeconds = 3;
    }

    /// <summary>
    /// 화면 아래쪽 키 안내 줄(KeyGuideBar) 문구 (기획서 2-6 조작 키 표). 키 이름은 바인딩에서 읽고 여기에는 짧은 이름만 둔다.
    /// 고정 글자는 바인딩 하나로 이름을 읽기 어려운 키(방향키 묶음, UI 맵의 Submit·Cancel)에만 쓴다.
    /// </summary>
    public static class KeyGuide
    {
        /// <summary>항목 틀 안 오브젝트 이름 (KeyGuideBar가 찾는다)</summary>
        public const string KeyCapName = "Img_KeyCap";
        public const string KeyLabelName = "Txt_KeyLabel";

        /// <summary>고정 글자 키</summary>
        public const string UpDownKeys = "↑↓";
        public const string LeftRightKeys = "←→";
        public const string EnterKey = "Enter";
        public const string EscKey = "ESC";

        /// <summary>짧은 이름</summary>
        public const string Move = "이동";
        public const string Select = "선택";
        public const string Quit = "종료";
        public const string Chart = "채보";
        public const string Tab = "탭";
        public const string ToTitle = "타이틀";
        public const string Resume = "계속";
        public const string Retry = "다시 하기";
        public const string ToSongSelect = "곡 선택으로";
        public const string ToEditor = "에디터로";
        public const string PrevNextSong = "이전 · 다음 곡";
        public const string TabSwitch = "공식 ↔ 나만의 채보";

        /// <summary>
        /// 곡 선택 키 안내 (12/1 개편, 와이어프레임 24): 공통 키(ESC 타이틀 · F1 설정 · Tab 공식 ↔ 나만의 채보)를 앞에, 탭마다 다른 키를 뒤에.
        /// 공식 = ↑↓ 곡 이동 · ←→ 난이도 변경, 나만의 채보 = ↑↓ 채보 이동 · ←→ 곡 변경 · Del 삭제(채보 줄일 때만).
        /// Enter 시작 · E 편집은 시작 · 편집 버튼에 키가 보여 키 안내 줄에서 뺀다.
        /// </summary>
        public const string Settings = "설정";
        public const string SongMove = "곡 이동";
        public const string ChartListMove = "채보 이동";
        public const string DifficultyChange = "난이도 변경";
        public const string SongChange = "곡 변경";
        public const string Delete = "삭제";
        public const string SettingsKeyFallback = "F1";
        public const string EditKeyFallback = "E";
        public const string DeleteKeyFallback = "Del";

        /// <summary>Input System 표시 이름 "Delete"는 키 칩에서 "Del"로 줄인다 (KeyGuideBar.ShortKeyName)</summary>
        public const string DeleteDisplayName = "Delete";

        /// <summary>알림 팝업 키 안내 (Enter 확인 · ESC 닫기)</summary>
        public const string AlertConfirm = "확인";
        public const string AlertClose = "닫기";

        /// <summary>새 채보 팝업 키 안내 (↑↓ 항목 · ←→ 레벨 · 버튼 · Enter 결정 · ESC 취소)</summary>
        public const string NewChartItem = "항목";
        public const string NewChartLevelOrButton = "레벨 · 버튼";

        /// <summary>확인 팝업 키 안내 (←→ 선택 · Enter 결정 · ESC 취소)</summary>
        public const string ConfirmSelect = "선택";
        public const string ConfirmDecide = "결정";
        public const string ConfirmCancel = "취소";

        /// <summary>설정 창 키 안내 (↑↓ 항목 · Enter 선택 · ←→ 값 조절 · Tab 탭 전환 · ESC 닫기 (자동 저장)). Enter는 해상도 · 창 모드 목록 열기, 크레딧 보기 같은 버튼 누르기</summary>
        public const string SettingsItem = "항목";
        public const string SettingsSubmit = "선택";
        public const string SettingsValue = "값 조절";
        public const string SettingsTab = "탭 전환";
        public const string SettingsClose = "닫기 (자동 저장)";

        /// <summary>크레딧 팝업 키 안내 (ESC 닫기)</summary>
        public const string CreditsClose = "닫기";
        public const string TabKeyFallback = "Tab";

        /// <summary>이름을 바꾸는 항목의 ID (KeyGuideBar.SetLabel)</summary>
        public const string ReturnId = "return";
        public const string BackId = "back";
    }

    /// <summary>설정 창(Popup_Settings) 문구·값 범위 (기획서 3-7, 2-4). 저장은 PlayerData.json (GameConstants.PlayerData)</summary>
    public static class Settings
    {
        public const string Title = "설정";
        public const string TitleEn = "SETTINGS";
        public const string CloseLabel = "×";
        public const string TabSound = "사운드";
        public const string TabGame = "게임";
        public const string TabScreen = "화면";
        public const string TabSoundEn = "SOUND";
        public const string TabGameEn = "GAME";
        public const string TabScreenEn = "SCREEN";

        /// <summary>창 크기 (화면 가운데, 탭을 바꿔도 그대로) · 항목 줄 높이 · 간격 · 드롭다운 폭 · 닫기 버튼 (1920×1080 기준 px)</summary>
        public const float Width = 960f;
        public const float Height = 540f;
        public const float RowHeight = 84f;
        public const float RowSpacing = 10f;
        public const float DropdownWidth = 300f;
        public const float CloseButtonSize = 44f;

        /// <summary>음량 ◀▶ 버튼 한 번에 바뀌는 값 (마우스 전용, 키보드 ←→는 슬라이더 기본 1씩)</summary>
        public const int VolumeStep = 5;

        public const string MasterVolumeLabel = "메인 음량";
        public const string MusicVolumeLabel = "음악 음량";
        public const string SfxVolumeLabel = "효과음 음량";

        public const string OffsetLabel = "판정 오프셋";
        public const string OffsetRangeHint = "-200 ~ +200ms, 5ms 단위";
        /// <summary>
        /// 오프셋 측정 기능이 있으면 true. false면 버튼을 끄고(회색 "준비 중") ↑↓ 이동에서 뺀다 (12/1 데모 피드백: 눌러도 아무 일이 없어 고장으로 보임).
        /// 기능을 만들면 이 값만 true로 바꾼다 (라벨은 MeasureOffsetLabel로 돌아간다).
        /// </summary>
        public const bool MeasureOffsetAvailable = true;
        public const string MeasureOffsetLabel = "오프셋 측정하기";
        /// <summary>기능이 없을 때 버튼 라벨</summary>
        public const string MeasureOffsetComingSoonLabel = "준비 중";
        public const string MeasureOffsetRowLabel = "오프셋 측정";
        public const string MeasureOffsetDescription = "박자에 맞춰 키를 눌러 평균 오차 표시";
        /// <summary>인게임(일시정지 메뉴 → 설정)에서 연 설정 창의 측정 버튼 라벨 (측정 막음)</summary>
        public const string MeasureOffsetInGameLabel = "게임 중 측정 불가";
        /// <summary>인게임에서 연 설정 창의 측정 줄 설명 (평소 설명 MeasureOffsetDescription 자리에 바꿔 끼운다)</summary>
        public const string MeasureOffsetInGameDescription = "곡 선택 · 타이틀의 설정에서 측정할 수 있어요";

        /// <summary>게임 탭 크레딧 줄 (오프셋 측정 줄 아래, 와이어프레임 23_Popup_Credits)</summary>
        public const string CreditsRowLabel = "크레딧";
        public const string CreditsDescription = "게임에 사용한 서체 · 음원 출처";
        public const string CreditsButtonLabel = "크레딧 보기";

        public const string ResolutionLabel = "해상도";
        public const string WindowModeLabel = "창 모드";

        /// <summary>◀ ▶ 버튼 글자 (폰트에 있는 글자만 쓴다. U+2212 −는 폰트에 없어 ASCII -를 쓴다)</summary>
        public const string StepDownLabel = "◀";
        public const string StepUpLabel = "▶";

        /// <summary>
        /// 아래 키 안내 줄 전체 문구 (KeyGuideBar 항목을 " · "로 이은 것과 같다: 키 모양 + 짧은 이름 KeyGuide.SettingsItem 등).
        /// Tab 키 이름은 입력 에셋 바인딩(Settings/NextTab)에서 읽는다.
        /// </summary>
        public const string HintText = "↑↓ 항목 · Enter 선택 · ←→ 값 조절 · Tab 탭 전환 · ESC 닫기 (자동 저장)";

        /// <summary>음량 범위 (정수)와 처음 값</summary>
        public const int MinVolume = 0;
        public const int MaxVolume = 100;
        public const int DefaultVolume = 100;

        /// <summary>
        /// 판정 오프셋 범위·단위 (ms)와 표시 형식: 양수 "+15 ms", 0 "0 ms", 음수 "-15 ms".
        /// 부호: + = 노트를 늦게 (소리가 늦게 들리거나 늦게 칠 때), - = 노트를 빠르게. 인게임 노트 시간 전체(화면·판정·롱노트 틱·MISS)를 옮긴다.
        /// </summary>
        public const int MinOffsetMs = -200;
        public const int MaxOffsetMs = 200;
        public const int OffsetStepMs = 5;
        public const string OffsetPositiveFormat = "+{0} ms";
        public const string OffsetZeroText = "0 ms";
        public const string OffsetNegativeFormat = "-{0} ms";

        /// <summary>해상도 선택지와 기본값. 설정 창은 창 모드일 때 모니터보다 큰 항목을 빼고 보여준다</summary>
        public static readonly Vector2Int[] Resolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440)
        };
        public static readonly Vector2Int DefaultResolution = new Vector2Int(1920, 1080);
        public const string ResolutionFormat = "{0} × {1}";

        /// <summary>창 모드 선택지 (FullScreenMode 순서와 함께 쓴다)와 표시 이름</summary>
        public static readonly FullScreenMode[] WindowModes =
        {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.Windowed,
            FullScreenMode.FullScreenWindow
        };
        public static readonly string[] WindowModeLabels = { "전체 화면", "창 모드", "테두리 없는 창" };

        /// <summary>저장 파일의 창 모드가 목록에 없을 때 쓰는 값 (Player Settings 기본값과 같은 테두리 없는 창)</summary>
        public const FullScreenMode DefaultWindowMode = FullScreenMode.FullScreenWindow;
    }

    /// <summary>
    /// 오프셋 측정 팝업 (Popup_OffsetMeasure, 와이어프레임 27_Popup_OffsetMeasure, 기획서 3-7 「오프셋 측정 팝업」).
    /// 박 · 계산 값(OffsetMeasureRules)과 화면 문구 · 배치를 둔다. 배치는 1920×1080 기준 px이고, y는 패널(880×660) 위에서 아래로 잰 값이다.
    /// </summary>
    public static class OffsetMeasure
    {
        // ───── 박 · 계산 ─────

        /// <summary>박 빠르기 (BPM). 박 간격 = 60 / Bpm 초</summary>
        public const double Bpm = 120.0;
        /// <summary>준비 박 수 (이 동안 입력은 버린다)</summary>
        public const int ReadyBeats = 4;
        /// <summary>측정 박 수</summary>
        public const int MeasureBeats = 20;
        /// <summary>가장 가까운 박과의 차이가 이보다 크면(±ms) 버린다</summary>
        public const double DiscardMs = 150.0;
        /// <summary>유효 입력이 이보다 적으면 실패</summary>
        public const int MinValidCount = 12;
        /// <summary>유효 입력의 표준편차가 이보다 크면 실패 (ms). 실제로 써 본 뒤 다시 정한다</summary>
        public const double MaxStdDevMs = 35.0;
        /// <summary>마지막 측정 박 뒤 결과로 넘어가기까지 (초)</summary>
        public const double ResultDelaySeconds = 0.5;
        /// <summary>측정 시작 → 첫 박 예약까지 여유 (초, 오디오 버퍼보다 길게. SoundManager의 예약 여유 0.1초보다 넉넉히)</summary>
        public const double StartLeadSeconds = 0.3;
        /// <summary>박 소리를 미리 예약해 두는 범위 (초). 예약 전용 AudioSource(8개)를 다 쓰지 않게 조금씩 앞서 예약한다</summary>
        public const double ScheduleAheadSeconds = 1.0;
        /// <summary>권장값 반올림 단위 (ms) = 판정 오프셋 단위</summary>
        public const int RoundStepMs = Settings.OffsetStepMs;

        // ───── 오차 막대 ─────

        /// <summary>막대 끝 (±ms)</summary>
        public const double BarRangeMs = 150.0;
        /// <summary>가운데 옅은 초록 칸 (±ms, 정확)</summary>
        public const double BarGoodZoneMs = 20.0;
        /// <summary>눈금 간격 (ms)</summary>
        public const double BarTickMs = 50.0;
        /// <summary>막대 크기 (x 640~1280)</summary>
        public const float BarWidth = 640f;
        public const float BarHeight = 28f;
        /// <summary>점 지름 · 마지막 점 지름 · 마지막 점 흰 테두리 두께</summary>
        public const float BarDotSize = 12f;
        public const float BarLastDotSize = 16f;
        public const float BarLastDotBorder = 3f;
        /// <summary>오래된 점: 최근 몇 개까지 진하게 두고, 그보다 오래된 점의 알파</summary>
        public const int BarRecentDotCount = 6;
        public const float BarOldDotAlpha = 0.35f;
        /// <summary>결과 화면 점 알파</summary>
        public const float BarResultDotAlpha = 0.85f;
        /// <summary>점을 미리 만들어 두는 수 (측정 박 수의 두 배, 넘치면 오래된 점부터 다시 쓴다)</summary>
        public const int BarDotPoolSize = MeasureBeats * 2;

        // ───── 가운데 시계 ─────

        /// <summary>시계 그림 크기 (Progress_Track · Arc · Hand, 인게임 진행 시계 이미지 재사용)</summary>
        public const float ClockSize = 200f;
        /// <summary>둘레 점이 놓이는 반지름 · 점 지름</summary>
        public const float ClockDotRadius = 118f;
        public const float ClockDotSize = 10f;
        /// <summary>준비 점 지름 (12 · 3 · 6 · 9시)</summary>
        public const float ReadyDotSize = 14f;
        /// <summary>바늘 크기 (인게임 진행 시계와 같은 비율)</summary>
        public const float ClockHandWidth = 6f;
        public const float ClockHandHeight = 76f;
        /// <summary>바늘 회전 축 (아래에서 3px, 인게임 Img_ProgressHand와 같음) · 바늘 축 지름</summary>
        public const float ClockHandPivotY = 3f / 76f;
        public const float ClockHandCapSize = 16f;

        // ───── 배치 (패널 위에서 아래로 y, 왼쪽에서 x) ─────

        /// <summary>본문 상자 위 · 안내 / 측정 / 결과 상자 아래</summary>
        public const float CardTop = 110f;
        public const float GuideCardBottom = 465f;
        public const float MeasureCardBottom = 550f;
        public const float ResultCardBottom = 545f;
        /// <summary>버튼 줄 가운데 (안내 · 결과)</summary>
        public const float GuideButtonsY = 525f;
        public const float ResultButtonsY = 600f;
        /// <summary>시계 가운데 (안내 = 왼쪽, 준비 · 측정 = 가운데)</summary>
        public static readonly Vector2 GuideClockCenter = new Vector2(240f, 245f);
        public static readonly Vector2 MeasureClockCenter = new Vector2(440f, 290f);
        /// <summary>준비 시계 가운데 (위 두 줄 문구와 12시 점이 겹치지 않게 측정보다 조금 아래)</summary>
        public static readonly Vector2 ReadyClockCenter = new Vector2(440f, 315f);
        /// <summary>시계 가운데 글자 y (시계 가운데 기준, 위 +): 준비 "준비" · "READY" / 측정 누른 횟수 · "/ 20" (바늘 아래)</summary>
        public const float ClockCenterTextReadyY = 8f;
        public const float ClockSubTextReadyY = -20f;
        public const float ClockCenterTextMeasureY = -40f;
        public const float ClockSubTextMeasureY = -66f;
        /// <summary>막대 가운데 y (측정 · 결과)</summary>
        public const float MeasureBarY = 470f;
        public const float ResultBarY = 350f;
        /// <summary>버튼 크기 · 간격</summary>
        public const float ButtonWidth = 180f;
        public const float ButtonSpacing = 30f;
        /// <summary>버튼 테두리 자식 이름 (Popup_Confirm 버튼과 같은 틀)</summary>
        public const string ButtonBorderName = "Img_Border";
        /// <summary>결과 큰 숫자 (Bold 58) · 실패 제목 글자 크기</summary>
        public const float ResultValueFontSize = 58f;
        public const float ResultFailTitleFontSize = 40f;

        // ───── 문구 (와이어프레임 README 그대로) ─────

        public const string Title = "오프셋 측정";
        public const string TitleEn = "OFFSET";

        public const string GuideHeading = "메트로놈 박에 맞춰 키를 눌러 주세요";
        public const string GuideLine = "화면은 박자를 알려 주지 않아요. 소리만 듣고 누르세요.\n플레이할 때 쓰는 이어폰 · 스피커 그대로 측정하세요.";
        public const string GuideKeysLabel = "누르는 키";
        public const string GuideKeysOr = "또는";
        /// <summary>{0} 준비 박 · {1} 측정 박 · {2} BPM · {3} 약 초</summary>
        public const string GuideSummaryFormat = "준비 {0}박 + 측정 {1}박 · {2} BPM · 약 {3}초";
        public const string GuideCurrentOffsetLabel = "지금 판정 오프셋";
        public const string GuideMusicNotice = "측정하는 동안 다른 음악은 멈춥니다";
        /// <summary>효과음(또는 메인) 음량이 0일 때 한 줄 (디자인에 없던 문구)</summary>
        public const string GuideSfxMutedWarning = "효과음 음량이 0이라 박이 들리지 않습니다";
        /// <summary>안내 왼쪽 음표 (소리로 맞춘다는 뜻)</summary>
        public const string GuideNotes = "♪ ♪ ♪ ♪";

        public const string ReadyHeading = "박을 들어 보세요";
        public const string ReadySub = "아직 누르지 않아도 됩니다";
        public const string ReadyCenter = "준비";
        public const string ReadyCenterEn = "READY";
        /// <summary>{0} 지난 준비 박 · {1} 준비 박 수</summary>
        public const string ReadyCountFormat = "{0} / {1}";

        public const string MeasureHeading = "박에 맞춰 누르세요";
        /// <summary>시계 가운데 아래 "/ 20"</summary>
        public const string MeasureTotalFormat = "/ {0}";

        public const string BarFast = "빠름";
        public const string BarFastEn = "FAST";
        public const string BarSlow = "느림";
        public const string BarSlowEn = "SLOW";
        public const string BarZero = "0";
        /// <summary>중앙값 표시 (보라 삼각)</summary>
        public const string MedianMark = "▼";

        public const string ResultHeading = "측정 결과";
        /// <summary>권장값 · 지금 값 표시: 양수 "+10ms", 0 "±0ms", 음수 "-10ms"</summary>
        public const string ValuePositiveFormat = "+{0}ms";
        public const string ValueZeroText = "±0ms";
        public const string ValueNegativeFormat = "-{0}ms";
        /// <summary>{0} 중앙값(반올림 전, 정수 ms) · {1} 권장값 표시</summary>
        public const string ResultLateFormat = "대체로 {0}ms 늦게 눌렀어요  →  판정 오프셋 {1} 권장";
        public const string ResultEarlyFormat = "대체로 {0}ms 빠르게 눌렀어요  →  판정 오프셋 {1} 권장";
        /// <summary>중앙값이 0ms로 반올림될 때 (디자인에 없던 문구)</summary>
        public const string ResultOnBeatFormat = "대체로 박에 맞춰 눌렀어요  →  판정 오프셋 {0} 권장";
        public const string ResultNowLabel = "지금";
        public const string ResultAfterLabel = "적용하면";
        public const string ResultArrow = "→";
        /// <summary>{0} 유효 · {1} 누른 횟수 · {2} 버림 기준 ms · {3} 버린 개수</summary>
        public const string ResultValidExcludedFormat = "유효 입력 {0} / {1} (박에서 {2}ms 넘게 벗어난 {3}개 제외)";
        /// <summary>버린 입력이 없을 때 (같음 화면도 이 줄)</summary>
        public const string ResultValidFormat = "유효 입력 {0} / {1}";
        public const string ResultSameMessage = "지금 설정이 맞습니다";
        public const string ResultSameDetail = "측정값이 지금 판정 오프셋과 같아요. 바꿀 필요가 없습니다.";
        public const string ResultFailTitle = "다시 측정해 주세요";
        public const string ResultFailMessage = "누른 타이밍이 고르지 않아 값을 정할 수 없어요";
        /// <summary>{0} 유효 · {1} 누른 횟수 · {2} 표준편차(정수 ms)</summary>
        public const string ResultFailDetailFormat = "유효 입력 {0} / {1} · 흩어짐 ±{2}ms";
        public const string ResultFailTip = "박 소리를 들으며 같은 손가락으로 일정하게 눌러 보세요";

        public const string ButtonCancel = "취소";
        public const string ButtonStart = "측정 시작";
        public const string ButtonStartEn = "START";
        public const string ButtonRetry = "다시 측정";
        public const string ButtonRetryEn = "RETRY";
        public const string ButtonApply = "적용";
        public const string ButtonApplyEn = "APPLY";
        public const string ButtonOk = "확인";
        public const string ButtonOkEn = "OK";
        /// <summary>강조 버튼 라벨 = 한글 + 작은 영문 (TMP 서식)</summary>
        public const string ButtonEnFormat = "{0}  <size=55%><cspace=0.2em>{1}</cspace></size>";

        /// <summary>키 안내 (Enter 시작 · Esc 닫기 / Esc 취소 / 키 누르기 · Esc 취소)</summary>
        public const string KeyStart = "시작";
        public const string KeyClose = "닫기";
        public const string KeyCancel = "취소";
        public const string KeyTap = "누르기";
        /// <summary>키 안내 칩 안 라인 키 사이 · 라인 키와 Space 사이</summary>
        public const string KeyJoin = " ";
        public const string KeySpaceJoin = " · ";
        /// <summary>키 안내 항목 ID (KeyGuideBar.SetVisible)</summary>
        public const string KeyStartId = "measure_start";
        public const string KeyCloseId = "measure_close";
        public const string KeyCancelId = "measure_cancel";
        public const string KeyTapId = "measure_tap";
        /// <summary>바인딩을 못 읽었을 때 키 이름 (A · S · ; · ' · Space)</summary>
        public static readonly string[] TapKeyFallbacks = { "A", "S", ";", "'", "Space" };
    }

    /// <summary>화면 프레임 설정 (FrameRateRules)</summary>
    public static class Display
    {
        /// <summary>
        /// 모니터 주사율이 이 값 미만이면 VSync를 끄고 이 프레임을 목표로 한다 (이상이면 VSync).
        /// 최소 프레임은 보장할 수 없고 상한만 정할 수 있다. VSync가 켜져 있으면 targetFrameRate는 무시된다.
        /// </summary>
        public const int MinTargetFrameRate = 60;
    }

    /// <summary>유저 플레이 데이터 파일 (기획서 2-4): 설정 + 공식·나만의 채보 기록</summary>
    public static class PlayerData
    {
        /// <summary>저장 파일 이름 (persistentDataPath 아래)</summary>
        public const string FileName = "PlayerData.json";

        /// <summary>지금 쓰는 파일 형식 버전. 형식이 바뀌면 올리고 불러올 때 변환한다</summary>
        public const int CurrentVersion = 1;

        /// <summary>직전 파일 백업 (PlayerData.json.bak)과 쓰는 중인 임시 파일 (PlayerData.json.tmp)</summary>
        public const string BackupSuffix = ".bak";
        public const string TempSuffix = ".tmp";

        /// <summary>읽지 못한 파일을 옮겨 둘 이름: {0} 시각 (yyyyMMdd_HHmmss)</summary>
        public const string BrokenFileFormat = "PlayerData_broken_{0}.json";
        public const string BrokenTimeFormat = "yyyyMMdd_HHmmss";

        /// <summary>기록 시각 형식 (UTC, ISO 8601)</summary>
        public const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";
    }

    /// <summary>결과 화면 표시 문구 (기획서 3-5 결과 11/17). 색은 UITheme(메뉴 화면 톤)에 둔다</summary>
    /// <summary>
    /// 결과 화면 등장 연출 시간표 (기획서 3-5 「결과」 등장 연출 · 🔧, 11/20). OnEnter = 0초, 초 단위, 이징은 모두 easeOutCubic.
    /// 계산은 ResultIntroTimeline. NEW RECORD · FC가 없으면 그 단계만 빠지고 뒤 시각은 그대로다.
    /// </summary>
    public static class ResultIntro
    {
        /// <summary>곡 정보 (앨범 알파 + 크기, 제목 · 아티스트 · 난이도 줄 알파 + 왼쪽에서)</summary>
        public const float AlbumStart = 0f;
        public const float TitleStart = 0.06f;
        public const float ArtistStart = 0.14f;
        public const float ChartLineStart = 0.22f;
        public const float SongInfoDuration = 0.25f;
        public const float AlbumStartScale = 0.85f;
        public const float SongInfoOffsetPx = 30f;

        /// <summary>SCORE (라벨 + 숫자): 알파 + 아래 16px에서</summary>
        public const float ScoreStart = 0.45f;
        public const float ScoreDuration = 0.25f;
        public const float ScoreOffsetPx = 16f;
        /// <summary>점수 숫자 올라감 0 → 점수</summary>
        public const float ScoreCountStart = 0.50f;
        public const float ScoreCountDuration = 0.75f;

        /// <summary>NEW RECORD (점수) · BEST + 차이</summary>
        public const float NewScoreStart = 1.25f;
        public const float BestStart = 1.25f;
        public const float BestDuration = 0.20f;

        /// <summary>판정 줄: 1.45 + 0.12 × 줄 번호. 알파 + 왼쪽 24px, 개수 0.35초</summary>
        public const float JudgeRowStart = 1.45f;
        public const float JudgeRowInterval = 0.12f;
        public const float JudgeRowDuration = 0.20f;
        public const float JudgeRowOffsetPx = 24f;
        public const float JudgeCountDuration = 0.35f;

        /// <summary>FAST / SLOW: 알파 0.2초, 막대 폭 · 개수 0.35초</summary>
        public const float FastSlowStart = 1.95f;
        public const float FastSlowFadeDuration = 0.20f;
        public const float FastSlowDuration = 0.35f;

        /// <summary>RATE 칸 · MAX COMBO 칸: 알파 + 아래 12px (0.2초), 값 0.4초</summary>
        public const float RateStart = 2.30f;
        public const float ComboStart = 2.80f;
        public const float CardDuration = 0.20f;
        public const float CardOffsetPx = 12f;
        public const float CardValueDuration = 0.40f;

        /// <summary>NEW RECORD (RATE · 콤보) · FC: 톡 튀어나옴</summary>
        public const float NewRateStart = 2.70f;
        public const float FullComboStart = 3.20f;
        public const float NewComboStart = 3.30f;
        public const float PopDuration = 0.20f;
        public const float FullComboDuration = 0.22f;
        /// <summary>톡: 크기 0.6 → 1.15 (앞 절반) → 1, 알파는 앞 절반 동안 0 → 1</summary>
        public const float PopStartScale = 0.6f;
        public const float PopPeakScale = 1.15f;
        public const float PopPeakAt = 0.5f;

        /// <summary>랭크 도장: 크기 2.0 → 0.88 (0.55 지점) → 1.0, 알파는 처음 1/3 동안 0 → 1, 0.55 지점 전후로 밝기 +80%</summary>
        public const float RankStart = 3.45f;
        public const float RankDuration = 0.35f;
        public const float RankStartScale = 2.0f;
        public const float RankSquashScale = 0.88f;
        public const float RankImpactAt = 0.55f;
        public const float RankFadeFraction = 1f / 3f;
        /// <summary>번쩍임 세기 (밝기 +80%)와 0.55 지점 앞뒤로 퍼지는 폭 (진행도)</summary>
        public const float RankFlashBoost = 0.8f;
        public const float RankFlashHalfWidth = 0.2f;

        /// <summary>카이로스 입 전환 (Idle → Talk) · 대화창 (11/25): 랭크 도장이 끝나고 KairosTalkDelay 뒤(t0 = KairosTalkStart)</summary>
        public const float KairosTalkDelay = 0.2f;
        public const float KairosTalkStart = RankStart + RankDuration + KairosTalkDelay;
        /// <summary>Talk 알파 0 → 1</summary>
        public const float KairosTalkFade = 0.08f;
        /// <summary>카이로스가 위로 KairosBouncePx 갔다 오는 시간 (10 · sin(π · q))</summary>
        public const float KairosBounce = 0.3f;
        public const float KairosBouncePx = 10f;
        /// <summary>대화창 알파 0 → 1, 크기 DialogStartScale → 1 (ease-out cubic)</summary>
        public const float DialogDuration = 0.25f;
        public const float DialogStartScale = 0.92f;

        /// <summary>결과 값 연출 끝 (카이로스를 뺀 나머지)</summary>
        public const float ValuesEndSeconds = 3.90f;
        /// <summary>카이로스 입 전환이 끝나는 시각 (t0 + 튐)</summary>
        public const float KairosEndSeconds = KairosTalkStart + KairosBounce;

        /// <summary>연출 끝 (일반 입력 받기) = 결과 값 · 카이로스 중 늦은 쪽</summary>
        public const float EndSeconds = KairosEndSeconds > ValuesEndSeconds ? KairosEndSeconds : ValuesEndSeconds;
    }

    /// <summary>결과 화면 대화창의 랭크별 멘트 (11/25). 고르는 규칙은 ResultLineRules</summary>
    public static class ResultLines
    {
        public const string AllPerfect = "완벽한 연주였어! 전부 다 기록했어.";
        /// <summary>S ~ A</summary>
        public const string High = "가슴이 뛰는 노래였어. 이 느낌, 꼭 기록해 둘게!";
        /// <summary>B ~ D</summary>
        public const string Middle = "좋은 노래야. 조금씩 기억이 돌아오고 있어.";
        public const string Failed = "괜찮아, 다시 해 보자. 노래는 어디 안 가니까.";
    }

    public static class Result
    {
        /// <summary>화면 이름 (곡 선택 "SONG SELECT"와 같은 형식)</summary>
        public const string ScreenName = "RESULT";
        public const string ScreenNameKo = "결과";

        /// <summary>카이로스 일러스트 (Resources.Load 경로): 입 다묾 · 입 벌림 (입 주변 말고 같은 그림)</summary>
        public const string KairosIdleSpritePath = "Images/Result/Kairos_Result_Idle";
        public const string KairosTalkSpritePath = "Images/Result/Kairos_Result_Talk";

        /// <summary>카이로스 대화창 첫 줄 (둘째 줄은 곡의 감정 키워드, 셋째 줄은 ResultLines)</summary>
        public const string DialogLabel = "이 곡에서 되찾은 감정";

        public const string ScoreLabel = "SCORE";
        public const string RateLabel = "RATE";
        public const string MaxComboLabel = "MAX COMBO";

        /// <summary>이전 최고 점수 줄: {0} 이전 최고 점수 (쉼표 없음). 뒤에 차이를 붙인다</summary>
        public const string BestFormat = "BEST {0}";

        /// <summary>점수 차이 부호 (게임 글꼴에 U+2212가 없어 "-")</summary>
        public const string DiffPlus = "+";
        public const string DiffMinus = "-";
        public const string DiffZero = "±0";

        /// <summary>최대 콤보 전체: {0} = 노트 수 + 롱노트 유지 틱 수</summary>
        public const string MaxComboTotalFormat = "/ {0}";

        /// <summary>
        /// 판정 이름 이미지 배율 (11/19, 인게임 판정 패널과 같은 이미지 JudgeSprites). 결과 화면 글자가 인게임보다 작아 따로 둔다.
        /// 판정 4개: 이미지 안 글자 높이 약 93px × 0.176 ≈ 16.4px (바꾸기 전 카트 고딕 19의 대문자 높이 16.4px).
        /// FAST·SLOW: 약 34px × 0.356 ≈ 12.1px (바꾸기 전 카트 고딕 14의 대문자 높이 12.1px).
        /// </summary>
        public const float JudgeImageScale = 0.176f;
        public const float FastSlowImageScale = 0.356f;

        /// <summary>곡 정보 셋째 줄 배속: {0} 배속</summary>
        public const string SpeedFormat = "· x{0:0.0}";

        /// <summary>나만의 채보 이름이 이 폭(px)을 넘으면 줄임표 (뱃지·Lv·배속은 항상 보이게)</summary>
        public const float MaxChartNameWidth = 520f;
    }

    /// <summary>곡 선택 화면 표시 문구·값 (기획서 3-3 곡 선택 화면 개편 11/17 · 나만의 채보 탭 11/18 개정 · 3-7 ④ 새 채보 팝업). 색은 여기 두지 않고 UITheme(메뉴 화면 톤)에 둔다</summary>
    /// <summary>TIP 한 줄 (분류 · 문구)</summary>
    public readonly struct LoadingTip
    {
        public readonly string Category;
        public readonly string Text;

        public LoadingTip(string category, string text)
        {
            Category = category;
            Text = text;
        }
    }

    /// <summary>칸보다 긴 제목이 전광판처럼 흐르는 시간 (UIMarqueeText · MarqueeTimeline, 11/24)</summary>
    public static class Marquee
    {
        /// <summary>처음 위치에서 멈추는 시간 (초)</summary>
        public const float StartDelay = 1.5f;
        /// <summary>왼쪽으로 흐르는 속도 (px/초, 1920×1080 Canvas 기준)</summary>
        public const float Speed = 60f;
        /// <summary>끝 글자가 칸 오른쪽 끝에 닿은 뒤 멈추는 시간 (초)</summary>
        public const float EndDelay = 1.0f;
        /// <summary>처음으로 되돌릴 때 사라지는 시간 · 나타나는 시간 (초, 각각)</summary>
        public const float ReturnFade = 0.25f;
        /// <summary>칸 좌우 경계 흐림 (px)</summary>
        public const int EdgeSoftness = 12;
    }

    /// <summary>일반 로딩 오버레이 (기획서 3-9 「일반 로딩」, Canvas_Loading)</summary>
    public static class Loading
    {
        /// <summary>최소 표시 시간 (초, 들어오기 0초부터)</summary>
        public const float MinSeconds = 1.5f;

        /// <summary>들어오기 연출 길이 (초). 끝나면 화면을 다 덮고, 이 뒤에 지금 씬을 떠나고 다음 씬을 불러온다</summary>
        public const float InSeconds = 0.5f;

        /// <summary>나가기 연출 길이 (초). 끝나면 다음 씬 OnEnter</summary>
        public const float OutSeconds = 0.5f;

        // 들어오기 · 나가기 「일러스트 먼저」 (초, 각 0.5초 안)
        /// <summary>들어오기: 일러스트 · 화면 이름 알파 0 → 1 (0 ~ 0.3, easeInOutCubic)</summary>
        public const float InFrontStart = 0f;
        public const float InFrontDuration = 0.3f;
        /// <summary>들어오기: 띠 y 1080 → 864 (0.2 ~ 0.5, easeOutCubic)</summary>
        public const float InBandStart = 0.2f;
        public const float InBandDuration = 0.3f;
        /// <summary>나가기: 띠 y 864 → 1080 (0 ~ 0.3, easeInCubic). 일러스트는 그대로</summary>
        public const float OutBandStart = 0f;
        public const float OutBandDuration = 0.3f;
        /// <summary>나가기: 일러스트 · 화면 이름 알파 1 → 0 (0.15 ~ 0.5, easeInOutCubic)</summary>
        public const float OutFrontStart = 0.15f;
        public const float OutFrontDuration = 0.35f;

        /// <summary>정렬 순서 (Canvas_Overlay 팝업 100 · 곡 로딩 200보다 위)</summary>
        public const int SortOrder = 210;

        /// <summary>로딩 일러스트 폴더 (Resources 안). 이 폴더의 스프라이트를 모두 읽어 무작위로 고른다</summary>
        public const string IllustFolder = "Images/Loading";

        /// <summary>점 하나가 켜지는 간격 (초). 3개 뒤 처음부터</summary>
        public const float DotStepSeconds = 0.33f;

        /// <summary>꺼진 점 알파</summary>
        public const float DotOffAlpha = 0.25f;

        public const string ScreenName = "LOADING";
        public const string NowLoading = "NOW LOADING";
        public const string TipBadge = "TIP";

        public const string ToSongSelect = "곡 선택으로 이동";
        public const string ToEditor = "에디터로 이동";
        public const string ToTitle = "타이틀로 이동";
        public const string ToTestPlay = "테스트 플레이로 이동";

        public const string CategoryControl = "조작 · CONTROL";
        public const string CategoryJudge = "판정 · JUDGE";
        public const string CategoryEditor = "에디터 · EDITOR";

        /// <summary>TIP 목록 (게임 플레이 관련만, 키는 InputSystem_Actions 바인딩 기준)</summary>
        public static readonly LoadingTip[] Tips =
        {
            new LoadingTip(CategoryControl, "곡 선택과 플레이 중에 1 · 2 키로 배속을 바꿀 수 있어요."),
            new LoadingTip(CategoryControl, "플레이 중 PgUp · PgDn으로 배경 밝기를 조절할 수 있어요."),
            new LoadingTip(CategoryControl, "곡 선택에서 Tab으로 공식 채보와 나만의 채보를 오갈 수 있어요."),
            new LoadingTip(CategoryJudge, "MISS 없이 끝내면 FULL COMBO, 모두 PERFECT면 ALL PERFECT예요."),
            new LoadingTip(CategoryEditor, "에디터에서 Ctrl+Z로 되돌리고, Ctrl+Y로 다시 할 수 있어요."),
            new LoadingTip(CategoryEditor, "에디터에서 Space로 재생하고 멈출 수 있어요."),
            new LoadingTip(CategoryEditor, "나만의 채보 탭에서 채보를 고르고 E를 누르면 바로 편집할 수 있어요.")
        };
    }

    /// <summary>암전 로딩 오버레이 (기획서 3-10 「암전 로딩」, Canvas_FadeLoading). 인게임 → 결과에만 쓴다</summary>
    public static class FadeLoading
    {
        /// <summary>열기 길이 (초): 검은 덮개 알파 0 → 1 · 곡 음악 계수 1 → 0, ease-in t²</summary>
        public const float OpenSeconds = 0.5f;

        /// <summary>최소 시간 (초, 열기 끝부터). 결과 씬이 빨리 준비돼도 검은 화면을 이만큼 둔다</summary>
        public const float MinSeconds = 0.2f;

        /// <summary>인게임 재시작(F5 · 일시정지 → 다시 하기) 암전의 최소 시간 (초, 열기 끝부터). 결과로 가는 암전(MinSeconds)보다 검은 화면을 조금 더 둔다</summary>
        public const float RestartMinSeconds = 0.4f;

        /// <summary>닫기 길이 (초): 알파 1 → 0, ease-out 1 − (1 − t)². 끝나면 결과 OnEnter</summary>
        public const float CloseSeconds = 0.45f;

        /// <summary>정렬 순서 (Canvas_Overlay 팝업 100 · 곡 로딩 200 · 일반 로딩 210보다 위)</summary>
        public const int SortOrder = 220;
    }

    /// <summary>
    /// 곡 로딩 오버레이 (기획서 3-8 「곡 로딩」) · 시계 (11/26 개편, 와이어프레임 21_SongLoading_Clock). 시간은 모두 초 (unscaled, 열기 연출 0초 = Open 다음 프레임).
    /// 시간표 계산은 SongLoadingClockTimeline이 한다.
    /// </summary>
    public static class SongLoading
    {
        /// <summary>정렬 순서 (Canvas_Overlay 팝업 100보다 위)</summary>
        public const int SortOrder = 200;

        // ───── 열기 ─────
        /// <summary>곡 배경 + Dim 페이드인 0 ~ 0.25</summary>
        public const float BackgroundFadeSeconds = 0.25f;
        /// <summary>앨범 알파 0 → 1, 크기 0.9 → 1 (OutCubic) 0.1 ~ 0.45</summary>
        public const float AlbumStart = 0.1f;
        public const float AlbumSeconds = 0.35f;
        public const float AlbumStartScale = 0.9f;
        /// <summary>앨범 번쩍 알파 0.25 → 0, 0.1 ~ 0.24</summary>
        public const float FlashStart = 0.1f;
        public const float FlashSeconds = 0.14f;
        public const float FlashAlpha = 0.25f;
        /// <summary>앨범 뒤 빛 0.1 ~ 0.8: 크기 앨범의 1.05 → 1.5배, 알파 0 → 0.35 → 0 (sin)</summary>
        public const float GlowStart = 0.1f;
        public const float GlowSeconds = 0.7f;
        public const float GlowStartScale = 1.05f;
        public const float GlowEndScale = 1.5f;
        public const float GlowMaxAlpha = 0.35f;
        /// <summary>시계 링(눈금 · 호 · 점) 알파 0 → 1, 크기 1.15 → 1 (OutCubic) 0.3 ~ 0.7</summary>
        public const float ClockStart = 0.3f;
        public const float ClockSeconds = 0.4f;
        public const float ClockStartScale = 1.15f;
        /// <summary>제목 · 아티스트 · 뱃지 · 채보 이름 알파 0 → 1, 아래 10px에서 제자리 0.5 ~ 0.8</summary>
        public const float InfoStart = 0.5f;
        public const float InfoSeconds = 0.3f;
        public const float InfoRise = 10f;
        /// <summary>SD · 막대 · LOADING 알파 0 → 1 (0.25초), SD는 위 60px에서 내려와 앉음 (OutCubic 0.35초) 0.6 ~ 0.95</summary>
        public const float SdStart = 0.6f;
        public const float SdFadeSeconds = 0.25f;
        public const float SdDropSeconds = 0.35f;
        public const float SdDrop = 60f;
        /// <summary>열기 연출 끝 (SD가 앉는 시각). 열기 중에는 로드하지 않고 이 뒤에 앞 씬 OnExit · 로드를 시작한다 (11/19)</summary>
        public const float OpenSeconds = 0.95f;

        // ───── 바늘 ─────
        /// <summary>바늘 시작 · 한 바퀴 시간: fillAmount = min(EaseInOut((t − 0.8) / 1.6), 로딩 진행)</summary>
        public const float HandStart = 0.8f;
        public const float HandSeconds = 1.6f;
        /// <summary>씬 로드(AsyncOperation.progress / 0.9)가 차지하는 로딩 진행 몫. 인게임 Init이 끝나면 1</summary>
        public const float SceneLoadProgressWeight = 0.9f;
        /// <summary>바늘 끝 점이 도는 원 반지름 (px, 시계 중심 기준)</summary>
        public const float ClockRadius = 300f;

        // ───── 끝 (T = 바늘이 12시에 닿은 순간) ─────
        /// <summary>12시 반짝 알파 0 → 1 → 0 (sin), T ~ T+0.3</summary>
        public const float SparkSeconds = 0.3f;
        /// <summary>글자 · SD · 막대 · LOADING 알파 1 → 0, T ~ T+0.25</summary>
        public const float EndFadeSeconds = 0.25f;
        /// <summary>암전 알파 0 → 1 (InOutCubic), T+0.3 ~ T+0.65</summary>
        public const float BlackoutStart = 0.3f;
        public const float BlackoutSeconds = 0.35f;
        /// <summary>검은 화면 유지 (정리 UnloadUnusedAssets · GC는 여기서). 정리가 더 걸리면 그만큼 늘린다</summary>
        public const float BlackHoldSeconds = 0.15f;
        /// <summary>오버레이 전체 알파 1 → 0, T+0.8 ~ T+1.15. 다 걷힌 뒤 다음 씬 OnEnter</summary>
        public const float RevealSeconds = 0.35f;

        /// <summary>암전이 끝나는 시각 (T 기준) = 0.65</summary>
        public const float BlackedOutAt = BlackoutStart + BlackoutSeconds;
        /// <summary>걷히기 시작하는 가장 이른 시각 (T 기준) = 0.8</summary>
        public const float RevealStart = BlackedOutAt + BlackHoldSeconds;
        /// <summary>가장 짧은 전체 시간 = 0.8 + 1.6 + 1.15 = 3.55</summary>
        public const float MinTotalSeconds = HandStart + HandSeconds + RevealStart + RevealSeconds;

        // ───── 배치 · 글자 ─────
        /// <summary>곡 배경 흐림 (1920×1080 기준 px 표준편차, 블러 반지름 약 30px 상당)</summary>
        public const float BlurSigmaPx = 30f;
        /// <summary>곡 배경 흐림 반복 횟수</summary>
        public const int BlurIterations = 2;
        /// <summary>레벨 ("Lv. 7")</summary>
        public const string LevelFormat = "Lv. {0}";
        /// <summary>나만의 채보 줄 ("CHART  내가 만든 채보", 두 칸 띄움)</summary>
        public const string ChartFormat = "CHART  {0}";
        public const string LoadingText = "LOADING";
    }

    /// <summary>곡 미리 듣기 (곡 선택, 11/25). 시간은 모두 초</summary>
    public static class SongPreview
    {
        /// <summary>시작 지점을 정하지 않은 곡의 시작 = 곡 길이 × 이 값</summary>
        public const double DefaultStartRatio = 0.35;

        /// <summary>길이를 정하지 않은 곡의 길이</summary>
        public const double DefaultLengthSeconds = 15.0;

        /// <summary>곡을 바꾸고 새 곡이 시작할 때까지 (↑↓로 빠르게 훑을 때 소리가 튀지 않게). 앞 곡 페이드(SwitchFadeOut)가 이 안에 끝난다</summary>
        public const float StartDelay = 0.3f;

        /// <summary>시작 · 반복 시작 페이드 인</summary>
        public const float FadeIn = 0.5f;

        /// <summary>구간 끝 페이드 아웃</summary>
        public const float FadeOutAtEnd = 1f;

        /// <summary>다른 곡을 고른 순간부터 지금 곡 페이드 아웃 (원래 곡으로 돌아오면 같은 시간에 되살린다)</summary>
        public const float SwitchFadeOut = 0.25f;

        /// <summary>곡 선택을 떠날 때 페이드 아웃</summary>
        public const float LeaveFadeOut = 0.3f;

        /// <summary>설정 음량에 곱하는 미리 듣기 음량 계수</summary>
        public const float Volume = 1f;
    }

    /// <summary>UI 효과음 (11/29, 타이틀부터). SoundManager가 Init에서 Resources로 미리 불러온다</summary>
    public static class Sound
    {
        /// <summary>버튼 사이 이동 소리 (Resources 기준 경로, 확장자 없음)</summary>
        public const string UiMoveSfxPath = "Sound/SFX/UI_Move";

        /// <summary>버튼 클릭 · Enter 결정 소리 (Resources 기준 경로, 확장자 없음)</summary>
        public const string UiClickSfxPath = "Sound/SFX/UI_Click";

        /// <summary>같은 UI 효과음을 다시 낼 수 있는 최소 간격 (초, unscaled). 이 안에 다시 오면 무시한다</summary>
        public const float UiSfxMinInterval = 0.03f;

        /// <summary>슬라이더 값이 바뀔 때 이동 소리의 최소 간격 (초, unscaled). 마우스로 끄는 동안 너무 잦지 않게 (설정 창 음량)</summary>
        public const float UiSliderSfxMinInterval = 0.08f;

        /// <summary>인게임 일시정지 소리 (ESC로 일시정지 메뉴를 열 때, Resources 기준 경로, 확장자 없음)</summary>
        public const string PauseSfxPath = "Sound/SFX/Pause";

        /// <summary>결과 화면 랭크 도장 소리 (랭크가 찍히는 순간 · 찍히기 전 건너뛰기, Resources 기준 경로, 확장자 없음)</summary>
        public const string RankBadgeSfxPath = "Sound/SFX/Rank_Badge";

        /// <summary>곡 끝 ALL PERFECT 연출 소리 (모든 노트 판정 순간, 3초 · 1.0초에 12시 "철컥", Resources 기준 경로, 확장자 없음)</summary>
        public const string ClearAllPerfectSfxPath = "Sound/SFX/Clear_AllPerfect";

        /// <summary>곡 끝 FULL COMBO 연출 소리 (모든 노트 판정 순간, 3초, Resources 기준 경로, 확장자 없음)</summary>
        public const string ClearFullComboSfxPath = "Sound/SFX/Clear_FullCombo";

        /// <summary>곡 선택 시작 소리 (Enter · 시작 버튼으로 인게임을 시작할 때 클릭 소리 대신, DJ 되감기. 곡 로딩은 무음, Resources 기준 경로, 확장자 없음)</summary>
        public const string SongSelectStartSfxPath = "Sound/SFX/SongSelect_Start";
    }

    /// <summary>타이틀 · 결과 BGM (11/30, SoundManager.PlayBgm · StopBgm, 시간표 BgmSequencer)</summary>
    public static class Bgm
    {
        /// <summary>타이틀 BGM (Resources 기준 경로, 확장자 없음)</summary>
        public const string TitlePath = "Sound/BGM/Title_Theme";

        /// <summary>결과 BGM (Resources 기준 경로, 확장자 없음)</summary>
        public const string ResultPath = "Sound/BGM/Result_Theme";

        /// <summary>씬에 들어올 때 페이드 인 (초, unscaled). 결과 BGM 첫 소리가 커서 "툭" 하지 않게 0부터 키운다</summary>
        public const float FadeIn = 0.3f;

        /// <summary>씬을 떠날 때(OnExit, 로딩 화면이 다 덮은 뒤) 페이드 아웃 (초, unscaled). 다음 씬을 불러오는 동안 끝난다. 이미 LeaveFadeOut으로 줄이는 중이면 안전장치로만 남는다</summary>
        public const float FadeOut = 0.5f;

        /// <summary>
        /// 이동을 누른 순간 페이드 아웃 (초, unscaled): 결과 다시 하기(곡 로딩) · 돌아가기(일반 로딩)가 시작된 프레임에 줄이기 시작한다.
        /// 곡 선택 → 곡 로딩의 미리 듣기 페이드 아웃(SongPreview.LeaveFadeOut)과 같은 값
        /// </summary>
        public const float LeaveFadeOut = SongPreview.LeaveFadeOut;

        /// <summary>
        /// 반복 크로스페이드 (초). 곡 끝 이만큼 전에 다른 소스로 처음부터 재생하고 등전력으로 섞는다
        /// (두 곡 모두 끝 약 0.6초가 페이드아웃이라 그대로 반복하면 잠깐 조용해진다)
        /// </summary>
        public const float LoopCrossfadeSeconds = 2.0f;

        /// <summary>
        /// BGM만 낮추는 음량 (메인 × 음악 위에 곱한다). 결과 BGM(가장 큰 0.4초 RMS 약 −14dBFS)이 랭크 도장 소리(약 −18dBFS)보다 4dB쯤 커서 −4.4dB
        /// </summary>
        public const float Volume = 0.6f;
    }

    public static class SongSelect
    {
        /// <summary>
        /// 값이 없을 때 표시 (최고 기록·랭크, 없는 난이도의 레벨). 긴 줄표 모양이지만 게임 글꼴(NEXON Lv2 Gothic)에
        /// U+2014(—)가 없어 같은 모양의 U+2015(―)를 쓴다.
        /// </summary>
        public const string EmptyValue = "―";

        /// <summary>난이도 카드 레벨: {0} 레벨</summary>
        public const string LevelFormat = "Lv. {0}";

        /// <summary>곡 정보 칸 라벨</summary>
        public const string BpmLabel = "BPM";
        public const string TimeLabel = "TIME";
        /// <summary>BPM 범위: {0} 최소, {1} 최대, {2} ~ 글자 색 (RRGGBB)</summary>
        public const string BpmRangeFormat = "{0} <color=#{2}>~</color> {1}";

        /// <summary>배속 표시: {0} 배속 (소수 첫째 자리까지)</summary>
        public const string SpeedFormat = "x{0:0.0}";

        /// <summary>화면 이름 (타이틀 로고와 같은 형식)</summary>
        public const string ScreenName = "SONG SELECT";
        public const string ScreenNameKo = "곡 선택";
        /// <summary>화면 이름 글자 간격 (TMP characterSpacing, 0.01em 단위)</summary>
        public const float ScreenNameCharacterSpacing = 15f;

        /// <summary>탭 이름 (한글 + 영문 작은 글씨)</summary>
        public const string TabOfficial = "공식 채보";
        public const string TabOfficialEn = "OFFICIAL";
        public const string TabMyChart = "나만의 채보";
        public const string TabMyChartEn = "MY CHARTS";

        /// <summary>구역 머리글</summary>
        public const string DifficultyHeader = "DIFFICULTY · 난이도";
        public const string MyChartHeader = "MY CHART · 고른 채보";
        /// <summary>+ 줄을 골랐을 때 고른 채보 자리 머리글</summary>
        public const string NewChartHeader = "MY CHART · 새 채보 생성";
        public const string SongListHeader = "SONGS · 곡 목록";
        public const string MyChartListHeader = "MY CHARTS · 곡별 나만의 채보";
        /// <summary>배속 줄 라벨 두 줄</summary>
        public const string SpeedLabel = "SPEED";
        public const string SpeedLabelKo = "배속";

        /// <summary>목록 위쪽 숫자: {0} 지금 순번, {1} 전체 수 (두 자리)</summary>
        public const string SongCountFormat = "{0:00} / {1:00}";
        /// <summary>나만의 채보 탭 위쪽 숫자: {0} 지금 고른 곡 순번, {1} 전체 곡 수, {2} 전체 채보 수 (예: "곡 02 / 08 · 채보 5")</summary>
        public const string MyChartCountFormat = "곡 {0:00} / {1:00} · 채보 {2}";
        /// <summary>+ 줄을 골랐을 때 위쪽 숫자: {0} 지금 고른 곡 순번, {1} 전체 곡 수 (예: "곡 01 / 08 · 새 채보 생성")</summary>
        public const string NewChartCountFormat = "곡 {0:00} / {1:00} · 새 채보 생성";

        /// <summary>나만의 채보 곡 머리 줄 채보 수: {0} 채보 수 (1이면 단수, 0이면 NO CHART)</summary>
        public const string GroupChartCountFormat = "{0} CHARTS";
        public const string GroupChartCountOne = "1 CHART";
        public const string GroupNoChart = "NO CHART";

        /// <summary>"+ 새 채보 생성" 줄 (Btn_NewChart): 이름 · + 글자</summary>
        public const string NewChartRowLabel = "새 채보 생성";
        public const string NewChartRowPlus = "+";

        /// <summary>+ 줄을 골랐을 때 왼쪽 점선 카드 (채보 머리 + 기록 패널 자리). 힌트 앞에 Enter 키 모양이 붙는다</summary>
        public const string NewChartCardTitle = "새 채보 생성";
        public const string NewChartCardHint = "채보 이름 · 레벨 입력  →  에디터";

        /// <summary>나만의 채보 항목·카드의 레벨: {0} 레벨</summary>
        public const string MyChartLevelFormat = "Lv. {0}";

        /// <summary>채보 머리 오른쪽: {0} 마지막 수정 시각</summary>
        public const string MyChartModifiedFormat = "마지막 수정 <b>{0}</b>";
        /// <summary>마지막 수정 시각 형식 (지역 시간)</summary>
        public const string ModifiedTimeFormat = "MM/dd HH:mm";

        /// <summary>최고 기록 카드 이름</summary>
        public const string BestScoreLabel = "BEST SCORE";
        public const string RateLabel = "RATE";
        public const string ComboLabel = "MAX COMBO";
        public const string RankLabel = "RANK";
        /// <summary>난이도 탭 · 채보 머리의 레벨 라벨</summary>
        public const string LevelLabel = "LEVEL";
        /// <summary>기록이 없을 때 (난이도 탭 오른쪽 · 기록 패널 점수 자리)</summary>
        public const string NotPlayed = "NOT PLAYED";
        /// <summary>MAX COMBO 칸: {0} 최고 콤보, {1} 최대 콤보, {2} 분모 색 (RRGGBB). 분모 16</summary>
        public const string ComboFormat = "{0} <size=16><color=#{2}>/ {1}</color></size>";
        /// <summary>기록 패널 점수 글자 크기: 점수 / NOT PLAYED</summary>
        public const float ScoreFontSize = 56f;
        public const float NotPlayedFontSize = 38f;
        /// <summary>시작 버튼 최소 폭 · 좌우 여백 합 (이름이 길면 글자에 맞춰 넓어진다)</summary>
        public const float StartButtonMinWidth = 230f;
        public const float StartButtonPadding = 50f;

        /// <summary>RATE 표시: 소수 둘째 자리 % (반올림하지 않고 버림, InvariantCulture)</summary>
        public const string RateFormat = "{0:0.00}%";

        /// <summary>시작 버튼 (하단 바 오른쪽 끝). + 줄을 고르면 "새 채보 생성 / NEW"</summary>
        public const string StartLabel = "시작";
        public const string StartLabelEn = "START";
        public const string NewChartStartLabel = "새 채보 생성";
        public const string NewChartStartLabelEn = "NEW";

        /// <summary>
        /// 편집 버튼 Btn_Edit (12/1, 와이어프레임 24): 시작 버튼 왼쪽 간격 18, 폭 188 (시작 버튼과 같은 높이). [E] 키 칩 + "편집" 22 + "EDIT" 13.
        /// 나만의 채보 탭에서 채보 줄을 골랐을 때만 보인다.
        /// </summary>
        public const string EditLabel = "편집";
        public const string EditLabelEn = "EDIT";
        public const float EditButtonWidth = 188f;
        public const float EditButtonGap = 18f;

        /// <summary>
        /// 채보 삭제 휴지통 버튼 Btn_DeleteChart (12/1): 지름 38 · 모서리 9, 중심 x 1876(화면 오른쪽에서 44), y는 대상 채보 줄 가운데.
        /// 고른 채보 줄(마우스를 올린 채보 줄이 있으면 그 줄)에 보이고, 줄이 목록 보이는 칸 밖으로 스크롤되면 숨긴다.
        /// </summary>
        public const float DeleteButtonRightOffset = 44f;

        /// <summary>휴지통 버튼 누르기 칸을 줄 쪽으로 넓히는 폭 (줄 → 버튼으로 마우스를 옮기는 사이에 버튼이 숨지 않게)</summary>
        public const float DeleteButtonHitPadding = 20f;

        /// <summary>빈 상태 문구</summary>
        public const string OfficialEmpty = "공식 채보가 없습니다";

        /// <summary>새 채보 팝업 (Popup_NewChart, 기획서 3-7 ④)</summary>
        public const string NewChartTitle = "새 채보 생성";
        public const string NewChartTitleEn = "NEW CHART";
        public const string NewChartNameLabel = "채보 이름";
        public const string NewChartLevelLabelFormat = "레벨 ({0}~{1})";
        public const string NewChartDefaultNameFormat = "새 채보 {0}";
        public const string NewChartNameEmpty = "채보 이름을 입력해 주세요";
        public const string NewChartCancelLabel = "취소";
        public const string NewChartCreateLabel = "만들기";
        /// <summary>곡 카드 둘째 줄: {0} 아티스트, {1} BPM, {2} 곡 길이</summary>
        public const string NewChartSongInfoFormat = "{0} · BPM {1} · {2}";
        /// <summary>처음 레벨</summary>
        public const int NewChartDefaultLevel = 7;
        /// <summary>팝업 폭 · 입력칸 높이 · 오류 테두리 두께</summary>
        public const float NewChartWidth = 600f;
        public const float NewChartInputHeight = 52f;

        /// <summary>곡 배경 크로스페이드 시간 (초, 실제 시간)</summary>
        public const float BackgroundFadeSeconds = 0.25f;

        /// <summary>블러 처리 해상도 = 입력 ÷ 이 값</summary>
        public const int BlurDownsample = 4;

        /// <summary>블러 반복 횟수 (가로 1회 + 세로 1회가 한 번)</summary>
        public const int BlurIterations = 2;

        /// <summary>블러 결과 기준 화면 비율 (16:9). 다른 비율 입력은 가운데를 잘라 맞춘다</summary>
        public const float BlurAspect = 16f / 9f;
    }

    /// <summary>채보 에디터 규칙</summary>
    public static class Editor
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 15;

        /// <summary>1마디의 박 수 (4/4 고정)</summary>
        public const int BeatsPerMeasure = 4;

        /// <summary>라인 수 (4키)</summary>
        public const int LaneCount = 4;

        /// <summary>편집 중 위치 단위. 1박 = 48틱 (모든 스냅 선택지가 정수로 나누어떨어진다)</summary>
        public const int TicksPerBeat = 48;

        /// <summary>
        /// 박자 스냅 선택지. Division n은 1박을 n칸으로 나눈다 (스냅 한 칸 = TicksPerBeat ÷ n 틱).
        /// 드롭다운 옵션은 이 순서와 표시 이름으로 만든다.
        /// </summary>
        public static readonly SnapOption[] SnapOptions =
        {
            new SnapOption(1, "4분음표 · 1박 1칸"),
            new SnapOption(2, "8분음표 · 1박 2칸"),
            new SnapOption(3, "셋잇단 8분 · 1박 3칸"),
            new SnapOption(4, "16분음표 · 1박 4칸"),
            new SnapOption(6, "셋잇단 16분 · 1박 6칸"),
            new SnapOption(8, "32분음표 · 1박 8칸"),
            new SnapOption(12, "셋잇단 32분 · 1박 12칸"),
            new SnapOption(16, "64분음표 · 1박 16칸"),
        };

        /// <summary>박자 스냅 기본값 (n = 4, 16분음표)</summary>
        public const int DefaultSnapDivision = 4;

        /// <summary>
        /// 그리드 높이 x1.0일 때 1초의 높이 (1920×1080 기준 px). 1박 높이는 곡 BPM에 따라 달라진다
        /// (1박 = PixelsPerSecond × 60 ÷ BPM, 150.61 BPM이면 약 99.6px). 인게임처럼 시간 기준으로 밀도를 보여준다.
        /// </summary>
        public const float PixelsPerSecond = 250f;

        /// <summary>지금 스냅의 선 간격이 이보다 좁으면(px) "선 간격이 좁습니다" 안내를 보여준다</summary>
        public const float MinSnapLineSpacingPixels = 6f;
        public const string DenseGridHint = "선 간격이 좁습니다 · Ctrl+휠로 넓히기";

        /// <summary>그리드 높이 배율 범위와 Ctrl+휠 한 칸의 변화량</summary>
        public const float MinGridHeight = 0.5f;
        public const float MaxGridHeight = 4f;
        public const float GridHeightStep = 0.25f;
        public const float DefaultGridHeight = 1f;

        /// <summary>화면 이름 (상단 바 왼쪽, 다른 화면과 같은 형식: 한글 + 하늘색 영문)</summary>
        public const string ScreenTitle = "에디터";
        public const string ScreenTitleEn = "EDITOR";

        /// <summary>상단 바 곡 정보 둘째 줄 레벨: {0} 레벨</summary>
        public const string LevelFormat = "Lv. {0}";

        /// <summary>타임라인 정보 뒤쪽 (현재 시간은 Bold 따로): {0} 곡 길이, {1} 마디 번호</summary>
        public const string TimeTotalFormat = "/ {0} · 마디 {1}";
        /// <summary>시간 글자 폭을 잡을 때 쓰는 가장 긴 마디 번호 (세 자리)</summary>
        public const int TimeLayoutMaxMeasure = 888;
        /// <summary>아래 재생 줄 배치 (px, 11/24): 왼쪽 슬라이더 시작 x, 슬라이더와 시간 글자 사이, 현재 시간과 뒤쪽 글자 사이, 오른쪽 끝 여백</summary>
        public const float TimelineSliderLeft = 98f;
        public const float TimelineSliderGap = 16f;
        public const float TimeTextGap = 4f;
        public const float TimeTextRightMargin = 24f;

        /// <summary>저장 상태 표시. Saved의 {0}에 저장 시각(SaveTimeFormat)이 들어간다</summary>
        public const string SaveStatusSaved = "저장됨 {0}";
        public const string SaveStatusFailed = "저장 실패";
        public const string SaveStatusUnsaved = "● 저장 안 됨";
        public const string SaveTimeFormat = "HH:mm";

        /// <summary>테스트 플레이를 시작할 수 없을 때 안내. 이 시간(초)만 보여주고 저장 상태 표시로 되돌린다</summary>
        public const string TestPlayNoNotesMessage = "노트가 없습니다 · 노트를 찍은 뒤 테스트 플레이하세요";
        public const string TestPlayNoNotesAfterMessage = "현재 위치 뒤에 노트가 없습니다";
        public const float StatusMessageSeconds = 3f;

        /// <summary>채보를 열 때 채보 BPM 구간이 곡 BPM 구간(SongData.TimingPoints)과 다르면 보여주는 경고 (자동으로 고치지 않는다)</summary>
        public const string BpmMismatchWarning = "채보 BPM 구간이 곡 BPM 구간과 다릅니다";

        /// <summary>오른쪽 패널 되돌리기 버튼 글자 (Btn_ResetBpm/Txt_ResetBpm)</summary>
        public const string ResetBpmButtonLabel = "곡 BPM 구간으로 되돌리기";

        /// <summary>에디터 재생: 재생 버튼 글자 (재생 중이 아니면 ▶, 재생 중이면 ❚❚)</summary>
        public const string PlayIcon = "▶";
        public const string PauseIcon = "❚❚";

        /// <summary>에디터 재생: 예약 재생까지 두는 지연 (초). 오디오 버퍼보다 길어야 시작이 늦지 않는다</summary>
        public const double PlaybackStartDelaySeconds = 0.1;

        /// <summary>메트로놈: 이 시간(초) 안에 올 박의 클릭을 미리 예약한다</summary>
        public const double MetronomeLookaheadSeconds = 0.25;

        /// <summary>에디터 키음: 이 시간(초) 안에 현재 위치 선에 닿을 노트의 키음을 미리 예약한다</summary>
        public const double KeySoundLookaheadSeconds = 0.25;

        /// <summary>에디터 키음 토글(Toggle_KeySound) 기본값</summary>
        public const bool KeySoundDefaultOn = true;

        /// <summary>메트로놈 클릭 소리 (코드로 만드는 사인파). 마디 첫 박은 더 높은 소리</summary>
        public const float MetronomeBeatFrequency = 1000f;
        public const float MetronomeMeasureFrequency = 1600f;
        public const float MetronomeClickSeconds = 0.03f;

        /// <summary>재생 중 현재 위치 선이 박마다 밝아지는 시간 (박의 비율, 0~1)</summary>
        public const float BeatFlashFraction = 0.15f;

        /// <summary>롱노트 최소 길이 (틱) = 1/4박. 이보다 짧은 롱노트는 만들 수 없다 (기획서 2-3)</summary>
        public const int MinLongNoteTicks = TicksPerBeat / 4;

        /// <summary>롱노트로 보는 최소 세로 드래그 거리 (px, 1920×1080 Canvas 기준). 실수로 조금 끌린 클릭이 롱노트가 되지 않게 한다 (11/24)</summary>
        public const float LongNoteDragMinPx = 12f;

        /// <summary>노트 배치 실패 안내 (StatusMessageSeconds 동안 상태 표시줄에 보여준다)</summary>
        public const string LongNoteTooShortMessage = "롱노트가 너무 짧습니다";
        public const string NoteOverlapMessage = "다른 노트와 겹칩니다";

        /// <summary>실행 취소 기록 최대 개수. 넘으면 가장 오래된 기록부터 버린다</summary>
        public const int MaxUndoCount = 200;

        /// <summary>실행 취소 · 다시 실행 기록 설명 (상태 표시줄에 "실행 취소: 숏노트 추가"처럼 보여 준다)</summary>
        public const string HistoryAddShortNote = "숏노트 추가";
        public const string HistoryRemoveShortNote = "숏노트 삭제";
        public const string HistoryAddLongNote = "롱노트 추가";
        public const string HistoryRemoveLongNote = "롱노트 삭제";

        /// <summary>실행 취소 · 다시 실행 결과 안내: {0} 기록 설명 (StatusMessageSeconds 동안 보여 준다)</summary>
        public const string UndoStatusFormat = "실행 취소: {0}";
        public const string RedoStatusFormat = "다시 실행: {0}";

        /// <summary>맨 아래 키 안내 줄 (KeyGuideBar, 11/19 그리드 아래 회색 글씨에서 옮김). 키 글자는 바인딩에서 읽고, 마우스·Esc는 고정 글자</summary>
        public const string GuidePlay = "재생";
        public const string GuidePause = "멈춤";
        public const string GuideMove = "이동";
        public const string GuidePlace = "놓기";
        public const string GuideRemove = "지우기";
        public const string GuideTools = "도구";
        public const string GuideUndo = "실행 취소";
        public const string GuideRedo = "다시 실행";
        public const string GuideSave = "저장";
        public const string GuideExit = "나가기";
        public const string KeyWheel = "휠";
        /// <summary>그리드 높이 키 칩의 휠 글자 (Ctrl + 휠 위/아래, 11/24)</summary>
        public const string KeyWheelUpDown = "휠 ▲▼";
        /// <summary>그리드 높이 키 칩: 글자 좌우 여백 (px, 한쪽), 칩 최소 폭, 칩 사이 "+" 칸 폭, 오른쪽 끝 (박스 왼쪽 기준 x)</summary>
        public const float ZoomKeyChipPadding = 7f;
        public const float ZoomKeyChipMinWidth = 28f;
        public const float ZoomKeyPlusWidth = 14f;
        public const float ZoomKeyRightX = 252f;
        public const string KeyClick = "클릭";
        public const string KeyRightClick = "우클릭";
        public const string KeyEsc = "Esc";
        public const string KeyEnter = "Enter";
        /// <summary>키 안내 줄에서 재생 항목 id (재생 중이면 "멈춤"으로 바꾼다)</summary>
        public const string GuidePlayId = "play";

        /// <summary>묶음 제목: {0} 굵은 한글, {1} 작은 회색 보조 글자, {2} 보조 글자 색 (UITheme.textMuted 16진수). 와이어프레임 「박자 스냅 SNAP」 형식</summary>
        public const string SectionLabelFormat = "{0} <size=72%><color=#{2}><cspace=0.12em>{1}</cspace></color></size>";
        /// <summary>왼쪽 패널 묶음 제목 (한글 / 작은 영문)</summary>
        public const string NotesTitle = "노트 수";
        public const string NotesTitleEn = "NOTES";
        public const string ToolsTitle = "도구";
        public const string ToolsTitleEn = "TOOLS";
        public const string SpeedTitle = "테스트 플레이 배속";
        public const string SpeedTitleEn = "SPEED";
        /// <summary>노트 수 카드 이름</summary>
        public const string NotesCardLabel = "노트";
        public const string LongNotesCardLabel = "롱노트";
        /// <summary>도구 이름</summary>
        public const string ToolNoteName = "노트";
        public const string ToolBpmSectionName = "BPM 구간";
        /// <summary>고른 도구 사용법 (Txt_ToolHint 한 줄, 11/24)</summary>
        public const string ToolNoteHint = "클릭: 놓기 · 끌기: 롱노트 · 우클릭: 지우기";
        public const string ToolBpmSectionHint = "가로선 왼쪽 클릭: 입력 · 구간선 우클릭: 지우기";

        /// <summary>오른쪽 패널 묶음 제목</summary>
        public const string SnapTitle = "박자 스냅";
        public const string SnapTitleEn = "SNAP";
        public const string ZoomTitle = "그리드 높이";
        public const string ZoomTitleEn = "ZOOM";
        public const string CurrentBpmTitle = "BPM";
        public const string CurrentBpmTitleEn = "현재 위치";
        public const string BpmSectionsTitle = "BPM 구간";
        /// <summary>BPM 구간 제목 옆 개수: {0} 구간 수</summary>
        public const string BpmSectionsCountFormat = "{0}개";
        /// <summary>그리드 높이 값: {0} 배율 (키 안내는 오른쪽 키 칩)</summary>
        public const string GridHeightFormat = "x{0}";

        /// <summary>스위치(메트로놈 · 키음) 손잡이와 바탕 끝 사이 여백 (px, 바탕 52×30 · 손잡이 24)</summary>
        public const float SwitchKnobInset = 3f;

        /// <summary>상단 버튼 글자 (아이콘 포함)</summary>
        public const string SaveButtonLabel = "저장";
        public const string AutoTestButtonLabel = "◎ 자동 테스트";
        public const string TestPlayButtonLabel = "▶ 테스트 플레이";
        public const string ExitButtonLabel = "나가기";

        /// <summary>BPM 구간 기록 설명</summary>
        public const string HistoryAddBpmSection = "BPM 구간 추가";
        public const string HistorySetBpmSection = "BPM 구간 수정";
        public const string HistoryRemoveBpmSection = "BPM 구간 삭제";
        public const string HistoryRemoveMergedBpmSection = "같은 BPM이 된 다음 구간 삭제";
        public const string HistoryResetBpm = "곡 BPM 구간으로 되돌리기";
        public const string HistoryTuneStartBpm = "곡 시작 BPM 변경 (F1)";

        /// <summary>BPM 구간 BPM 범위 (기획서 3-6, 소수 둘째 자리까지)</summary>
        public const float MinSectionBpm = 30f;
        public const float MaxSectionBpm = 400f;

        /// <summary>그리드 BPM 구간선 풀 크기 (한 화면에 보이는 구간 수보다 넉넉히)</summary>
        public const int BpmSectionLinePoolSize = 8;

        /// <summary>BPM 구간 입력 오류 문구 (Popup_BpmSection 안내 자리에 빨간 글씨)</summary>
        public const string BpmSectionSameAsPreviousMessage = "이전 BPM 구간과 같은 BPM을 입력할 수 없습니다.";
        public const string BpmSectionSameAsNextMessage = "다음 BPM 구간과 같은 BPM을 입력할 수 없습니다.";
        public const string BpmSectionOutOfRangeMessage = "30 ~ 400 사이의 숫자를 입력해 주세요.";
        public const string BpmSectionDuplicateMessage = "이 위치에는 이미 BPM 구간이 있습니다.";
        public const string BpmSectionCannotRemoveStartMessage = "곡 시작 BPM 구간은 지울 수 없습니다.";
        public const string BpmSectionOutOfSongMessage = "곡 범위 밖에는 BPM 구간을 둘 수 없습니다.";
        public const string BpmSectionNotFoundMessage = "그 위치에 BPM 구간이 없습니다.";

        /// <summary>BPM 입력 안내 (평소 회색)</summary>
        public const string BpmSectionInputHint = "30 ~ 400, 소수 둘째 자리까지";

        /// <summary>위치 문구: {0} 마디, {1} 박 (예: 마디 17 · 1박, 마디 25 · 3.5박)</summary>
        public const string BpmSectionPositionFormat = "마디 {0} · {1}박";

        /// <summary>짧은 위치 문구 (적용 범위·다음 구간): 마디 첫 박이면 "마디 17", 아니면 "마디 25 3박"</summary>
        public const string BpmSectionMeasureFormat = "마디 {0}";
        public const string BpmSectionMeasureBeatFormat = "마디 {0} {1}박";

        /// <summary>적용 범위: {0} 시작, {1} 다음 구간 위치</summary>
        public const string BpmSectionRangeFormat = "{0} ~ {1} (다음 구간 전까지)";
        public const string BpmSectionRangeToEndFormat = "{0} ~ 곡 끝";

        /// <summary>뒤 노트 경고: {0} 노트 수 (안내 박스 왼쪽 ! 표시와 함께, 11/19)</summary>
        public const string BpmSectionNotesWarningFormat = "이 뒤 노트 {0}개는 마디 · 박 위치 그대로, 시간이 바뀝니다.";

        /// <summary>BPM 구간 입력 창 글자 (11/19 라벤더 톤: 추가 / 수정 모드로 제목·버튼이 바뀐다)</summary>
        public const string BpmSectionPopupTitleAdd = "BPM 구간 추가";
        public const string BpmSectionPopupTitleEdit = "BPM 구간 수정";
        public const string BpmSectionPopupTitleEn = "BPM SECTION";
        public const string BpmSectionIcon = "♩";
        public const string BpmSectionConfirmAdd = "추가";
        public const string BpmSectionConfirmEdit = "수정";
        public const string BpmSectionCancel = "취소";
        public const string BpmSectionUnit = "BPM";
        /// <summary>BPM 입력칸 위 범위 안내</summary>
        public const string BpmSectionRangeHint = "30 ~ 400 · 소수 둘째 자리까지";
        /// <summary>안내 자리 평소 문구 (추가 / 수정)</summary>
        public const string BpmSectionNoticeAdd = "추가를 눌러야 구간이 생겨요. 취소하면 아무것도 생기지 않아요.";
        public const string BpmSectionNoticeEdit = "수정을 눌러야 바뀌어요. 취소하면 아무것도 바뀌지 않아요.";
        /// <summary>안내 박스 왼쪽 표시</summary>
        public const string BpmSectionNoticeMark = "!";
        /// <summary>이전 · 다음 구간 BPM: {0} 이전, {1} 다음 (값은 화면에서 호박색으로 감싼다). 없으면 NoneLabel</summary>
        public const string BpmSectionNeighborFormat = "이전 구간 {0}<space=18>다음 구간 {1}";
        /// <summary>위치 카드 왼쪽 이름</summary>
        public const string BpmSectionPositionLabel = "위치";
        /// <summary>입력칸 위 이름 (옆에 작은 회색 범위 안내 BpmSectionRangeHint)</summary>
        public const string BpmSectionInputLabel = "BPM";
        public const string BpmSectionNeighborNone = "없음";

        /// <summary>오른쪽 패널 현재 위치 BPM 오른쪽 다음 구간: {0} BPM</summary>
        public const string NextBpmFormat = "다음 {0}";

        /// <summary>BPM 구간 목록에서 곡 시작 줄 표시, 그리드 라벨 아래 줄 (곡 시작 구간)</summary>
        public const string BpmSectionStartLabel = "곡 시작";

        /// <summary>그리드 구간선 라벨: {0} BPM / 아래 줄 {0} 이전 BPM → {1} 이 구간 BPM</summary>
        public const string BpmSectionLabelFormat = "♩ {0} BPM";
        public const string BpmSectionChangeFormat = "{0} → {1}";

        /// <summary>BPM 구간 편집 결과 안내 (상태 표시줄)</summary>
        public const string BpmSectionAddedFormat = "BPM 구간 추가: {0} · {1}";
        public const string BpmSectionChangedFormat = "BPM 구간 수정: {0} · {1}";
        public const string BpmSectionRemovedFormat = "BPM 구간 삭제: {0}";
        public const string BpmResetDoneMessage = "곡 BPM 구간으로 되돌렸습니다";


        /// <summary>에디터 롱노트 몸통 폭 = 라인 폭 × 이 비율 (인게임 몸통 76px ÷ 라인 108px ≈ 0.70, 11/20)</summary>
        public const float EditorLongBodyWidthRatio = 0.70f;

        /// <summary>에디터 롱노트 꼬리 끝 막대 (에디터만): 몸통 폭 × 높이 6px, 모서리 3px, 끝 틱에 가운데</summary>
        public const float EditorLongTailBarHeightPx = 6f;
        public const float EditorLongTailBarRadiusPx = 3f;

        /// <summary>커서가 끝 틱 y에서 이만큼(그리드 로컬 px) 아래까지는 끝 틱 칸(다음 노트 자리)으로 본다 (끝 틱 선을 정확히 가리킨 것이 좌표 오차로 롱노트가 되지 않게)</summary>
        public const float LongEndCellTolerancePx = 0.5f;

        /// <summary>
        /// 커서가 올라간 노트 흰 테두리 Img_NoteHover: 노트 둘레 3px 바깥에 2px 선, 모서리 6px.
        /// 테두리 스프라이트 RoundedRect8Frame(선 2px · 모서리 8px)를 배율 1로 쓰므로 실제 모서리는 8px다 (모서리 6px 스프라이트가 없음).
        /// </summary>
        public const float NoteHoverPaddingPx = 3f;
        public const float NoteHoverBorderPx = 2f;
        public const float NoteHoverRadiusPx = 6f;

        /// <summary>
        /// 에디터 노트 스프라이트(ShortNote · ShortNote_Shine, 128 PPU)의 Image.pixelsPerUnitMultiplier.
        /// 1이면 9-slice 위아래 테두리가 노트 높이에서 차지하는 비율이 인게임과 같다:
        /// 인게임 10px ÷ 128 PPU ÷ (10 ÷ 1080) = 8.44px / 노트 23.76px = 0.355, 에디터 10px × 100 ÷ 128 = 7.81px / 노트 22px = 0.355.
        /// </summary>
        public const float NoteSpritePixelsPerUnitMultiplier = 1f;

        /// <summary>놓을 자리 미리 보기 점선(DashedRect12, 모서리 12px)의 pixelsPerUnitMultiplier. 2면 모서리 6px로 노트 높이 안에 들어간다</summary>
        public const float PlacePreviewDashPixelsPerUnitMultiplier = 2f;

        /// <summary>도구 패널 "테스트 플레이 배속" 칸(Txt_Speed): {0} 배속 (버튼으로만 바꾼다, 단축키 없음)</summary>
        public const string TestPlaySpeedFormat = "x{0:0.0}";

        /// <summary>왼쪽 패널 「테스트 후 결과 보기」 스위치 (Toggle_ShowTestResult) 라벨 · 설명 (Txt_ShowTestResultHint, 11/20)</summary>
        public const string ShowTestResultLabel = "테스트 후 결과 보기";
        public const string ShowTestResultHintOn = "켜짐: 끝나면 결과(연출 없이) → Enter로 돌아와요";
        public const string ShowTestResultHintOff = "꺼짐: 끝나면 바로 에디터로 돌아와요";
        /// <summary>「테스트 후 결과 보기」 처음 값 (저장값이 없을 때)</summary>
        public const bool ShowTestResultDefaultOn = true;

        /// <summary>박자 스냅 선택지 하나: 1박을 나누는 칸 수와 드롭다운 표시 이름</summary>
        public readonly struct SnapOption
        {
            public readonly int Division;
            public readonly string Label;

            public SnapOption(int division, string label)
            {
                Division = division;
                Label = label;
            }
        }
    }

    /// <summary>채보 파일 형식과 저장 위치 (기획서 2-2, 2-4)</summary>
    public static class Chart
    {
        /// <summary>지금 쓰는 채보 형식 버전. 이 값과 다른 파일은 읽지 않는다</summary>
        public const int CurrentVersion = 1;

        /// <summary>나만의 채보 폴더: persistentDataPath/MyCharts/{songId}/</summary>
        public const string CustomFolder = "MyCharts";

        /// <summary>
        /// 공식 채보 폴더 (Resources.Load 경로): Assets/Resources/Data/OfficialCharts/{songId}/{난이도}.json.
        /// 읽기와 저장(Unity 에디터 전용)이 같은 곳을 쓴다
        /// </summary>
        public const string OfficialResourcesFolder = "Data/OfficialCharts";

        /// <summary>프로젝트 안 Resources 폴더 이름 (Application.dataPath 아래). 공식 채보 저장 경로에 쓴다</summary>
        public const string ResourcesFolder = "Resources";

        /// <summary>공식 채보 작성자 (F1 패널의 공식 채보로 추가)</summary>
        public const string OfficialAuthor = "Kairos";

        /// <summary>공식 채보 난이도 이름 (공식 채보 파일 이름이기도 하다)</summary>
        public const string DifficultyEasy = "EASY";
        public const string DifficultyNormal = "NORMAL";
        public const string DifficultyHard = "HARD";

        /// <summary>공식 채보 난이도 (낮은 것부터). 공식 채보 파일 이름이기도 하다</summary>
        public static readonly string[] Difficulties = { DifficultyEasy, DifficultyNormal, DifficultyHard };

        public const string FileExtension = ".json";

        /// <summary>저장 중 임시 파일 확장자 ({chartId}.json.tmp)</summary>
        public const string TempExtension = ".tmp";

        /// <summary>읽지 못한 파일을 백업할 때 붙이는 확장자 ({chartId}.json.broken)</summary>
        public const string BrokenExtension = ".broken";

        /// <summary>백업 파일 이름이 이미 있을 때 뒤에 붙이는 시간 형식</summary>
        public const string BrokenBackupTimeFormat = "yyyyMMdd_HHmmss";

        /// <summary>새 나만의 채보 ID: my_yyyyMMdd_HHmmss_xxxx</summary>
        public const string CustomIdPrefix = "my_";
        public const string CustomIdDateFormat = "yyyyMMdd_HHmmss";
        public const int CustomIdRandomLength = 4;
        public const string CustomIdRandomChars = "abcdefghijklmnopqrstuvwxyz0123456789";

        /// <summary>같은 ID가 있을 때 다시 만드는 최대 횟수</summary>
        public const int CustomIdMaxAttempts = 100;

        /// <summary>
        /// beat → tick 변환에서 허용하는 반올림 오차 (틱). 넘으면 스냅 칸에서 벗어난 위치로 보고 경고한다.
        /// float 저장 오차(셋잇단 1/3박 등)는 이보다 훨씬 작다.
        /// </summary>
        public const float MaxTickRoundingError = 0.01f;
    }
}
