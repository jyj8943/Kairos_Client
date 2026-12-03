using System;
using UnityEngine;

/// <summary>BgmSequencer가 BGM AudioSource 두 개에 시키는 일</summary>
public enum BgmCommand
{
    /// <summary>음량만 맞춘다</summary>
    None,

    /// <summary>두 소스를 멈추고 지금 소스(ActiveIndex)에서 Clip을 처음부터 재생한다</summary>
    Restart,

    /// <summary>지금 소스(ActiveIndex, 방금 바뀜)에서 Clip을 처음부터 재생한다 (앞 소스는 크로스페이드로 줄어드는 중)</summary>
    StartLoop,

    /// <summary>지금 소스가 아닌 쪽(크로스페이드가 끝난 앞 소스)을 멈춘다</summary>
    StopInactive,

    /// <summary>두 소스를 모두 멈춘다</summary>
    StopAll
}

/// <summary>
/// BGM 반복 · 페이드 계산 (11/30, 순수 함수). 소리를 내지 않아 EditMode로 확인한다.
/// </summary>
public static class BgmLoopRules
{
    /// <summary>실제로 쓸 크로스페이드 길이 (초): 0 ~ 곡 길이의 절반으로 맞춘다</summary>
    public static double EffectiveCrossfade(double length, double crossfade)
    {
        if (length <= 0) return 0;
        return Math.Max(0, Math.Min(crossfade, length * 0.5));
    }

    /// <summary>다음 반복을 시작할 때인지: 위치 ≥ 곡 길이 − 크로스페이드</summary>
    public static bool ShouldStartLoop(double position, double length, double crossfade)
    {
        return position >= length - EffectiveCrossfade(length, crossfade);
    }

    /// <summary>크로스페이드 들어오는 쪽 계수 (등전력: sin(t·π/2), t = 0 ~ 1)</summary>
    public static float CrossfadeIn(double t)
    {
        double c = Math.Max(0, Math.Min(1, t));
        return (float)Math.Sin(c * Math.PI * 0.5);
    }

    /// <summary>크로스페이드 나가는 쪽 계수 (등전력: cos(t·π/2), In² + Out² = 1)</summary>
    public static float CrossfadeOut(double t)
    {
        double c = Math.Max(0, Math.Min(1, t));
        return (float)Math.Cos(c * Math.PI * 0.5);
    }

    /// <summary>
    /// 페이드 값을 목표로 직선으로 옮긴다 (0 → 1 전체를 seconds초에 가는 속도). seconds가 0 이하면 바로 목표.
    /// </summary>
    public static float StepFade(float current, float target, double seconds, double deltaTime)
    {
        if (seconds <= 0) return target;
        float step = (float)(deltaTime / seconds);
        return current < target ? Mathf.Min(target, current + step) : Mathf.Max(target, current - step);
    }

    /// <summary>BGM 소스 음량 = 메인 × 음악 × Bgm.Volume × 페이드 × 크로스페이드 계수</summary>
    public static float SourceVolume(float master, float music, float bgmVolume, float fade, float crossfade)
    {
        return master * music * bgmVolume * fade * crossfade;
    }
}

/// <summary>
/// BGM 시간표 (11/30, 타이틀 · 결과). SongPreviewSequencer처럼 소리를 내지 않는 일반 클래스다. SoundManager가 매 프레임 Tick(unscaledDeltaTime, 지금 소스 위치, 재생 중)을 부르고
/// 돌려받은 명령과 소스별 계수(GetSourceGain)를 BGM AudioSource 두 개에 적용한다.
/// - Play: 다른 곡이거나 쉬는 중이면 Restart (페이드 0부터 fadeIn초). 같은 곡이 재생 중이면 None (다시 시작하지 않음), 줄이는 중이었으면 그 자리에서 다시 키운다
/// - Stop: fadeOut초 동안 줄인 뒤 StopAll (0 이하면 바로). 이미 줄이는 중이면 지금 페이드 계수에서 이어 가고, 남은 속도는 두 시간 중 짧은 쪽 (다시 불러도 늘어나지 않는다)
/// - 반복: 곡 끝 − LoopCrossfadeSeconds에 닿으면 다른 소스로 처음부터 재생(StartLoop)하고 등전력 크로스페이드, 끝나면 앞 소스 정지(StopInactive).
///   줄이는 중에는 반복을 시작하지 않는다. 시작 직후 소스가 아직 isPlaying이 아닌 프레임은 "끝남"으로 보지 않는다 (한 번이라도 소리를 낸 뒤 멈췄을 때만 바로 다음 반복)
/// - Tick은 할당하지 않는다
/// </summary>
public sealed class BgmSequencer
{
    private enum Mode
    {
        Idle,
        Playing,
        FadingOut
    }

    private Mode mode = Mode.Idle;
    private double length;
    private float fade;
    private float fadeTarget;
    private double fadeSeconds;
    private bool isCrossfading;
    private double crossfadeElapsed;
    private bool hasSounded;

    /// <summary>지금 곡 (멈췄으면 null)</summary>
    public AudioClip Clip { get; private set; }

    /// <summary>재생 중이거나 줄이는 중이면 true</summary>
    public bool IsActive => mode != Mode.Idle;

    /// <summary>멈추려고 줄이는 중이면 true</summary>
    public bool IsFadingOut => mode == Mode.FadingOut;

    /// <summary>페이드 계수 (0 ~ 1, 설정 음량 · 크로스페이드와 따로)</summary>
    public float Fade => fade;

    /// <summary>지금 소리를 내는 소스 번호 (0 · 1)</summary>
    public int ActiveIndex { get; private set; }

    /// <summary>반복 크로스페이드 중이면 true</summary>
    public bool IsCrossfading => isCrossfading;

    /// <summary>반복을 시작한 횟수 (확인용)</summary>
    public int LoopCount { get; private set; }

    /// <summary>이번 곡의 크로스페이드 길이 (초)</summary>
    private double Crossfade => BgmLoopRules.EffectiveCrossfade(length, GameConstants.Bgm.LoopCrossfadeSeconds);

    /// <summary>곡을 요청한다.</summary>
    /// <param name="clipLength">곡 길이 (초)</param>
    /// <param name="fadeIn">페이드 인 (초)</param>
    public BgmCommand Play(AudioClip clip, double clipLength, double fadeIn)
    {
        if (clip == null || clipLength <= 0) return BgmCommand.None;
        if (mode != Mode.Idle && clip == Clip)
        {
            if (mode == Mode.FadingOut)
            {
                mode = Mode.Playing;
                fadeTarget = 1f;
                fadeSeconds = fadeIn;
                if (fadeIn <= 0) fade = 1f;
            }
            return BgmCommand.None;
        }

        Clip = clip;
        length = clipLength;
        mode = Mode.Playing;
        fadeTarget = 1f;
        fadeSeconds = fadeIn;
        fade = fadeIn <= 0 ? 1f : 0f;
        isCrossfading = false;
        crossfadeElapsed = 0;
        hasSounded = false;
        LoopCount = 0;
        return BgmCommand.Restart;
    }

    /// <summary>멈춘다 (fadeOut이 0 이하면 바로 StopAll).</summary>
    public BgmCommand Stop(double fadeOut)
    {
        if (mode == Mode.Idle) return BgmCommand.None;
        if (fadeOut <= 0) return End();
        if (mode == Mode.FadingOut)
        {
            // 이미 줄이는 중 (예: 결과에서 누른 순간 0.3초 → OnExit 안전장치 0.5초): 더 짧은 쪽을 유지한다
            if (fadeOut < fadeSeconds) fadeSeconds = fadeOut;
            return BgmCommand.None;
        }
        mode = Mode.FadingOut;
        fadeTarget = 0f;
        fadeSeconds = fadeOut;
        return BgmCommand.None;
    }

    /// <summary>시간을 흘린다.</summary>
    /// <param name="deltaTime">지난 시간 (초, unscaled)</param>
    /// <param name="position">지금 소스(ActiveIndex)의 재생 위치 (초)</param>
    /// <param name="isPlaying">지금 소스가 소리를 내는 중인지</param>
    public BgmCommand Tick(double deltaTime, double position, bool isPlaying)
    {
        if (mode == Mode.Idle) return BgmCommand.None;

        fade = BgmLoopRules.StepFade(fade, fadeTarget, fadeSeconds, deltaTime);
        if (mode == Mode.FadingOut && fade <= 0f) return End();

        if (isCrossfading)
        {
            crossfadeElapsed += deltaTime;
            if (crossfadeElapsed >= Crossfade)
            {
                isCrossfading = false;
                return BgmCommand.StopInactive;
            }
        }

        if (isPlaying) hasSounded = true;
        if (mode != Mode.Playing || isCrossfading || !hasSounded) return BgmCommand.None;

        // 소리를 낸 뒤 멈췄으면(곡 끝을 넘김) 크로스페이드 없이 바로 다음 반복
        if (!isPlaying) return BeginLoop(false);
        if (BgmLoopRules.ShouldStartLoop(position, length, GameConstants.Bgm.LoopCrossfadeSeconds)) return BeginLoop(Crossfade > 0);
        return BgmCommand.None;
    }

    /// <summary>
    /// 소스 하나의 계수 = 페이드 × 크로스페이드 계수 (지금 소스: 크로스페이드 중이면 In, 아니면 1 / 앞 소스: 크로스페이드 중이면 Out, 아니면 0).
    /// </summary>
    public float GetSourceGain(int index)
    {
        if (mode == Mode.Idle) return 0f;
        double t = Crossfade > 0 ? crossfadeElapsed / Crossfade : 1;
        float cross = index == ActiveIndex
            ? (isCrossfading ? BgmLoopRules.CrossfadeIn(t) : 1f)
            : (isCrossfading ? BgmLoopRules.CrossfadeOut(t) : 0f);
        return fade * cross;
    }

    private BgmCommand BeginLoop(bool crossfade)
    {
        ActiveIndex = 1 - ActiveIndex;
        isCrossfading = crossfade;
        crossfadeElapsed = 0;
        hasSounded = false;
        LoopCount++;
        return BgmCommand.StartLoop;
    }

    private BgmCommand End()
    {
        mode = Mode.Idle;
        Clip = null;
        fade = 0f;
        fadeTarget = 0f;
        isCrossfading = false;
        crossfadeElapsed = 0;
        hasSounded = false;
        return BgmCommand.StopAll;
    }
}
