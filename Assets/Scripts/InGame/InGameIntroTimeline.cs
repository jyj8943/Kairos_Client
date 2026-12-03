using UnityEngine;

/// <summary>
/// 인게임 입장 연출 한 순간의 값 (InGameIntroTimeline.Evaluate). 크기 · 알파는 최종 상태 대비 비율(0 ~ 1)이고, 오프셋은 1080 기준 px다.
/// </summary>
public struct InGameIntroFrame
{
    /// <summary>기어 바탕 세로 크기 (판정선 높이 기준, 0 → 1)</summary>
    public float GearScaleY;
    /// <summary>기어 바탕 알파</summary>
    public float GearAlpha;
    /// <summary>판정선 폭 비율 (가운데 기준, 0 → 1)</summary>
    public float JudgeLineWidth;
    /// <summary>양옆 틀 세로 크기 (위 끝 기준, 0 → 1)</summary>
    public float SideFrameScaleY;
    /// <summary>키 받침 · 칸 · 글자판 아래 오프셋 (px, KeyRisePx → 0)</summary>
    public float KeyOffsetPx;
    /// <summary>키 받침 · 칸 · 글자판 알파</summary>
    public float KeyAlpha;
    /// <summary>판정선 마름모 크기 (0.4 → 살짝 넘침 → 1)</summary>
    public float JudgeDiamondScale;
    /// <summary>판정선 마름모 알파</summary>
    public float JudgeDiamondAlpha;
    /// <summary>켜진 시계 눈금 수 (0 ~ 12, 12시부터 시계 방향)</summary>
    public int TickCount;
    /// <summary>시계 바늘 rotation z (12시 0° → −360°, 끝나면 0°)</summary>
    public float HandAngle;
}

/// <summary>
/// 인게임 입장 연출 시간표 (12/3, 기획서 3-4 「입장 연출」 · 26_InGame_Intro README). MonoBehaviour가 아니어서 EditMode로 테스트한다.
/// 시각 t = OnEnter부터 지난 실제 초 (곡 시간 밖). 상수는 GameConstants.InGameIntro.
/// - 0.00~0.30 기어 바탕 세로 0 → 1 · 알파 0 → 1 / 0.10~0.40 판정선 폭 0 → 1 / 0.15~0.50 양옆 틀 세로 0 → 1 (모두 OutCubic)
/// - 0.30~0.60 키 받침 · 칸 · 글자판 아래 40px → 0, 알파 0 → 1 (OutCubic)
/// - 0.45~0.75 키 칸 마름모: 라인 n은 0.45 + 0.05n부터 0.15초 알파 0 → 1
/// - 0.45~0.65 판정선 마름모 크기 0.4 → 1 (OutCubic + 0.15 sin 넘침), 알파 0 → 1
/// - 0.40~0.91 카드 n(위부터)은 0.40 + 0.08n부터 0.35초 x −40 → 0, 알파 0 → 1 (OutCubic)
/// - 0.75~1.11 시계 눈금 i(12시부터)는 0.75 + 0.03i에 켜짐 / 0.75~1.20 바늘 0° → −360° (InOutCubic), 끝나면 0°
/// - 1.30 끝: 모든 값이 최종 상태 (크기 · 알파 1, 오프셋 0, 눈금 12, 바늘 0°)
/// 메트로놈 펄스(곡 시간)도 여기서 계산한다 (PulseAt).
/// </summary>
public static class InGameIntroTimeline
{
    /// <summary>t초의 값. t ≥ TotalSeconds면 최종 상태(End)와 같다</summary>
    public static InGameIntroFrame Evaluate(float t)
    {
        if (t >= GameConstants.InGameIntro.TotalSeconds) return End;

        InGameIntroFrame f;
        float gear = EaseOutCubic(Progress(t, GameConstants.InGameIntro.GearStart, GameConstants.InGameIntro.GearDuration));
        f.GearScaleY = gear;
        f.GearAlpha = gear;
        f.JudgeLineWidth = EaseOutCubic(Progress(t, GameConstants.InGameIntro.JudgeLineStart, GameConstants.InGameIntro.JudgeLineDuration));
        f.SideFrameScaleY = EaseOutCubic(Progress(t, GameConstants.InGameIntro.SideFrameStart, GameConstants.InGameIntro.SideFrameDuration));
        float key = EaseOutCubic(Progress(t, GameConstants.InGameIntro.KeyPlateStart, GameConstants.InGameIntro.KeyPlateDuration));
        f.KeyOffsetPx = GameConstants.InGameIntro.KeyRisePx * (1f - key);
        f.KeyAlpha = key;
        float diamond = Progress(t, GameConstants.InGameIntro.JudgeDiamondStart, GameConstants.InGameIntro.JudgeDiamondDuration);
        f.JudgeDiamondScale = JudgeDiamondScale(diamond);
        f.JudgeDiamondAlpha = EaseOutCubic(diamond);
        f.TickCount = TickCount(t);
        f.HandAngle = HandAngle(t);
        return f;
    }

    /// <summary>최종 상태 (연출 없이 시작했을 때와 같은 값)</summary>
    public static InGameIntroFrame End => new InGameIntroFrame
    {
        GearScaleY = 1f, GearAlpha = 1f, JudgeLineWidth = 1f, SideFrameScaleY = 1f, KeyOffsetPx = 0f, KeyAlpha = 1f,
        JudgeDiamondScale = 1f, JudgeDiamondAlpha = 1f, TickCount = GameConstants.InGameIntro.TickCount, HandAngle = 0f
    };

    /// <summary>키 칸 마름모 라인 lane이 나타나기 시작하는 시각 (라인 0 → 3 차례로 0.05초 간격)</summary>
    public static float KeyDiamondStartTime(int lane) => GameConstants.InGameIntro.KeyDiamondStart + GameConstants.InGameIntro.KeyDiamondStepSeconds * lane;

    /// <summary>t초의 키 칸 마름모 라인 lane 알파 (0.15초 선형 0 → 1)</summary>
    public static float KeyDiamondAlpha(float t, int lane)
    {
        if (t >= GameConstants.InGameIntro.TotalSeconds) return 1f;
        return Progress(t, KeyDiamondStartTime(lane), GameConstants.InGameIntro.KeyDiamondDuration);
    }

    /// <summary>카드 index(위부터 0)가 나타나기 시작하는 시각 (0.08초 간격)</summary>
    public static float CardStartTime(int index) => GameConstants.InGameIntro.CardStart + GameConstants.InGameIntro.CardStepSeconds * index;

    /// <summary>t초의 카드 index 진행도 (OutCubic, 0 → 1). x 오프셋 = −40 × (1 − 진행도), 알파 = 진행도</summary>
    public static float CardProgress(float t, int index)
    {
        if (t >= GameConstants.InGameIntro.TotalSeconds) return 1f;
        return EaseOutCubic(Progress(t, CardStartTime(index), GameConstants.InGameIntro.CardDuration));
    }

    /// <summary>카드 x 오프셋 (px): 진행도 0이면 −40, 1이면 0</summary>
    public static float CardOffsetPx(float progress) => -GameConstants.InGameIntro.CardSlidePx * (1f - progress);

    /// <summary>시계 눈금 i(12시 = 0, 시계 방향)가 켜지는 시각</summary>
    public static float TickTime(int index) => GameConstants.InGameIntro.TickStart + GameConstants.InGameIntro.TickStepSeconds * index;

    /// <summary>t초에 켜진 눈금 수 (0 ~ 12). 눈금 i는 TickTime(i)에 켜진다</summary>
    public static int TickCount(float t)
    {
        int count = GameConstants.InGameIntro.TickCount;
        if (t >= GameConstants.InGameIntro.TotalSeconds) return count;
        if (t < GameConstants.InGameIntro.TickStart) return 0;
        // 눈금 i의 시각에 닿으면 i + 1개 (float 오차로 경계에서 하나 늦지 않게 작은 여유를 둔다)
        int lit = Mathf.FloorToInt((t - GameConstants.InGameIntro.TickStart) / GameConstants.InGameIntro.TickStepSeconds + 1e-4f) + 1;
        return Mathf.Clamp(lit, 0, count);
    }

    /// <summary>
    /// 켜진 눈금 수 → Radial360(12시 시작, 시계 방향) fillAmount. 눈금 사이 가운데에서 자른다 ((n − 0.5) ÷ 12).
    /// 0개면 0, 12개면 1. 12시 눈금은 fill 시작선에 걸쳐 오른쪽 반만 들어가므로 왼쪽 반은 TickStartHalfFill(반시계 1/24)이 채운다.
    /// </summary>
    public static float TickFill(int lit)
    {
        int count = GameConstants.InGameIntro.TickCount;
        if (lit <= 0) return 0f;
        if (lit >= count) return 1f;
        return (lit - 0.5f) / count;
    }

    /// <summary>12시 눈금 왼쪽 반을 채우는 반시계 Radial360 fillAmount: 눈금 1개 이상 · 12개 미만이면 1/24 (11시 눈금 앞에서 자름), 아니면 0 (12개면 TickFill = 1이 다 덮는다)</summary>
    public static float TickStartHalfFill(int lit)
    {
        int count = GameConstants.InGameIntro.TickCount;
        return lit > 0 && lit < count ? 0.5f / count : 0f;
    }

    /// <summary>t초의 바늘 rotation z: 0.75초까지 0°, 1.2초에 −360°(InOutCubic). 1.2초 뒤에는 0° (12시, 판 시작 뒤 진행률 0과 이어진다)</summary>
    public static float HandAngle(float t)
    {
        float p = Progress(t, GameConstants.InGameIntro.HandStart, GameConstants.InGameIntro.HandDuration);
        if (p <= 0f || p >= 1f) return 0f;
        return GameConstants.InGameIntro.HandTurnDegrees * EaseInOutCubic(p);
    }

    /// <summary>판정선 마름모 크기: 0.4 → 1 (OutCubic) + 0.15 × sin(π·진행도)로 살짝 넘쳤다 돌아온다. 진행도 0 → 0.4, 1 → 1</summary>
    public static float JudgeDiamondScale(float progress)
    {
        float p = Mathf.Clamp01(progress);
        float start = GameConstants.InGameIntro.JudgeDiamondStartScale;
        return start + (1f - start) * EaseOutCubic(p) + GameConstants.InGameIntro.JudgeDiamondOvershoot * Mathf.Sin(Mathf.PI * p);
    }

    // ───── 메트로놈 펄스 (곡 시간) ─────

    /// <summary>
    /// 곡 시간 songTime의 메트로놈 펄스 진행도. 지난 클릭 중 가장 최근 것부터 PulseDuration(0.3초) 안이면 0 ~ 1, 아니면 음수(펄스 없음).
    /// 클릭 시각과 같은 곡 시간 목록(countInClickTimes)을 넘긴다 (오름차순). 클릭이 없으면 항상 음수.
    /// </summary>
    /// <param name="clickTimes">클릭 곡 시간 (초, 오름차순)</param>
    /// <param name="clickIndex">펄스 중인 클릭 번호 (없으면 −1)</param>
    public static float PulseAt(double songTime, System.Collections.Generic.IReadOnlyList<double> clickTimes, out int clickIndex)
    {
        clickIndex = -1;
        if (clickTimes == null) return -1f;
        for (int i = clickTimes.Count - 1; i >= 0; i--)
        {
            if (songTime < clickTimes[i]) continue;
            double elapsed = songTime - clickTimes[i];
            if (elapsed >= GameConstants.InGameIntro.PulseDuration) return -1f;
            clickIndex = i;
            return (float)(elapsed / GameConstants.InGameIntro.PulseDuration);
        }
        return -1f;
    }

    /// <summary>펄스 진행도 → 판정선 마름모 크기 배율 (1 → 1.25 → 1, sin). 펄스 밖(음수 · 1 이상)이면 1</summary>
    public static float PulseDiamondScale(float pulse)
    {
        if (pulse < 0f || pulse >= 1f) return 1f;
        return 1f + (GameConstants.InGameIntro.PulsePeakScale - 1f) * Mathf.Sin(Mathf.PI * pulse);
    }

    /// <summary>펄스 진행도 → 흰 테두리 마름모 크기 배율 (1 → 1.9, OutCubic). 펄스 밖이면 1</summary>
    public static float PulseRingScale(float pulse)
    {
        if (pulse < 0f || pulse >= 1f) return 1f;
        return 1f + (GameConstants.InGameIntro.PulseRingEndScale - 1f) * EaseOutCubic(pulse);
    }

    /// <summary>펄스 진행도 → 흰 테두리 마름모 알파 (1 → 0 선형). 펄스 밖이면 0 (숨김)</summary>
    public static float PulseRingAlpha(float pulse)
    {
        if (pulse < 0f || pulse >= 1f) return 0f;
        return 1f - pulse;
    }

    // ───── 곡선 ─────

    /// <summary>start부터 duration 동안의 선형 진행도 (0 ~ 1)</summary>
    public static float Progress(float t, float start, float duration)
    {
        if (t <= start) return 0f;
        if (duration <= 0f) return 1f;
        return Mathf.Clamp01((t - start) / duration);
    }

    public static float EaseOutCubic(float x) { float y = 1f - x; return 1f - y * y * y; }

    public static float EaseInOutCubic(float x)
    {
        if (x < 0.5f) return 4f * x * x * x;
        float y = -2f * x + 2f;
        return 1f - y * y * y * 0.5f;
    }
}
