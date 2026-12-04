using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

/// <summary>
/// 흐린 배경 (기획서 3-3 ⑨ 곡 선택 배경). 여러 화면에서 쓸 수 있는 공용 컴포넌트로, 앞 RawImage에 붙인다.
/// - 입력은 Texture (Sprite의 texture, 나중에 BGA VideoPlayer의 RenderTexture도).
/// - 처리: 입력을 기준 해상도(1920×1080)의 1/4 RenderTexture로 줄이고(16:9가 아니면 가운데를 잘라 맞춤) →
///   블러 셰이더(Kairos/UIBlur)로 가로 1회·세로 1회를 BlurIterations번 반복 (마지막 세로 패스에서 채도·밝기 보정, SetColorGrade) →
///   결과 RenderTexture를 RawImage에 표시. 보정 값은 실행용 머티리얼 사본에 넣는다 (에셋 머티리얼은 그대로).
/// - 기본은 입력이 바뀔 때 한 번만 처리한다. updateEveryFrame을 켜면 LateUpdate에서 매 프레임 처리한다 (BGA용, 지금은 끔).
/// - RenderTexture는 처음 한 번 만들어(결과 2장 + 중간 1장) 계속 다시 쓰고, OnDestroy에서 해제한다.
/// - 입력이 바뀌면 결과 2장을 번갈아 쓰고 앞·뒤 RawImage 알파로 섞는다 (BackgroundFadeSeconds, 실제 시간). 처음과 instant는 페이드 없이 바로.
/// - 머티리얼(UIBlur.mat)은 직렬화 필드로 연결해 빌드에서 셰이더가 빠지지 않게 한다.
/// - 블러 세기: 기본은 머티리얼 _Radius와 GameConstants.SongSelect.BlurIterations. SetBlurRadiusPx로 화면마다 바꿀 수 있다 (팝업 뒤 화면 블러 6px).
/// - 화면 캡처처럼 같은 RenderTexture에 새 내용이 들어오는 입력은 ProcessNow로 매번 다시 처리한다 (위아래 뒤집기 선택, 페이드 없음).
/// - keepResultAcrossScenes를 켜면(인게임) 처리 결과 한 장을 씬을 넘어 남겨 두고, 다음 씬에서 같은 입력·같은 색 보정이면 다시 처리하지 않고 그대로 쓴다
///   (인게임 재시작은 씬을 다시 불러오지만 같은 곡이라 블러를 다시 하지 않는다). 다른 입력이 오면 남겨 둔 결과를 해제하고 새로 처리한다.
/// - 결과 RenderTexture는 전체 화면 전환 · 해상도 변경 때 내용이 날아갈 수 있다 (빌드). 결과가 만들어져 있지 않거나(IsCreated false)
///   처리한 때와 화면 크기 · fullScreenMode가 다르면(GetReprocessReason) 같은 입력이어도 다음 SetSource에서 다시 처리하고,
///   보이는 중이면 LateUpdate에서 그 프레임에 한 번 다시 처리한다 (처리하면 기록이 지금 화면으로 바뀌어 반복하지 않는다).
///   화면 캡처(ProcessNow) 결과는 입력도 같이 날아갔을 수 있어 다시 처리하지 않고 숨긴다.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class UIBlurBackground : MonoBehaviour
{
    private const string LogPrefix = "[UIBlurBackground]";

    /// <summary>화면 크기 · 창 모드 (처리한 때와 지금을 비교한다)</summary>
    public struct ScreenState
    {
        public int Width;
        public int Height;
        public FullScreenMode Mode;

        public ScreenState(int width, int height, FullScreenMode mode)
        {
            Width = width;
            Height = height;
            Mode = mode;
        }

        public bool Equals(ScreenState other) => Width == other.Width && Height == other.Height && Mode == other.Mode;

        public override string ToString() => $"{Width}×{Height} {Mode}";
    }

    /// <summary>다시 처리해야 하는 까닭</summary>
    public enum ReprocessReason
    {
        /// <summary>다시 처리하지 않아도 된다 (결과가 없거나 그대로 쓸 수 있다)</summary>
        None,
        /// <summary>결과 RenderTexture가 만들어져 있지 않다 (해제 · 장치 손실)</summary>
        TextureLost,
        /// <summary>처리한 뒤 화면 크기 · 창 모드가 바뀌었다 (IsCreated가 true여도 내용이 날아갔을 수 있다)</summary>
        ScreenChanged
    }

    /// <summary>
    /// 다시 처리할지 정한다 (순수 함수). 결과가 없으면 None, 결과가 만들어져 있지 않으면 TextureLost,
    /// 처리한 때와 화면 크기 · 창 모드가 다르면 ScreenChanged.
    /// </summary>
    /// <param name="hasResult">보여 줄 결과가 있다 (한 번이라도 처리했다)</param>
    /// <param name="resultCreated">결과 RenderTexture.IsCreated()</param>
    /// <param name="processedScreen">처리한 때의 화면</param>
    /// <param name="currentScreen">지금 화면</param>
    public static ReprocessReason GetReprocessReason(bool hasResult, bool resultCreated, ScreenState processedScreen, ScreenState currentScreen)
    {
        if (!hasResult) return ReprocessReason.None;
        if (!resultCreated) return ReprocessReason.TextureLost;
        if (!processedScreen.Equals(currentScreen)) return ReprocessReason.ScreenChanged;
        return ReprocessReason.None;
    }

    /// <summary>테스트용: 지금 화면 값을 덮어쓴다 (null이면 Screen 값). 에디터는 Screen.SetResolution이 적용되지 않아 화면 변화를 흉내 낼 때 쓴다</summary>
    public static ScreenState? ScreenOverride { get; set; }

    /// <summary>지금 화면 크기 · 창 모드</summary>
    public static ScreenState CurrentScreen => ScreenOverride ?? new ScreenState(Screen.width, Screen.height, Screen.fullScreenMode);

    /// <summary>화면 변화 로그용: 마지막으로 본 화면 · 프레임 (모든 인스턴스가 같이 쓴다, 한 프레임에 한 번만 본다)</summary>
    private static ScreenState watchedScreen;
    private static bool hasWatchedScreen;
    private static int watchedFrame = -1;
    private static int screenChangeLogCount;
    /// <summary>화면 변화 로그를 남길 최대 횟수 (부팅 순서 확인용, 로그가 넘치지 않게)</summary>
    private const int MaxScreenChangeLogs = 8;

    /// <summary>
    /// 부팅 순서 확인용 한 줄 로그 ([UIBlurBackground] 접두어, 프레임 · 실제 시각 · 지금 화면 포함). 설정 적용 코드 등 다른 곳에서도 부른다.
    /// </summary>
    public static void LogTimeline(string what, Object context = null)
    {
        Debug.Log($"{LogPrefix} {what} (프레임 {Time.frameCount}, {Time.realtimeSinceStartup:0.000}s, 화면 {CurrentScreen})", context);
    }

    /// <summary>블러 기준 해상도 (1920×1080). 결과 크기 = 이 값 ÷ BlurDownsample</summary>
    private const int ReferenceWidth = 1920;
    private const int ReferenceHeight = 1080;

    private const int HorizontalPass = 0;
    private const int VerticalPass = 1;
    /// <summary>세로 + 색 보정(채도·밝기). 마지막 반복의 세로 패스 대신 한 번 쓴다</summary>
    private const int VerticalGradePass = 2;

    private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
    private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");

    /// <summary>
    /// 셰이더 9탭 커널(가중치 0.227 · 0.316@1.385 · 0.070@3.231)의 표준편차 (텍셀, _Radius 1 기준).
    /// 분산 = 2 × (0.3162 × 1.3846² + 0.0703 × 3.2308²) ≈ 2.68
    /// </summary>
    public const float KernelSigmaTexels = 1.637f;

    [Tooltip("블러 머티리얼 (Assets/Materials/UIBlur.mat, 셰이더 Kairos/UIBlur)")]
    [SerializeField] private Material blurMaterial;

    [Tooltip("크로스페이드할 때 이전 배경을 보여 줄 뒤 RawImage (앞 RawImage 아래 형제)")]
    [SerializeField] private RawImage backImage;

    [Tooltip("켜면 LateUpdate에서 매 프레임 다시 처리한다 (BGA 영상용). 지금은 끔")]
    [SerializeField] private bool updateEveryFrame;

    [Tooltip("켜면 처리 결과를 씬을 넘어 남겨 두고 같은 입력이면 다시 처리하지 않는다 (인게임 재시작용). 크로스페이드는 하지 않는다")]
    [SerializeField] private bool keepResultAcrossScenes;

    /// <summary>씬을 넘어 남겨 둔 결과 (keepResultAcrossScenes 전용, 한 장)</summary>
    private static RenderTexture keptResult;
    private static Texture keptSource;
    private static Vector2 keptGrade;
    private static ScreenState keptScreen;
    private static int keptFrame = -1;

    private RawImage frontImage;

    /// <summary>색 보정 값을 넣을 실행용 머티리얼 사본 (에셋 머티리얼은 고치지 않는다)</summary>
    private Material runtimeMaterial;
    private float saturation = 1f;
    private float brightness = 1f;

    /// <summary>셰이더 _Radius 덮어쓰기 (음수면 머티리얼 값 그대로)</summary>
    private float radiusOverride = -1f;

    /// <summary>반복 횟수 덮어쓰기 (0 이하면 GameConstants.SongSelect.BlurIterations)</summary>
    private int iterationsOverride;

    /// <summary>다음 처리에서 입력을 위아래로 뒤집는다 (화면 캡처가 뒤집혀 오는 그래픽 API용)</summary>
    private bool flipSourceY;
    private readonly RenderTexture[] results = new RenderTexture[2];
    /// <summary>결과마다 처리한 때의 화면 · 프레임</summary>
    private readonly ScreenState[] resultScreens = new ScreenState[2];
    private readonly int[] resultFrames = { -1, -1 };
    private RenderTexture temp;
    private int frontIndex = -1;

    /// <summary>지금 앞 결과가 화면 캡처(ProcessNow)면 true (입력도 날아갔을 수 있어 다시 처리하지 않는다)</summary>
    private bool frontFromCapture;

    private Texture source;
    private float fadeElapsed;
    private bool isFading;

    /// <summary>지금 입력 (없으면 null)</summary>
    public Texture Source => source;

    /// <summary>블러 처리를 한 횟수 (같은 입력이면 늘지 않는다, 확인용)</summary>
    public int ProcessCount { get; private set; }

    /// <summary>지금까지 만든 RenderTexture 수 (다시 쓰면 늘지 않는다, 확인용)</summary>
    public int CreatedTextureCount { get; private set; }

    /// <summary>마지막 처리에 걸린 CPU 시간 (ms, GPU 명령을 넣는 데 걸린 시간)</summary>
    public double LastProcessMilliseconds { get; private set; }

    /// <summary>결과가 날아가 같은 입력을 다시 처리한 횟수 (확인용)</summary>
    public int ReprocessCount { get; private set; }

    /// <summary>마지막으로 다시 처리한 까닭 (확인용)</summary>
    public ReprocessReason LastReprocessReason { get; private set; }

    /// <summary>앞에 보이는 결과 RenderTexture (없으면 null, 확인용 · 테스트에서 내용 손실을 흉내 낼 때 쓴다)</summary>
    public RenderTexture FrontResult => keepResultAcrossScenes ? (frontIndex >= 0 ? keptResult : null) : (frontIndex >= 0 ? results[frontIndex] : null);

    /// <summary>앞 결과를 처리한 프레임 (없으면 −1, 확인용)</summary>
    public int FrontProcessFrame => frontIndex < 0 ? -1 : keepResultAcrossScenes ? keptFrame : resultFrames[frontIndex];

    /// <summary>앞 결과를 처리한 때의 화면 (확인용)</summary>
    public ScreenState FrontProcessScreen => frontIndex < 0 ? default : keepResultAcrossScenes ? keptScreen : resultScreens[frontIndex];

    /// <summary>지금 앞 결과를 다시 처리해야 하는 까닭 (입력이 없으면 None)</summary>
    public ReprocessReason PendingReprocessReason
    {
        get
        {
            RenderTexture front = FrontResult;
            bool hasResult = source != null && frontIndex >= 0;
            return GetReprocessReason(hasResult, front != null && front.IsCreated(), FrontProcessScreen, CurrentScreen);
        }
    }

    /// <summary>로그용 상태 한 줄: 결과 RT IsCreated · 처리 프레임 · 처리 때 화면 → 지금 화면</summary>
    public string DescribeState()
    {
        RenderTexture front = FrontResult;
        if (source == null || front == null) return "결과 없음";
        ScreenState now = CurrentScreen;
        ScreenState then = FrontProcessScreen;
        string screen = then.Equals(now) ? $"화면 {now} 그대로" : $"화면 {then} → {now}";
        return $"RT IsCreated {front.IsCreated()}, 처리 프레임 {FrontProcessFrame}(지금 {Time.frameCount}), {screen}";
    }

    /// <summary>크로스페이드 중이면 true</summary>
    public bool IsFading => isFading;

    /// <summary>앞 RawImage (이 오브젝트)</summary>
    public RawImage FrontImage => GetFrontImage();

    /// <summary>뒤 RawImage</summary>
    public RawImage BackImage => backImage;

    /// <summary>결과 RenderTexture 크기 (확인용)</summary>
    public Vector2Int ResultSize => new Vector2Int(ReferenceWidth / Downsample, ReferenceHeight / Downsample);

    private static int Downsample => Mathf.Max(1, GameConstants.SongSelect.BlurDownsample);

    private void Awake()
    {
        GetFrontImage();
    }

    /// <summary>
    /// 색 보정 값 (채도 1 = 원래, 밝기 1 = 원래). 다음 처리부터 쓴다 (이미 처리한 결과는 그대로). 메뉴 화면은 UITheme 값을 넘긴다.
    /// </summary>
    public void SetColorGrade(float newSaturation, float newBrightness)
    {
        saturation = newSaturation;
        brightness = newBrightness;
    }

    /// <summary>지금 색 보정 값 (확인용)</summary>
    public Vector2 ColorGrade => new Vector2(saturation, brightness);

    /// <summary>
    /// 블러 세기를 기준 해상도(1920×1080) px 표준편차로 정한다. 다음 처리부터 쓴다.
    /// </summary>
    /// <param name="sigmaPx">흐림 정도 (px, 가우시안 표준편차)</param>
    /// <param name="iterations">가로·세로 반복 횟수 (1 이상)</param>
    public void SetBlurRadiusPx(float sigmaPx, int iterations)
    {
        iterationsOverride = Mathf.Max(1, iterations);
        radiusOverride = ShaderRadiusFor(sigmaPx, Downsample, iterationsOverride);
    }

    /// <summary>지금 셰이더 _Radius (덮어쓰지 않았으면 -1, 확인용)</summary>
    public float RadiusOverride => radiusOverride;

    /// <summary>지금 반복 횟수 (확인용)</summary>
    public int Iterations => iterationsOverride > 0 ? iterationsOverride : Mathf.Max(1, GameConstants.SongSelect.BlurIterations);

    /// <summary>
    /// 기준 해상도 px 표준편차 → 셰이더 _Radius (순수 함수).
    /// 줄인 텍스처 1텍셀 = downsample px, 반복 n번이면 표준편차가 √n배가 된다: sigmaPx = KernelSigmaTexels × radius × downsample × √n
    /// </summary>
    public static float ShaderRadiusFor(float sigmaPx, int downsample, int iterations)
    {
        float divisor = KernelSigmaTexels * Mathf.Max(1, downsample) * Mathf.Sqrt(Mathf.Max(1, iterations));
        return Mathf.Max(0f, sigmaPx) / divisor;
    }

    /// <summary>
    /// 같은 텍스처라도 지금 내용으로 다시 처리해 바로 보인다 (화면 캡처용, 페이드·씬 넘김 결과 없음).
    /// </summary>
    /// <param name="flipY">입력을 위아래로 뒤집어 읽는다 (ScreenCapture 결과가 뒤집혀 오는 그래픽 API)</param>
    public void ProcessNow(Texture texture, bool flipY)
    {
        source = texture;
        if (texture == null)
        {
            RawImage empty = GetFrontImage();
            empty.texture = null;
            empty.color = Color.clear;
            HideBack();
            isFading = false;
            return;
        }

        flipSourceY = flipY;
        Process(texture, 0);
        flipSourceY = false;
        ShowFront(0, 1f);
        frontFromCapture = true;
        HideBack();
        isFading = false;
    }

    /// <summary>결과를 숨긴다 (텍스처는 남겨 두고 다음 ProcessNow에서 다시 쓴다)</summary>
    public void HideResult()
    {
        RawImage front = GetFrontImage();
        front.color = Color.clear;
        HideBack();
        isFading = false;
    }

    /// <summary>Sprite 입력 (sprite.texture를 쓴다. Sprite Mode Single 기준)</summary>
    public void SetSource(Sprite sprite, bool instant)
    {
        SetSource(sprite != null ? sprite.texture : null, instant);
    }

    /// <summary>
    /// 배경 입력을 바꾼다. 같은 입력이면 다시 처리하지 않는다.
    /// 단, 같은 입력이어도 결과가 날아갔으면(PendingReprocessReason) 그 자리에 다시 처리해 바로 보인다 (페이드 없음).
    /// </summary>
    /// <param name="instant">true면 페이드 없이 바로 보인다 (화면에 처음 들어올 때)</param>
    public void SetSource(Texture texture, bool instant)
    {
        if (texture == source && texture == null) return;
        if (texture == source && frontIndex >= 0 && !frontFromCapture)
        {
            ReprocessReason reason = PendingReprocessReason;
            if (reason != ReprocessReason.None) Reprocess(reason);
            return;
        }
        source = texture;
        frontFromCapture = false;
        RawImage front = GetFrontImage();

        if (texture == null)
        {
            // 입력이 없으면 아래 바탕색이 보이게 투명하게 둔다
            front.texture = null;
            front.color = Color.clear;
            HideBack();
            isFading = false;
            return;
        }

        if (keepResultAcrossScenes)
        {
            ShowKept(texture);
            return;
        }

        bool first = frontIndex < 0;
        int target = first ? 0 : 1 - frontIndex;
        Process(texture, target);

        if (first || instant || backImage == null)
        {
            ShowFront(target, 1f);
            HideBack();
            isFading = false;
            return;
        }

        // 이전 결과를 뒤에 두고, 새 결과를 앞에서 0 → 1로 섞는다
        backImage.texture = results[frontIndex];
        backImage.color = Color.white;
        backImage.enabled = true;
        ShowFront(target, 0f);
        fadeElapsed = 0f;
        isFading = true;
    }

    /// <summary>
    /// 남겨 둔 결과가 같은 입력·같은 색 보정이면 그대로 보이고, 아니면 새로 처리해 그 결과를 남겨 둔다 (앞 결과는 해제).
    /// </summary>
    private void ShowKept(Texture texture)
    {
        Vector2 grade = new Vector2(saturation, brightness);
        bool sameInput = keptResult != null && keptSource == texture && keptGrade == grade;
        ReprocessReason reason = sameInput ? GetReprocessReason(true, keptResult.IsCreated(), keptScreen, CurrentScreen) : ReprocessReason.None;
        if (!sameInput || reason != ReprocessReason.None)
        {
            Process(texture, 0);
            Release(ref keptResult);
            keptResult = results[0];
            results[0] = null;
            keptSource = texture;
            keptGrade = grade;
            keptScreen = resultScreens[0];
            keptFrame = resultFrames[0];
            if (reason != ReprocessReason.None)
            {
                ReprocessCount++;
                LastReprocessReason = reason;
                Debug.Log($"{LogPrefix} {name}: 씬을 넘어 남겨 둔 결과가 날아가 다시 처리 ({reason}, {LastProcessMilliseconds:0.00}ms)", this);
            }
        }
        else
        {
            ReusedCount++;
        }

        frontIndex = 0;
        RawImage front = GetFrontImage();
        front.texture = keptResult;
        front.color = Color.white;
        front.enabled = true;
        HideBack();
        isFading = false;
    }

    /// <summary>씬을 넘어 남겨 둔 결과를 다시 쓴 횟수 (확인용)</summary>
    public int ReusedCount { get; private set; }

    /// <summary>씬을 넘어 남겨 둔 결과의 입력 (확인용)</summary>
    public static Texture KeptSource => keptSource;

    /// <summary>
    /// 결과가 날아갔으면 지금 입력을 같은 자리에 다시 처리해 바로 보인다 (페이드 없음). 화면 캡처 결과는 다시 처리하지 않는다.
    /// </summary>
    /// <returns>다시 처리했으면 true</returns>
    public bool ReprocessIfNeeded()
    {
        if (frontFromCapture) return false;
        ReprocessReason reason = PendingReprocessReason;
        if (reason == ReprocessReason.None) return false;
        Reprocess(reason);
        return true;
    }

    /// <summary>
    /// 날아갔는지와 상관없이 지금 입력을 같은 자리에 다시 처리해 바로 보인다 (곡 로딩 Open처럼 처리 비용이 작고 꼭 맞아야 하는 곳).
    /// 입력이 없거나 화면 캡처 결과면 아무것도 하지 않는다.
    /// </summary>
    public void ProcessAgain()
    {
        if (source == null || frontIndex < 0 || frontFromCapture) return;
        if (keepResultAcrossScenes)
        {
            ShowKept(source);
            return;
        }
        Process(source, frontIndex);
        ShowFront(frontIndex, 1f);
        HideBack();
        isFading = false;
    }

    /// <summary>같은 입력을 같은 자리에 다시 처리한다 (까닭을 남기고 한 줄 로그)</summary>
    private void Reprocess(ReprocessReason reason)
    {
        if (source == null || frontIndex < 0) return;
        string before = DescribeState();
        if (keepResultAcrossScenes)
        {
            ShowKept(source);
            return;
        }
        Process(source, frontIndex);
        ShowFront(frontIndex, 1f);
        HideBack();
        isFading = false;
        ReprocessCount++;
        LastReprocessReason = reason;
        Debug.Log($"{LogPrefix} {name}: 결과가 날아가 다시 처리 ({reason}, {before}, {LastProcessMilliseconds:0.00}ms)", this);
    }

    /// <summary>플레이 시작 때 화면 변화 로그 상태를 지운다 (도메인 리로드를 끈 에디터 대비)</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        hasWatchedScreen = false;
        watchedFrame = -1;
        screenChangeLogCount = 0;
    }

    /// <summary>화면 크기 · 창 모드가 바뀌면 한 줄 로그 (모든 인스턴스 중 한 프레임에 한 번, 최대 MaxScreenChangeLogs줄)</summary>
    private static void WatchScreen()
    {
        if (watchedFrame == Time.frameCount) return;
        watchedFrame = Time.frameCount;
        ScreenState now = CurrentScreen;
        if (!hasWatchedScreen)
        {
            hasWatchedScreen = true;
            watchedScreen = now;
            LogTimeline("화면 보기 시작");
            return;
        }
        if (now.Equals(watchedScreen)) return;
        if (screenChangeLogCount < MaxScreenChangeLogs)
        {
            screenChangeLogCount++;
            LogTimeline($"화면 바뀜 {watchedScreen} → {now}");
        }
        watchedScreen = now;
    }

    /// <summary>앞 결과가 화면에 보이는 중이면 true (RawImage 켜짐 · 알파 > 0 · 오브젝트와 루트 Canvas 켜짐)</summary>
    private bool IsVisible()
    {
        RawImage front = GetFrontImage();
        if (!front.isActiveAndEnabled || front.color.a <= 0f) return false;
        Canvas canvas = front.canvas;
        return canvas != null && canvas.isActiveAndEnabled && canvas.rootCanvas.isActiveAndEnabled;
    }

    /// <summary>보이는 결과가 날아갔으면 그 프레임에 한 번 다시 처리한다 (화면 캡처 결과는 숨긴다)</summary>
    private void CheckVisibleResult()
    {
        if (source == null || frontIndex < 0) return;
        ReprocessReason reason = PendingReprocessReason;
        if (reason == ReprocessReason.None || !IsVisible()) return;
        if (frontFromCapture)
        {
            Debug.Log($"{LogPrefix} {name}: 화면 캡처 결과가 날아가 숨김 ({reason}, {DescribeState()})", this);
            HideResult();
            return;
        }
        Reprocess(reason);
    }

    private void LateUpdate()
    {
        WatchScreen();
        if (updateEveryFrame && source != null && frontIndex >= 0) Process(source, frontIndex);
        else CheckVisibleResult();
        if (!isFading) return;

        float duration = Mathf.Max(0.0001f, GameConstants.SongSelect.BackgroundFadeSeconds);
        fadeElapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(fadeElapsed / duration);
        SetAlpha(GetFrontImage(), t);
        if (t < 1f) return;

        isFading = false;
        HideBack();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < results.Length; i++) Release(ref results[i]);
        Release(ref temp);
        if (runtimeMaterial != null)
        {
            if (Application.isPlaying) Destroy(runtimeMaterial);
            else DestroyImmediate(runtimeMaterial);
            runtimeMaterial = null;
        }
    }

    /// <summary>
    /// 입력을 results[index]에 줄여 그리고 블러한다. 머티리얼이 없으면 줄이기만 한다.
    /// </summary>
    private void Process(Texture texture, int index)
    {
        EnsureTextures();
        Stopwatch watch = Stopwatch.StartNew();

        RenderTexture target = results[index];
        float sourceAspect = texture.height > 0 ? (float)texture.width / texture.height : GameConstants.SongSelect.BlurAspect;
        GetCrop(sourceAspect, GameConstants.SongSelect.BlurAspect, out Vector2 scale, out Vector2 offset);
        if (flipSourceY) FlipY(ref scale, ref offset);
        Graphics.Blit(texture, target, scale, offset);

        Material material = GetRuntimeMaterial();
        if (material != null)
        {
            material.SetFloat(SaturationId, saturation);
            material.SetFloat(BrightnessId, brightness);
            material.SetFloat(RadiusId, radiusOverride >= 0f ? radiusOverride : blurMaterial.GetFloat(RadiusId));
            int iterations = Iterations;
            for (int i = 0; i < iterations; i++)
            {
                bool last = i == iterations - 1;
                Graphics.Blit(target, temp, material, HorizontalPass);
                Graphics.Blit(temp, target, material, last ? VerticalGradePass : VerticalPass);
            }
        }
        else if (ProcessCount == 0)
        {
            Debug.LogWarning($"{LogPrefix} blurMaterial이 연결되지 않아 흐리게 하지 않습니다.", this);
        }

        watch.Stop();
        LastProcessMilliseconds = watch.Elapsed.TotalMilliseconds;
        resultScreens[index] = CurrentScreen;
        resultFrames[index] = Time.frameCount;
        if (ProcessCount == 0) LogTimeline($"{name} 첫 처리 ({LastProcessMilliseconds:0.00}ms)", this);
        ProcessCount++;
    }

    /// <summary>에셋 머티리얼의 실행용 사본 (처음 한 번 만든다). 에셋이 없으면 null</summary>
    private Material GetRuntimeMaterial()
    {
        if (runtimeMaterial == null && blurMaterial != null)
            runtimeMaterial = new Material(blurMaterial) { name = $"{blurMaterial.name} (Runtime)", hideFlags = HideFlags.DontSave };
        return runtimeMaterial;
    }

    /// <summary>
    /// 입력 비율을 결과 비율(16:9)에 맞추는 UV 배율·시작점 (가운데를 잘라낸다, 순수 함수).
    /// </summary>
    public static void GetCrop(float sourceAspect, float targetAspect, out Vector2 scale, out Vector2 offset)
    {
        scale = Vector2.one;
        offset = Vector2.zero;
        if (sourceAspect <= 0f || targetAspect <= 0f) return;

        if (sourceAspect > targetAspect)
        {
            scale.x = targetAspect / sourceAspect;
            offset.x = (1f - scale.x) * 0.5f;
        }
        else if (sourceAspect < targetAspect)
        {
            scale.y = sourceAspect / targetAspect;
            offset.y = (1f - scale.y) * 0.5f;
        }
    }

    /// <summary>UV 배율·시작점을 위아래로 뒤집는다 (순수 함수): v → 1 - v</summary>
    public static void FlipY(ref Vector2 scale, ref Vector2 offset)
    {
        offset.y += scale.y;
        scale.y = -scale.y;
    }

    /// <summary>결과 2장 + 중간 1장을 처음 한 번만 만든다. 해제 · 장치 손실로 만들어져 있지 않으면(IsCreated false) 다시 만든다</summary>
    private void EnsureTextures()
    {
        Vector2Int size = ResultSize;
        for (int i = 0; i < results.Length; i++)
        {
            if (results[i] == null) results[i] = Create($"BlurResult{i}", size);
            else if (!results[i].IsCreated()) results[i].Create();
        }
        if (temp == null) temp = Create("BlurTemp", size);
        else if (!temp.IsCreated()) temp.Create();
    }

    private RenderTexture Create(string label, Vector2Int size)
    {
        RenderTexture texture = new RenderTexture(size.x, size.y, 0, RenderTextureFormat.ARGB32)
        {
            name = $"{name}_{label}",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = false
        };
        texture.Create();
        CreatedTextureCount++;
        return texture;
    }

    private static void Release(ref RenderTexture texture)
    {
        if (texture == null) return;
        texture.Release();
        if (Application.isPlaying) Destroy(texture);
        else DestroyImmediate(texture);
        texture = null;
    }

    private RawImage GetFrontImage()
    {
        if (frontImage == null) frontImage = GetComponent<RawImage>();
        return frontImage;
    }

    private void ShowFront(int index, float alpha)
    {
        frontIndex = index;
        RawImage front = GetFrontImage();
        front.texture = results[index];
        front.color = new Color(1f, 1f, 1f, alpha);
        front.enabled = true;
    }

    private void HideBack()
    {
        if (backImage == null) return;
        SetAlpha(backImage, 0f);
        backImage.enabled = false;
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
