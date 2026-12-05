using UnityEngine;

/// <summary>
/// 노래·효과음 재생 전역 매니저. Managers_DontDestroy 프리팹의 "SoundManager" 오브젝트에 붙이고, Bootstrapper가 Init()을 호출한다.
/// - 노래는 PlayScheduled로 DSP 시각에 맞춰 시작하고, 곡 시간(SongTime)은 MusicClock이 dspTime 기준으로 계산한다.
/// - 판정·노트 위치는 SongTime을 쓴다. AudioSource.time은 기준으로 쓰지 않는다 (기획서: 판정 기준은 DSP 시간).
/// - 다른 스크립트보다 먼저 Update해 그 프레임의 SongTime을 맞춰 둔다.
/// - 음량: 노래·BGM = 메인 × 음악, 키음·효과음(예약 효과음 포함) = 메인 × 효과음 (ApplyVolumes). 설정 창이 MasterVolume·MusicVolume·SfxVolume을 바꾼다.
///   노래에는 페이드 계수(MusicFadeMultiplier, 기본 1)를 한 번 더 곱한다. 암전 로딩(Canvas_FadeLoading)이 열기 동안만 1 → 0으로 줄이고,
///   설정 음량(저장값)은 건드리지 않는다. 노래를 멈추거나(StopMusic) 새로 재생하면(PlayMusicScheduled) 계수는 1로 돌아간다.
///   앞으로 추가하는 BGM·효과음도 따로 AudioSource를 두지 말고 이 매니저를 거쳐 재생해야 음량이 적용된다.
/// - 오프셋 측정(12/5): 측정 팝업이 열린 동안 MeasureMusicMultiplier(기본 1)를 0으로 두어 노래 · 미리 듣기 · BGM 소리만 끈다 (재생 위치 유지).
///   박 소리는 ScheduleSfx로 예약하고, 취소는 CancelScheduledSfx(clip)로 그 클립만 한다. 박 · 입력 비교는 DspTimeAtRealtime(DspClock, 곡 시계와 따로)으로 한다.
/// - UI 효과음(11/29): 이동(PlayUiMove)·클릭(PlayUiClick). Init에서 Resources로 미리 불러오고(GameConstants.Sound 경로) PlaySfx를 거친다.
///   같은 UI 효과음이 GameConstants.Sound.UiSfxMinInterval(unscaled) 안에 다시 오면 무시한다. 매니저가 DontDestroy라 씬이 바뀌어도 끊기지 않는다.
///   일시정지(PlayPause) · 결과 랭크 도장(PlayRankBadge) · 곡 끝 FC/AP 연출(PlayClear) · 곡 선택 시작(PlaySongSelectStart) · 다시 하기(PlayRetry, 같은 되감기 소리)도 같이 미리 불러온다 (간격 제한 없음, 부르는 쪽이 한 번만 부른다).
///   한 동작 한 소리: 시작 · 다시 하기 소리를 낸 프레임에는 UI 클릭 소리(PlayUiClick)를 내지 않는다 (확인 팝업 「확인」 버튼 클릭 등).
/// - 곡 미리 듣기(곡 선택, 11/25)는 노래와 따로 미리 듣기 전용 AudioSource(previewSource)를 쓴다 (PlayPreview · StopPreview, 시간표 SongPreviewSequencer).
///   곡 시간(SongTime)·DSP 예약과 상관없고 시간은 unscaledDeltaTime으로 잰다. 음량 = 메인 × 음악 × 페이드 × GameConstants.SongPreview.Volume.
/// - 재생 배율(PlaybackRate, 기본 1.0): 에디터 테스트를 빠르게 돌릴 때만 바꾼다 (SetPlaybackRateForTests, Unity 에디터 전용).
///   노래 pitch, 곡 시간(MusicClock), 곡 시간 ↔ DSP 시각, 입력 시각 → 곡 시간이 모두 같은 배율을 따른다. 키음·효과음 pitch는 바꾸지 않는다.
///   게임 코드·설정 창에서는 바꾸지 않는다. 1.0이면 배율이 없던 때와 동작·숫자가 같다.
/// - BGM (11/30, 타이틀 · 결과): 노래 · 미리 듣기와 따로 BGM 전용 AudioSource 두 개(bgmSources)를 쓴다 (PlayBgm · StopBgm, 시간표 BgmSequencer).
///   곡 끝 GameConstants.Bgm.LoopCrossfadeSeconds 전에 다른 소스로 처음부터 재생해 등전력으로 섞어 반복한다 (끝 페이드아웃 때문에 조용해지지 않게).
///   음량 = 메인 × 음악 × GameConstants.Bgm.Volume × BGM 페이드 × 크로스페이드 계수 (ApplyVolumes에 포함, 설정 창 음악 음량이 바로 반영).
///   MusicFadeMultiplier는 곱하지 않는다: 암전 로딩은 인게임 → 결과 · 재시작에만 쓰이고, 타이틀 · 결과를 떠날 때는 씬 OnExit의 StopBgm(FadeOut)으로 줄인다.
///   시간은 unscaled이고 곡 시간(SongTime) · DSP 예약 · 재생 배율과 상관없다. 위치는 timeSamples / frequency로 잰다. Init에서 두 곡을 미리 불러오고 StopBgm(0)한다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class SoundManager : MonoSingleton<SoundManager>, IGameModule
{
    [Header("AudioSource")]
    [Tooltip("노래용 (playOnAwake·loop 끔)")]
    [SerializeField] private AudioSource musicSource;
    [Tooltip("곡 미리 듣기용 (곡 선택). 노래와 따로 쓴다 (playOnAwake·loop 끔)")]
    [SerializeField] private AudioSource previewSource;
    [Tooltip("효과음용. 돌아가며 쓴다")]
    [SerializeField] private AudioSource[] sfxSources;
    [Tooltip("DSP 시각에 예약하는 효과음용 (메트로놈 등). 소스 하나에 예약 하나씩, 돌아가며 쓴다")]
    [SerializeField] private AudioSource[] scheduledSfxSources;
    [Tooltip("BGM용 두 개 (타이틀 · 결과). 반복할 때 번갈아 쓰며 크로스페이드한다 (playOnAwake·loop 끔, 2D)")]
    [SerializeField] private AudioSource[] bgmSources;

    [Header("음량 (0~1)")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

    private readonly MusicClock clock = new MusicClock();

    /// <summary>DSP ↔ realtime 변환 (곡 시계와 따로, 늘 실제 시간). 오프셋 측정이 박 시각과 입력 시각을 비교할 때 쓴다</summary>
    private readonly DspClock dspClock = new DspClock();

    private AudioClip uiMoveClip;
    private AudioClip uiClickClip;
    private float lastUiMoveTime = float.NegativeInfinity;
    private float lastUiClickTime = float.NegativeInfinity;
    private float lastUiSliderTime = float.NegativeInfinity;
    private AudioClip pauseClip;
    private AudioClip rankBadgeClip;
    private AudioClip clearAllPerfectClip;
    private AudioClip clearFullComboClip;
    private AudioClip songSelectStartClip;

    /// <summary>곡 선택 시작 소리를 낸 횟수 (확인용)</summary>
    public int SongSelectStartPlayCount { get; private set; }

    /// <summary>다시 하기 소리를 낸 횟수 · 마지막으로 낸 프레임 (확인용)</summary>
    public int RetryPlayCount { get; private set; }
    public int LastRetryPlayFrame { get; private set; } = -1;

    /// <summary>시작 · 다시 하기 소리 때문에 내지 않은 UI 클릭 소리 수 (확인용)</summary>
    public int UiClickSuppressedCount { get; private set; }

    /// <summary>시작 · 다시 하기(되감기) 소리를 낸 마지막 프레임. 이 프레임에는 UI 클릭 소리를 내지 않는다</summary>
    private int startCueFrame = -1;

    /// <summary>마지막으로 되감기 소리를 낸 효과음 AudioSource (확인용: 씬이 바뀌어도 끊기지 않는지)</summary>
    private AudioSource startCueSource;

    /// <summary>마지막 되감기 소리를 낸 소스가 아직 소리를 내는 중이면 true (확인용)</summary>
    public bool IsStartCuePlaying => startCueSource != null && startCueSource.isPlaying;

    /// <summary>미리 불러온 곡 선택 시작 소리 (확인용)</summary>
    public AudioClip SongSelectStartClip => songSelectStartClip;

    /// <summary>곡 끝 FC/AP 연출 소리를 낸 횟수 · 마지막으로 낸 종류 (확인용)</summary>
    public int ClearPlayCount { get; private set; }
    public ClearType LastClearSfxType { get; private set; } = ClearType.None;

    /// <summary>미리 불러온 곡 끝 연출 소리 (확인용)</summary>
    public AudioClip ClearAllPerfectClip => clearAllPerfectClip;
    public AudioClip ClearFullComboClip => clearFullComboClip;

    /// <summary>일시정지 소리를 낸 횟수 · 마지막으로 낸 프레임 (확인용)</summary>
    public int PausePlayCount { get; private set; }
    public int LastPausePlayFrame { get; private set; } = -1;

    /// <summary>랭크 도장 소리를 낸 횟수 (확인용)</summary>
    public int RankBadgePlayCount { get; private set; }

    /// <summary>미리 불러온 일시정지 · 랭크 도장 소리 (확인용)</summary>
    public AudioClip PauseClip => pauseClip;
    public AudioClip RankBadgeClip => rankBadgeClip;

    /// <summary>UI 이동 소리를 실제로 낸 횟수 (확인용, 간격 때문에 무시한 것은 세지 않는다)</summary>
    public int UiMovePlayCount { get; private set; }

    /// <summary>UI 클릭 소리를 실제로 낸 횟수 (확인용, 간격 때문에 무시한 것은 세지 않는다)</summary>
    public int UiClickPlayCount { get; private set; }

    /// <summary>미리 불러온 UI 이동 · 클릭 소리 (확인용)</summary>
    public AudioClip UiMoveClip => uiMoveClip;
    public AudioClip UiClickClip => uiClickClip;
    private readonly SongPreviewSequencer preview = new SongPreviewSequencer();

    private float musicFadeMultiplier = 1f;

    /// <summary>
    /// 노래에만 곱하는 페이드 계수 (0 ~ 1, 기본 1). 설정 음량과 따로이고 저장하지 않는다 (암전 로딩 열기 동안 1 → 0).
    /// </summary>
    public float MusicFadeMultiplier
    {
        get => musicFadeMultiplier;
        set { musicFadeMultiplier = Mathf.Clamp01(value); ApplyVolumes(); }
    }

    private float measureMusicMultiplier = 1f;

    /// <summary>
    /// 오프셋 측정 팝업이 열린 동안 음악을 끄는 계수 (0 ~ 1, 기본 1). 노래 · 곡 미리 듣기 · BGM 음량에 모두 곱한다.
    /// 재생 위치 · 예약 · 곡 시간은 건드리지 않고 소리만 줄이므로, 1로 돌리면 그 자리에서 이어 들린다. 효과음(박 소리 포함)에는 곱하지 않는다.
    /// 설정 음량(저장값) · 노래 페이드 계수와 따로이고 저장하지 않는다. 노래를 멈추거나 새로 재생해도 그대로다 (닫을 때 팝업이 1로 돌린다).
    /// </summary>
    public float MeasureMusicMultiplier
    {
        get => measureMusicMultiplier;
        set { measureMusicMultiplier = Mathf.Clamp01(value); ApplyVolumes(); }
    }

    /// <summary>노래 AudioSource의 실제 음량 (확인용) = 메인 × 음악 × 페이드 계수 × 측정 계수</summary>
    public float MusicSourceVolume => musicSource != null ? musicSource.volume : 0f;

#if UNITY_EDITOR
    /// <summary>
    /// 테스트가 정한 재생 배율. 플레이 모드에 들어갈 때 도메인을 다시 불러오지 않는 설정이라(Enter Play Mode Options)
    /// 정적 값이 플레이 모드를 넘어 남는다. 테스트 실행이 끝나면 테스트 쪽(TestSpeedRunCallback)이 1.0으로 되돌린다.
    /// </summary>
    private static double editorTestPlaybackRate = 1.0;

    /// <summary>
    /// 테스트 전용 (Unity 에디터): 재생 배율을 바꾼다. 게임 코드·설정 창에서 부르지 않는다.
    /// 매니저가 있으면 바로 적용하고(재생 중이면 곡 시간이 튀지 않게), 없으면 다음 Init부터 적용한다.
    /// </summary>
    /// <param name="rate">배율 (0 이하면 1.0)</param>
    public static void SetPlaybackRateForTests(double rate)
    {
        editorTestPlaybackRate = rate > 0 ? rate : 1.0;
        if (HasInstance) Instance.ApplyPlaybackRate();
    }

    /// <summary>지금 재생 배율 (정적, 매니저가 없어도 읽는다. 테스트의 마감 시간 계산용)</summary>
    public static double CurrentPlaybackRate => editorTestPlaybackRate;
#else
    /// <summary>지금 재생 배율 (빌드에서는 항상 1.0)</summary>
    public static double CurrentPlaybackRate => 1.0;
#endif

    /// <summary>재생 배율 (실제 1초에 흐르는 곡 시간, 기본 1.0). 테스트에서만 바뀐다</summary>
    public double PlaybackRate => CurrentPlaybackRate;
    private int nextSfxIndex;
    private int nextScheduledSfxIndex;

    /// <summary>곡 시간 (초). 노래 시작 전 준비 시간에는 음수, 재생 중이 아니면 0</summary>
    public double SongTime => clock.SongTime;

    /// <summary>노래가 예약됐거나 재생 중이면 true (일시정지 중에는 false)</summary>
    public bool IsMusicScheduledOrPlaying => clock.IsRunning && !clock.IsPaused;

    /// <summary>노래가 일시정지 중이면 true</summary>
    public bool IsMusicPaused => clock.IsPaused;

    /// <summary>재개 직후 곡 시간을 붙잡아 두는 중이면 true (이때는 곡 시간과 음원 위치가 일부러 다르다)</summary>
    public bool IsClockHolding => clock.IsHolding;

    /// <summary>PlaySfx로 효과음을 재생한 횟수 (확인용, 게임 실행 후 누적)</summary>
    public int SfxPlayCount { get; private set; }

    /// <summary>지금 소리를 내는 중인 효과음 AudioSource 수 (확인용)</summary>
    public int ActiveSfxSourceCount
    {
        get
        {
            int count = 0;
            if (sfxSources == null) return 0;
            foreach (AudioSource source in sfxSources)
            {
                if (source != null && source.isPlaying) count++;
            }
            return count;
        }
    }

    /// <summary>예약 효과음 소스가 모두 쓰는 중이라 다른 예약을 덮어쓴 횟수 (확인용, 0이어야 정상)</summary>
    public int ScheduledSfxOverwriteCount { get; private set; }

    /// <summary>지금 예약됐거나 소리를 내는 중인 예약 효과음 소스 수 (확인용)</summary>
    public int ActiveScheduledSfxCount
    {
        get
        {
            int active = 0;
            if (scheduledSfxSources == null) return 0;
            foreach (AudioSource source in scheduledSfxSources)
            {
                if (source != null && source.isPlaying) active++;
            }
            return active;
        }
    }

    /// <summary>효과음 AudioSource 수 (확인용)</summary>
    public int SfxSourceCount => sfxSources != null ? sfxSources.Length : 0;

    /// <summary>노래 AudioSource가 소리를 내는 중이면 true (확인용)</summary>
    public bool IsMusicSourcePlaying => musicSource != null && musicSource.isPlaying;

    /// <summary>
    /// 노래 AudioSource의 실제 재생 위치 (초, timeSamples 기준). 판정·노트 위치에는 쓰지 않고 확인용으로만 쓴다.
    /// 재생 중이 아니면 0.
    /// </summary>
    public double MusicSourceTime =>
        musicSource != null && musicSource.clip != null && musicSource.isPlaying
            ? (double)musicSource.timeSamples / musicSource.clip.frequency
            : 0;

    public float MasterVolume
    {
        get => masterVolume;
        set { masterVolume = Mathf.Clamp01(value); ApplyVolumes(); }
    }

    public float MusicVolume
    {
        get => musicVolume;
        set { musicVolume = Mathf.Clamp01(value); ApplyVolumes(); }
    }

    public float SfxVolume
    {
        get => sfxVolume;
        set { sfxVolume = Mathf.Clamp01(value); ApplyVolumes(); }
    }

    /// <summary>
    /// AudioSource 설정을 확인하고 음량을 적용한다.
    /// </summary>
    public void Init()
    {
        if (musicSource == null)
        {
            Debug.LogError("[SoundManager] musicSource가 연결되지 않았습니다.", this);
        }
        else
        {
            musicSource.playOnAwake = false;
            musicSource.loop = false;
        }

        if (previewSource == null)
        {
            Debug.LogWarning("[SoundManager] previewSource가 없어 곡 미리 듣기를 재생할 수 없습니다.", this);
        }
        else
        {
            previewSource.playOnAwake = false;
            previewSource.loop = false;
        }

        if (sfxSources == null || sfxSources.Length == 0)
            Debug.LogWarning("[SoundManager] sfxSources가 없어 효과음을 재생할 수 없습니다.", this);
        if (scheduledSfxSources == null || scheduledSfxSources.Length == 0)
            Debug.LogWarning("[SoundManager] scheduledSfxSources가 없어 효과음을 예약할 수 없습니다.", this);

        LoadUiSfx();
        InitBgm();

        nextSfxIndex = 0;
        nextScheduledSfxIndex = 0;
        measureMusicMultiplier = 1f;
        dspClock.Reset(AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble);
        CancelScheduledSfx();
        StopMusic();
        StopPreview(0f);
        ApplyVolumes();
        ApplyPlaybackRate();
    }

    /// <summary>재생 배율을 노래 pitch와 곡 시간 계산에 적용한다 (배율이 같으면 아무것도 바꾸지 않는다)</summary>
    private void ApplyPlaybackRate()
    {
        double rate = PlaybackRate;
        if (musicSource != null) musicSource.pitch = (float)rate;
        clock.SetRate(rate, AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble);
    }

    private void Update()
    {
        clock.Tick(AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble);
        dspClock.Tick(AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble);
        if (preview.IsActive) ApplyPreview(preview.Tick(Time.unscaledDeltaTime));
        if (bgm.IsActive)
        {
            AudioSource active = BgmSource(bgm.ActiveIndex);
            ApplyBgm(bgm.Tick(Time.unscaledDeltaTime, SourcePosition(active), active != null && active.isPlaying));
        }
    }

    // ───── BGM ─────

    private readonly BgmSequencer bgm = new BgmSequencer();
    private AudioClip titleBgmClip;
    private AudioClip resultBgmClip;

    /// <summary>미리 불러온 타이틀 · 결과 BGM</summary>
    public AudioClip TitleBgmClip => titleBgmClip;
    public AudioClip ResultBgmClip => resultBgmClip;

    /// <summary>지금 BGM (멈췄으면 null) · 재생 중이거나 줄이는 중이면 true · 페이드 계수 · 반복 횟수 · 지금 소스 번호 · 크로스페이드 중 (확인용)</summary>
    public AudioClip BgmClip => bgm.Clip;
    public bool IsBgmPlaying => bgm.IsActive;
    /// <summary>BGM을 멈추려고 줄이는 중이면 true (확인용)</summary>
    public bool IsBgmFadingOut => bgm.IsFadingOut;
    public float BgmFade => bgm.Fade;
    public int BgmLoopCount => bgm.LoopCount;
    public int BgmActiveIndex => bgm.ActiveIndex;
    public bool IsBgmCrossfading => bgm.IsCrossfading;

    /// <summary>
    /// 지금 BGM의 재생 위치 (초) = 지금 소스(BgmActiveIndex)의 timeSamples / frequency. BGM이 없거나 소스가 소리를 내지 않으면(시작 직후 포함) 0.
    /// 반복 크로스페이드 중에도 지금 소스 기준이다 (타이틀 입장 연출의 시계).
    /// </summary>
    public double BgmPosition => bgm.IsActive ? SourcePosition(BgmSource(bgm.ActiveIndex)) : 0;

    /// <summary>BGM 소스 수 (확인용)</summary>
    public int BgmSourceCount => bgmSources != null ? bgmSources.Length : 0;

    /// <summary>BGM 소스 i의 실제 음량 · 소리를 내는 중인지 · 재생 위치(초, timeSamples 기준, 소리를 내지 않으면 0) (확인용)</summary>
    public float BgmSourceVolume(int index) => BgmSource(index) != null ? BgmSource(index).volume : 0f;
    public bool IsBgmSourcePlaying(int index) => BgmSource(index) != null && BgmSource(index).isPlaying;
    public double BgmSourcePosition(int index) => SourcePosition(BgmSource(index));

    /// <summary>BGM 소스 i (확인용, 없으면 null). 테스트가 반복 이음매를 보려고 위치를 옮길 때도 쓴다</summary>
    public AudioSource BgmSource(int index) => bgmSources != null && index >= 0 && index < bgmSources.Length ? bgmSources[index] : null;

    /// <summary>
    /// BGM을 재생한다. 다른 곡이거나 쉬는 중이면 처음부터 fadeIn초 동안 키우고, 같은 곡이 재생 중이면 그대로 둔다 (줄이는 중이었으면 그 자리에서 다시 키운다).
    /// </summary>
    public void PlayBgm(AudioClip clip, float fadeIn)
    {
        if (clip == null || bgmSources == null || bgmSources.Length < 2) return;
        ApplyBgm(bgm.Play(clip, clip.length, fadeIn));
    }

    /// <summary>BGM을 fadeOut초 동안 줄인 뒤 멈춘다 (0 이하면 바로).</summary>
    public void StopBgm(float fadeOut)
    {
        ApplyBgm(bgm.Stop(fadeOut));
    }

    /// <summary>BGM 소스 설정을 맞추고 두 곡을 미리 불러온 뒤 멈춘다 (Init)</summary>
    private void InitBgm()
    {
        if (bgmSources == null || bgmSources.Length < 2)
            Debug.LogWarning("[SoundManager] bgmSources가 두 개가 아니라 BGM을 재생할 수 없습니다.", this);
        else
        {
            foreach (AudioSource source in bgmSources)
            {
                if (source == null) continue;
                source.playOnAwake = false;
                source.loop = false;
            }
        }

        titleBgmClip = Resources.Load<AudioClip>(GameConstants.Bgm.TitlePath);
        resultBgmClip = Resources.Load<AudioClip>(GameConstants.Bgm.ResultPath);
        if (titleBgmClip == null) Debug.LogWarning($"[SoundManager] 타이틀 BGM을 찾지 못했습니다: {GameConstants.Bgm.TitlePath}", this);
        if (resultBgmClip == null) Debug.LogWarning($"[SoundManager] 결과 BGM을 찾지 못했습니다: {GameConstants.Bgm.ResultPath}", this);
        StopBgm(0f);
    }

    /// <summary>시간표의 명령을 BGM 소스에 적용하고 음량을 맞춘다</summary>
    private void ApplyBgm(BgmCommand command)
    {
        if (bgmSources == null) return;
        AudioSource active = BgmSource(bgm.ActiveIndex);
        switch (command)
        {
            case BgmCommand.Restart:
                foreach (AudioSource source in bgmSources) StopSource(source);
                StartSource(active);
                break;
            case BgmCommand.StartLoop:
                StartSource(active);
                break;
            case BgmCommand.StopInactive:
                StopSource(BgmSource(1 - bgm.ActiveIndex));
                break;
            case BgmCommand.StopAll:
                foreach (AudioSource source in bgmSources) StopSource(source);
                break;
        }
        ApplyBgmVolume();
    }

    private void StartSource(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.clip = bgm.Clip;
        source.timeSamples = 0;
        source.volume = 0f; // 다음 줄 ApplyBgmVolume이 맞춘다 (첫 샘플이 이전 음량으로 나가지 않게)
        source.Play();
    }

    private static void StopSource(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.clip = null;
    }

    private void ApplyBgmVolume()
    {
        if (bgmSources == null) return;
        for (int i = 0; i < bgmSources.Length; i++)
        {
            if (bgmSources[i] != null)
                bgmSources[i].volume = BgmLoopRules.SourceVolume(masterVolume, musicVolume, GameConstants.Bgm.Volume, measureMusicMultiplier, bgm.GetSourceGain(i));
        }
    }

    private static double SourcePosition(AudioSource source)
    {
        return source != null && source.clip != null && source.isPlaying
            ? (double)source.timeSamples / source.clip.frequency
            : 0;
    }

    // ───── 곡 미리 듣기 ─────

    /// <summary>미리 듣기를 재생 중이거나 줄이는 중이면 true</summary>
    public bool IsPreviewPlaying => preview.IsActive;

    /// <summary>지금 미리 듣는 곡 (없으면 null)</summary>
    public AudioClip PreviewClip => preview.Clip;

    /// <summary>미리 듣기 AudioSource의 실제 재생 위치 (초, 소리를 내지 않으면 0, 확인용)</summary>
    public double PreviewPosition => previewSource != null && previewSource.clip != null && previewSource.isPlaying
        ? (double)previewSource.timeSamples / previewSource.clip.frequency
        : 0;

    /// <summary>미리 듣기 AudioSource가 소리를 내는 중이면 true · 실제 음량 · 페이드 계수 · 반복 횟수 (확인용)</summary>
    public bool IsPreviewSourcePlaying => previewSource != null && previewSource.isPlaying;
    public float PreviewSourceVolume => previewSource != null ? previewSource.volume : 0f;
    public float PreviewFade => preview.Volume;
    public int PreviewLoopCount => preview.LoopCount;

    /// <summary>
    /// 곡 미리 듣기를 시작한다. 같은 곡이 이미 재생 중이면 아무것도 하지 않고, 다른 곡이 재생 중이면 SwitchFadeOut 뒤에 시작한다
    /// (SetPreviewDucked로 이미 다 줄였으면 바로).
    /// 구간 끝에 닿으면 시작 지점으로 돌아가 반복한다.
    /// </summary>
    /// <param name="start">음원 안 시작 위치 (초)</param>
    /// <param name="length">길이 (초)</param>
    public void PlayPreview(AudioClip clip, double start, double length)
    {
        if (previewSource == null) return;
        ApplyPreview(preview.Play(clip, start, length));
    }

    /// <summary>
    /// 다른 곡을 고른 순간 지금 미리 듣기를 SwitchFadeOut 동안 조용히 줄인다(true). 원래 곡으로 돌아오면 이어서 되살린다(false). 재생 중이 아니면 아무것도 하지 않는다.
    /// </summary>
    public void SetPreviewDucked(bool ducked)
    {
        preview.SetDucked(ducked);
    }

    /// <summary>곡 미리 듣기를 fadeSeconds 동안 줄인 뒤 멈춘다 (0 이하면 바로).</summary>
    public void StopPreview(float fadeSeconds)
    {
        ApplyPreview(preview.Stop(fadeSeconds));
    }

    /// <summary>시간표의 명령과 음량을 AudioSource에 적용한다</summary>
    private void ApplyPreview(SongPreviewCommand command)
    {
        if (previewSource == null) return;

        ApplyPreviewVolume();
        switch (command)
        {
            case SongPreviewCommand.Start:
                previewSource.Stop();
                previewSource.clip = preview.Clip;
                previewSource.timeSamples = ToSamples(preview.Clip, preview.Start);
                previewSource.Play();
                break;
            case SongPreviewCommand.Stop:
                previewSource.Stop();
                previewSource.clip = null;
                break;
        }
    }

    private void ApplyPreviewVolume()
    {
        if (previewSource != null) previewSource.volume = masterVolume * musicVolume * preview.Volume * GameConstants.SongPreview.Volume * measureMusicMultiplier;
    }

    /// <summary>
    /// 지금 DSP 시각 + delaySeconds에 노래를 시작하도록 예약한다. 곡 시간은 −delay에서 시작해 늘어난다.
    /// delaySeconds는 곡 시간 기준이다: 실제로 기다리는 시간 = delay ÷ 재생 배율 (배율 1.0이면 같다).
    /// 배율을 올려도 예약 여유가 오디오 버퍼보다 짧아져 시작이 늦지 않게, 실제 대기는 min(delay, SeekStartDelaySeconds)보다 짧아지지 않는다
    /// (배율 1.0이면 delay 그대로).
    /// </summary>
    /// <param name="startPositionSeconds">음원 안에서 시작할 위치 (초)</param>
    public void PlayMusicScheduled(AudioClip clip, double delaySeconds, double startPositionSeconds = 0)
    {
        if (musicSource == null || clip == null)
        {
            Debug.LogError($"[SoundManager] 노래를 재생할 수 없습니다: musicSource={(musicSource != null)}, clip={(clip != null)}", this);
            return;
        }

        // 이전 재생·정지 상태와 상관없이 지정한 위치에서 시작하도록, 멈춘 뒤 클립을 다시 넣고 시작 위치를 샘플 단위로 넣는다
        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.timeSamples = ToSamples(clip, startPositionSeconds);
        MusicFadeMultiplier = 1f;

        ApplyPlaybackRate();
        double dspNow = AudioSettings.dspTime;
        double delay = System.Math.Max(0, delaySeconds);
        double realDelay = System.Math.Max(delay / PlaybackRate, System.Math.Min(delay, SeekStartDelaySeconds));
        double startDsp = dspNow + realDelay;
        musicSource.PlayScheduled(startDsp);
        clock.Schedule(startDsp, startPositionSeconds, dspNow, Time.realtimeSinceStartupAsDouble);
    }

    /// <summary>
    /// 노래를 일시정지한다. 곡 시간도 멈춘다.
    /// 아직 시작되지 않은 예약 재생(준비 시간)도 확실히 취소되도록 AudioSource는 Pause가 아니라 Stop한다
    /// (재개할 때 ResumeMusic이 멈춘 위치로 다시 예약한다).
    /// </summary>
    public void PauseMusic()
    {
        if (!clock.IsRunning || clock.IsPaused) return;

        clock.Pause(AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble);
        if (musicSource != null) musicSource.Stop();
        LastMusicPauseFrame = Time.frameCount;
    }

    /// <summary>마지막으로 PauseMusic이 노래를 멈춘 프레임 (확인용, 일시정지 소리와 같은 프레임인지 본다)</summary>
    public int LastMusicPauseFrame { get; private set; } = -1;

    /// <summary>
    /// 일시정지한 노래를 이어서 재생한다. 곡 시간은 멈춘 값에서 이어진다.
    /// - 준비 시간에 멈췄으면: 남은 대기 시간 뒤에 시작 위치부터 재생하도록 다시 예약한다.
    /// - 재생 중에 멈췄으면: 멈춘 곡 시간 위치부터 재생하도록 다시 예약한다.
    /// 예약은 최소 SeekStartDelaySeconds 뒤로 잡고, 그동안 곡 시간은 멈춘 값에 머문다.
    /// </summary>
    public void ResumeMusic()
    {
        if (!clock.IsPaused) return;

        double position = clock.ResumePosition;
        clock.Resume(AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble, SeekStartDelaySeconds);

        if (musicSource == null || musicSource.clip == null) return;
        if (position >= musicSource.clip.length) return;

        musicSource.Stop();
        musicSource.timeSamples = ToSamples(musicSource.clip, position);
        musicSource.PlayScheduled(clock.SongTimeToDsp(position));
    }

    /// <summary>노래를 멈추고 곡 시간을 0으로 되돌린다. 페이드 계수도 1로 되돌린다 (다음 노래에 남지 않게).</summary>
    public void StopMusic()
    {
        clock.Stop();
        if (musicSource != null) musicSource.Stop();
        MusicFadeMultiplier = 1f;
    }

    /// <summary>
    /// 지금 노래의 seconds 위치부터 다시 재생한다 (곧바로 예약 재생). 일시정지 중이었으면 재생 상태가 된다.
    /// (에디터 재생에서 쓸 예정)
    /// </summary>
    public void SeekMusic(double seconds)
    {
        if (musicSource == null || musicSource.clip == null) return;

        PlayMusicScheduled(musicSource.clip, SeekStartDelaySeconds, seconds);
    }

    /// <summary>
    /// 입력 이벤트 시각(realtimeSinceStartup 기준)을 곡 시간으로 바꾼다 (재생 배율 반영).
    /// </summary>
    public double GetSongTimeAtRealtime(double realtime)
    {
        return clock.GetSongTimeAtRealtime(realtime);
    }

    /// <summary>
    /// realtime 시각(입력 이벤트 시각 context.time 등, realtimeSinceStartup 기준)을 DSP 시각으로 바꾼다.
    /// 곡 시계(MusicClock) · 재생 배율 · 일시정지와 상관없이 실제 시간으로 바꾼다 (DspClock, MusicClock과 같은 보간).
    /// </summary>
    public double DspTimeAtRealtime(double realtime)
    {
        return dspClock.DspAtRealtime(realtime);
    }

    /// <summary>지금 DSP 시각 (DspClock으로 보간한 값, 프레임 사이에도 매끄럽게 늘어난다)</summary>
    public double DspNow => dspClock.DspAtRealtime(Time.realtimeSinceStartupAsDouble);

    /// <summary>
    /// 효과음을 재생한다. 효과음 AudioSource를 돌아가며 쓴다.
    /// </summary>
    public void PlaySfx(AudioClip clip)
    {
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;

        AudioSource source = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Length;
        if (source == null) return;

        source.PlayOneShot(clip);
        SfxPlayCount++;
    }

    // ───── UI 효과음 ─────

    /// <summary>UI 효과음 두 개를 Resources에서 미리 불러온다 (GameConstants.Sound 경로)</summary>
    private void LoadUiSfx()
    {
        uiMoveClip = Resources.Load<AudioClip>(GameConstants.Sound.UiMoveSfxPath);
        uiClickClip = Resources.Load<AudioClip>(GameConstants.Sound.UiClickSfxPath);
        if (uiMoveClip == null) Debug.LogWarning($"[SoundManager] UI 이동 소리를 찾지 못했습니다: {GameConstants.Sound.UiMoveSfxPath}", this);
        if (uiClickClip == null) Debug.LogWarning($"[SoundManager] UI 클릭 소리를 찾지 못했습니다: {GameConstants.Sound.UiClickSfxPath}", this);
        lastUiMoveTime = float.NegativeInfinity;
        lastUiClickTime = float.NegativeInfinity;
        lastUiSliderTime = float.NegativeInfinity;

        pauseClip = Resources.Load<AudioClip>(GameConstants.Sound.PauseSfxPath);
        rankBadgeClip = Resources.Load<AudioClip>(GameConstants.Sound.RankBadgeSfxPath);
        if (pauseClip == null) Debug.LogWarning($"[SoundManager] 일시정지 소리를 찾지 못했습니다: {GameConstants.Sound.PauseSfxPath}", this);
        if (rankBadgeClip == null) Debug.LogWarning($"[SoundManager] 랭크 도장 소리를 찾지 못했습니다: {GameConstants.Sound.RankBadgeSfxPath}", this);

        clearAllPerfectClip = Resources.Load<AudioClip>(GameConstants.Sound.ClearAllPerfectSfxPath);
        clearFullComboClip = Resources.Load<AudioClip>(GameConstants.Sound.ClearFullComboSfxPath);
        if (clearAllPerfectClip == null) Debug.LogWarning($"[SoundManager] ALL PERFECT 연출 소리를 찾지 못했습니다: {GameConstants.Sound.ClearAllPerfectSfxPath}", this);
        if (clearFullComboClip == null) Debug.LogWarning($"[SoundManager] FULL COMBO 연출 소리를 찾지 못했습니다: {GameConstants.Sound.ClearFullComboSfxPath}", this);

        songSelectStartClip = Resources.Load<AudioClip>(GameConstants.Sound.SongSelectStartSfxPath);
        if (songSelectStartClip == null) Debug.LogWarning($"[SoundManager] 곡 선택 시작 소리를 찾지 못했습니다: {GameConstants.Sound.SongSelectStartSfxPath}", this);
    }

    /// <summary>일시정지 소리 (InGameScene: ESC로 일시정지 메뉴를 열 때만, 노래를 멈춘 같은 프레임). PlaySfx를 거친다 (효과음 음량)</summary>
    public void PlayPause()
    {
        if (pauseClip == null || sfxSources == null || sfxSources.Length == 0) return;
        PlaySfx(pauseClip);
        PausePlayCount++;
        LastPausePlayFrame = Time.frameCount;
    }

    /// <summary>랭크 도장 소리 (ResultScene: 등장 연출의 RankStamp 신호 · 찍히기 전 건너뛰기). PlaySfx를 거친다 (효과음 음량)</summary>
    public void PlayRankBadge()
    {
        if (rankBadgeClip == null || sfxSources == null || sfxSources.Length == 0) return;
        PlaySfx(rankBadgeClip);
        RankBadgePlayCount++;
    }

    /// <summary>
    /// 곡 끝 FC/AP 연출 소리 (InGameScene: 모든 노트 판정 순간, ClearBanner.Play와 같은 프레임). None이면 내지 않는다.
    /// 소리 안의 시간표가 ClearBannerTimeline과 맞춰져 있다 (0~1.0초 시계 감기, 1.0초 12시). PlaySfx를 거친다 (효과음 음량)
    /// </summary>
    public void PlayClear(ClearType type)
    {
        AudioClip clip = type == ClearType.AllPerfect ? clearAllPerfectClip
            : type == ClearType.FullCombo ? clearFullComboClip : null;
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;
        PlaySfx(clip);
        ClearPlayCount++;
        LastClearSfxType = type;
    }

    /// <summary>
    /// 곡 선택 시작 소리 (Canvas_SongSelect.StartGame: 인게임 시작이 실제로 시작된 뒤, 클릭 소리 대신 한 번).
    /// 미리 듣기 곡이 페이드아웃되는 위에서 나고, 이어지는 곡 로딩은 무음이다. PlaySfx를 거친다 (효과음 음량)
    /// </summary>
    public void PlaySongSelectStart()
    {
        if (!PlayStartCue()) return;
        SongSelectStartPlayCount++;
    }

    /// <summary>
    /// 다시 하기 소리 (곡 선택 시작과 같은 되감기 클립 SongSelect_Start). 다시 하기가 실제로 시작된 순간 한 번:
    /// InGameScene.Restart(F5 · 일시정지 → 다시 하기 확인 · 오프셋 재시작 확인)에서 암전 로딩(또는 바로 Load)을 시작했을 때, ResultScene.Retry에서 InGameLauncher.Start가 성공했을 때.
    /// PlaySfx를 거쳐 효과음 음량(메인 × 효과음)만 따르고 노래 페이드 계수(MusicFadeMultiplier)는 곱하지 않는다 (암전이 열리며 노래만 줄어든다).
    /// SoundManager가 DontDestroy라 씬이 바뀌어도 끊기지 않는다. 같은 프레임의 UI 클릭 소리는 내지 않는다.
    /// </summary>
    public void PlayRetry()
    {
        if (!PlayStartCue()) return;
        RetryPlayCount++;
        LastRetryPlayFrame = Time.frameCount;
    }

    /// <summary>되감기 소리를 내고 이 프레임의 UI 클릭 소리를 막는다. 냈으면 true</summary>
    private bool PlayStartCue()
    {
        if (songSelectStartClip == null || sfxSources == null || sfxSources.Length == 0) return false;
        startCueSource = sfxSources[nextSfxIndex];
        PlaySfx(songSelectStartClip);
        startCueFrame = Time.frameCount;
        return true;
    }

    /// <summary>
    /// 같은 UI 효과음을 지금 다시 내도 되는지 (순수 함수). 마지막으로 낸 시각에서 minInterval 이상 지났으면 true.
    /// </summary>
    /// <param name="lastTime">마지막으로 낸 시각 (아직 안 냈으면 음의 무한대)</param>
    /// <param name="now">지금 시각 (unscaled)</param>
    public static bool CanPlayUiSfx(float lastTime, float now, float minInterval)
    {
        return now - lastTime >= minInterval;
    }

    /// <summary>버튼 사이 이동 소리 (UIButtonSound가 사용자가 옮긴 선택에만 부른다)</summary>
    public void PlayUiMove()
    {
        if (TryPlayUiSfx(uiMoveClip, ref lastUiMoveTime)) UiMovePlayCount++;
    }

    /// <summary>
    /// 슬라이더 값이 바뀔 때 이동 소리 (설정 창 음량). 슬라이더 전용 간격(UiSliderSfxMinInterval)과 이동 소리 간격(UiSfxMinInterval)을 모두 지킨다
    /// (마우스로 다른 줄의 슬라이더를 눌러 선택과 값이 한 번에 바뀌어도 소리는 하나). 세는 곳은 UiMovePlayCount.
    /// </summary>
    public void PlayUiSliderMove()
    {
        if (!CanPlayUiSfx(lastUiSliderTime, Time.unscaledTime, GameConstants.Sound.UiSliderSfxMinInterval)) return;
        if (!TryPlayUiSfx(uiMoveClip, ref lastUiMoveTime)) return;
        lastUiSliderTime = Time.unscaledTime;
        UiMovePlayCount++;
    }

    /// <summary>버튼 클릭 · Enter 결정 소리 (UIButtonSound가 Button.onClick에서 부른다)</summary>
    public void PlayUiClick()
    {
        if (startCueFrame == Time.frameCount)
        {
            // 한 동작 한 소리: 같은 프레임에 시작 · 다시 하기 소리를 냈다 (예: 다시 하기 확인 팝업의 「확인」 클릭)
            UiClickSuppressedCount++;
            return;
        }
        if (TryPlayUiSfx(uiClickClip, ref lastUiClickTime)) UiClickPlayCount++;
    }

    /// <summary>최소 간격을 지켰으면 PlaySfx로 낸다 (효과음 음량 적용)</summary>
    private bool TryPlayUiSfx(AudioClip clip, ref float lastTime)
    {
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return false;

        float now = Time.unscaledTime;
        if (!CanPlayUiSfx(lastTime, now, GameConstants.Sound.UiSfxMinInterval)) return false;

        lastTime = now;
        PlaySfx(clip);
        return true;
    }

    /// <summary>효과음 AudioSource 중 가장 큰 spatialBlend (확인용, 0이면 모두 2D)</summary>
    public float MaxSfxSpatialBlend
    {
        get
        {
            float max = 0f;
            if (sfxSources == null) return 0f;
            foreach (AudioSource source in sfxSources)
            {
                if (source != null) max = Mathf.Max(max, source.spatialBlend);
            }
            return max;
        }
    }

    /// <summary>효과음 AudioSource의 실제 음량 (확인용) = 메인 × 효과음</summary>
    public float SfxSourceVolume => sfxSources != null && sfxSources.Length > 0 && sfxSources[0] != null ? sfxSources[0].volume : 0f;

    /// <summary>
    /// 곡 시간을 DSP 시각으로 바꾼다. 효과음을 박에 맞춰 예약할 때 쓴다 (노래가 예약·재생 중일 때만 의미가 있다).
    /// </summary>
    public double GetDspTimeOfSongTime(double songTime)
    {
        return clock.SongTimeToDsp(songTime);
    }

    /// <summary>
    /// 효과음을 DSP 시각에 예약 재생한다 (메트로놈·에디터 키음). 예약 전용 소스를 돌아가며 쓴다.
    /// - 다음 차례부터 쉬고 있는 소스(예약·재생 중이 아닌 것)를 먼저 찾아 쓴다.
    /// - 모두 쓰는 중이면 다음 차례 소스를 덮어쓰고(그 예약은 빠진다) ScheduledSfxOverwriteCount를 늘린다.
    /// </summary>
    /// <returns>예약했으면 true</returns>
    public bool ScheduleSfx(AudioClip clip, double dspTime)
    {
        if (clip == null || scheduledSfxSources == null || scheduledSfxSources.Length == 0) return false;

        int count = scheduledSfxSources.Length;
        int chosen = -1;
        for (int i = 0; i < count; i++)
        {
            int index = (nextScheduledSfxIndex + i) % count;
            AudioSource candidate = scheduledSfxSources[index];
            if (candidate != null && !candidate.isPlaying)
            {
                chosen = index;
                break;
            }
        }

        if (chosen < 0)
        {
            chosen = nextScheduledSfxIndex;
            ScheduledSfxOverwriteCount++;
        }

        nextScheduledSfxIndex = (chosen + 1) % count;
        AudioSource source = scheduledSfxSources[chosen];
        if (source == null) return false;

        source.Stop();
        source.clip = clip;
        source.volume = masterVolume * sfxVolume;
        source.PlayScheduled(dspTime);
        return true;
    }

    /// <summary>
    /// 예약한 효과음을 모두 취소한다 (재생 중인 것도 멈춘다).
    /// </summary>
    public void CancelScheduledSfx()
    {
        if (scheduledSfxSources == null) return;
        foreach (AudioSource source in scheduledSfxSources)
        {
            if (source != null) source.Stop();
        }
    }

    /// <summary>
    /// clip을 예약 · 재생 중인 예약 소스만 멈춘다 (다른 곳이 예약한 효과음은 그대로). 오프셋 측정 팝업이 자기 박 소리(자기가 만든 클립)만 취소할 때 쓴다.
    /// </summary>
    /// <returns>멈춘 소스 수</returns>
    public int CancelScheduledSfx(AudioClip clip)
    {
        if (clip == null || scheduledSfxSources == null) return 0;
        int count = 0;
        foreach (AudioSource source in scheduledSfxSources)
        {
            if (source == null || source.clip != clip) continue;
            if (source.isPlaying) count++;
            source.Stop();
        }
        return count;
    }

    /// <summary>예약 소스 중 clip을 예약 · 재생 중인 수 (확인용)</summary>
    public int CountScheduledSfx(AudioClip clip)
    {
        if (clip == null || scheduledSfxSources == null) return 0;
        int count = 0;
        foreach (AudioSource source in scheduledSfxSources)
            if (source != null && source.clip == clip && source.isPlaying) count++;
        return count;
    }

    /// <summary>
    /// 음원 안 위치(초)를 샘플 위치로 바꾼다. 0 ~ 마지막 샘플로 맞춘다.
    /// </summary>
    public static int ToSamples(AudioClip clip, double positionSeconds)
    {
        if (clip == null || clip.samples <= 0) return 0;

        long samples = (long)System.Math.Round(positionSeconds * clip.frequency);
        return (int)System.Math.Max(0, System.Math.Min(clip.samples - 1, samples));
    }

    /// <summary>Seek 후 예약 재생까지 두는 시간 (초). 오디오 버퍼보다 길어야 시작이 늦지 않는다</summary>
    private const double SeekStartDelaySeconds = 0.1;

    private void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = masterVolume * musicVolume * musicFadeMultiplier * measureMusicMultiplier;
        ApplyPreviewVolume();
        ApplyBgmVolume();

        if (sfxSources != null)
        {
            foreach (AudioSource source in sfxSources)
            {
                if (source != null) source.volume = masterVolume * sfxVolume;
            }
        }

        if (scheduledSfxSources != null)
        {
            foreach (AudioSource source in scheduledSfxSources)
            {
                if (source != null) source.volume = masterVolume * sfxVolume;
            }
        }
    }
}
