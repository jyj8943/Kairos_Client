using UnityEngine;

/// <summary>곡 끝 연출 종류 (모든 노트 판정 순간 정한다. 결과까지 일반 3초 · FC/AP 4초, InGameEndTimeline)</summary>
public enum ClearType
{
    /// <summary>연출 없음 (MISS 있음 · 테스트 플레이 · 자동 플레이)</summary>
    None,

    /// <summary>FULL COMBO (MISS 0개)</summary>
    FullCombo,

    /// <summary>ALL PERFECT (전부 PERFECT)</summary>
    AllPerfect
}

/// <summary>
/// 곡 끝 연출을 고르는 규칙 (순수 함수, EditMode 테스트용). 점수가 아니라 판정 개수로 고른다.
/// </summary>
public static class ClearBannerRules
{
    /// <summary>
    /// 테스트 플레이·자동 플레이면 None. 아니면 모든 판정이 PERFECT면 AllPerfect (랭크 AP와 같은 RankRules.IsAllPerfect),
    /// 아니고 모든 노트를 판정했고 MISS 0개면 FullCombo, 둘 다 아니면 None. AP가 우선이다.
    /// </summary>
    public static ClearType Select(bool isTestPlay, bool isAutoPlay, int perfectCount, int missCount, int judgedCount, int totalNotes)
    {
        if (isTestPlay || isAutoPlay || totalNotes <= 0) return ClearType.None;
        if (RankRules.IsAllPerfect(perfectCount, totalNotes)) return ClearType.AllPerfect;
        if (missCount == 0 && judgedCount == totalNotes) return ClearType.FullCombo;
        return ClearType.None;
    }

    /// <summary>개수 칸 폭 (px) = 전체 자릿수 × 자릿수당 폭. 숫자가 올라가는 동안 캡슐 폭이 바뀌지 않게 고정한다</summary>
    public static float CountWidth(int total)
    {
        return DigitCount(total) * GameConstants.Play.ClearCountDigitWidth;
    }

    /// <summary>자연수 자릿수 (0 이하는 1)</summary>
    public static int DigitCount(int value)
    {
        int digits = 1;
        while (value >= 10) { value /= 10; digits++; }
        return digits;
    }
}

/// <summary>시간의 파문 고리 하나의 한 순간 모습 (ClearBannerTimeline.RippleAt 결과, 반지름은 선 가운데 기준 px)</summary>
public struct ClearRipple
{
    /// <summary>보이는지 (시작 전 · 끝난 뒤 false)</summary>
    public bool Visible;
    /// <summary>진행도 (0 → 1, 시작 전 0 · 끝난 뒤 1)</summary>
    public float Progress;
    /// <summary>선 반지름 (170 → 320, easeOutCubic)</summary>
    public float Radius;
    /// <summary>선 두께 (px, 3 → 1 진행도에 따라 선형)</summary>
    public float Thickness;
    /// <summary>선 알파 (85% × (1 − 진행도), 색은 UITheme ClearColors.ripple)</summary>
    public float Alpha;
}

/// <summary>한 순간의 곡 끝 연출 모습 (ClearBannerTimeline.Evaluate 결과)</summary>
public struct ClearBannerFrame
{
    /// <summary>연출이 보이는지 (재생 전 false, 시작 뒤로는 결과 씬으로 바뀔 때까지 true)</summary>
    public bool Visible;
    /// <summary>띠·글자·시계·고리·캡슐 전체 알파 (ClearBanner CanvasGroup). 사라짐을 뺀 뒤로 보이는 동안 1 그대로 (12/3)</summary>
    public float RootAlpha;

    /// <summary>띠 세로 크기 (0 → 1)</summary>
    public float BandScaleY;
    /// <summary>화면 반짝임 알파 (0.05초 22% → 0.35초 0, 12시 강조 때 +10%p)</summary>
    public float FlashAlpha;

    /// <summary>글자 알파 · 크기 · 오른쪽 밀림(px) · 흰색 덧칠 알파(밝기 +45%p)</summary>
    public float LogoAlpha;
    public float LogoScale;
    public float LogoOffsetX;
    public float LogoBright;

    /// <summary>빛 줄기 진행 (0 = 글자 왼쪽 밖, 1 = 오른쪽 밖)</summary>
    public float ShineProgress;
    public bool ShineVisible;

    /// <summary>시계 그룹 알파 (0 → 1, 색 자체가 80%) · 크기</summary>
    public float ClockAlpha;
    public float ClockScale;
    /// <summary>바늘 각도 (시계 방향 +, 0 = 12시)</summary>
    public float MinuteAngle;
    public float HourAngle;
    /// <summary>바깥 점선 원 각도 (시계 방향 +, 초당 20°)</summary>
    public float DashesAngle;
    /// <summary>12시 강조: 흰 테두리 알파 · 12시 점 알파</summary>
    public float HighlightAlpha;
    public float TopDotAlpha;
    /// <summary>퍼지는 링: 크기 배율(반지름 170 → 280) · 알파</summary>
    public float BurstScale;
    public float BurstAlpha;

    /// <summary>개수 캡슐 알파 · 지금 보이는 개수</summary>
    public float CapsuleAlpha;
    public int Count;

    /// <summary>라인 빛 기둥 높이(px) · 알파 배율 (보이는 동안 1 그대로, 흐려지지 않는다)</summary>
    public float PillarHeight;
    public float PillarAlpha;

    /// <summary>기어 위 콤보 숫자 알파 (보이는 동안 1 그대로, 연출 밖이면 음수 = 콤보 자체 표시 그대로)</summary>
    public float ComboAlpha;
}

/// <summary>
/// 곡 끝 FULL COMBO · ALL PERFECT 연출 시간표 (README 5절 · 기획서 3-4 「FC/AP 연출 (11/19)」 · 「곡 끝 → 결과 (12/3)」). MonoBehaviour가 아니어서 EditMode로 테스트한다.
/// 시간 t = 연출 시작부터 지난 곡 시간(초) = 모든 노트 판정 뒤 곡 시간 그대로 (InGameEndTimeline.BannerTime, 판정 순간 0초에 시작, 12/3 저녁).
/// 연출은 3.1초에 모두 멈추고, 3.5초에 암전이 시작되고 4.0초에 결과로 넘어간다. 연출은 사라지지 않고 남은 채로 암전에 덮인다.
/// - 0~0.2 띠 scaleY 0 → 1 (easeOutCubic) · 0~0.35 반짝임 (0.05초 22% → 0.35초 0)
/// - 0.08~0.38 글자 알파 0 → 1, 크기 1.15 → 1, 오른쪽 60px → 0 (easeOutCubic)
/// - 0~0.3 시계 나타남 · 0~1.0 분침 −720° → 0°, 시침 −60° → 0° (easeOutQuad) · 점선 원 초당 20°
/// - 0~0.8 라인 빛 기둥 0 → 620 (easeOutCubic) · 0.25~0.4 캡슐 나타남 · 0.3~1.0 개수 0 → 전체 (easeOutCubic)
/// - 1.0~1.35 12시 강조 p = sin(π·진행도): 시계 1 + 0.05p, 흰 테두리 · 12시 점 0.9p, 글자 1 + 0.08p · 밝기 +45%p, 반짝임 +10%p
/// - 1.0~1.55 퍼지는 링 170 → 280 (easeOutCubic), 알파 90% → 0 · 1.0~1.6 빛 줄기
/// - 1.1 · 1.6 · 2.1~ 시간의 파문 고리 3개 (각 1.0초, 반지름 170 → 320 easeOutCubic, 한 줄 · 두께 3 → 1 선형, 판정 색 85% × (1 − 진행도)). 마지막 고리가 SettleSeconds(3.1초)에 끝난다
/// - 그 뒤(사라짐 없음, 12/3): 띠 · 글자 · 시계 · 캡슐 알파 1, 라인 빛 기둥 · 콤보 숫자도 흐려지지 않고 그대로, 바깥 점선 원만 계속 돈다
/// </summary>
public class ClearBannerTimeline
{
    /// <summary>시간의 파문 고리 수 · 첫 고리 시작 (초, 12시 강조 직후) · 고리 사이 간격 (초) · 한 고리 길이 (초)</summary>
    public const int RippleCount = 3;
    public const float RippleFirstStart = 1.1f;
    public const float RippleInterval = 0.5f;
    public const float RippleDuration = 1.0f;
    /// <summary>선 반지름 (px, 선 가운데 기준, 시계 가운데에서 퍼진다)</summary>
    public const float RippleStartRadius = 170f;
    public const float RippleEndRadius = 320f;
    /// <summary>선 두께 (px, 진행도에 따라 선형으로 가늘어진다. UIRingGraphic이 반지름과 상관없이 이 두께로 그린다)</summary>
    public const float RippleStartThickness = 3f;
    public const float RippleEndThickness = 1f;
    /// <summary>선 처음 알파</summary>
    public const float RippleMaxAlpha = 0.85f;

    /// <summary>고리 시작 · 끝 시각 비교에서 봐주는 float 반올림 오차 (초)</summary>
    public const float RippleTimeEpsilon = 1e-4f;

    /// <summary>
    /// 모든 움직임(마지막 고리)이 끝나 남은 모습으로 멈추는 시각 (초) = 마지막 고리 시작 2.1 + 1.0 = 3.1.
    /// 이 뒤로는 바깥 점선 원만 돈다. 판정 뒤 3.5초(연출 3.1초)에 암전이 시작되므로 암전 시작과 함께 끝난다
    /// </summary>
    public const float SettleSeconds = RippleFirstStart + RippleInterval * (RippleCount - 1) + RippleDuration;

    public const float BandDuration = 0.2f;
    public const float FlashPeakTime = 0.05f;
    public const float FlashEnd = 0.35f;
    public const float FlashPeak = 0.22f;
    public const float LogoStart = 0.08f;
    public const float LogoDuration = 0.3f;
    public const float LogoStartScale = 1.15f;
    public const float LogoStartOffsetX = 60f;
    public const float ClockFadeDuration = 0.3f;
    public const float HandsDuration = 1.0f;
    public const float MinuteStartAngle = -720f;
    public const float HourStartAngle = -60f;
    public const float DashesDegreesPerSecond = 20f;
    public const float PillarDuration = 0.8f;
    public const float PillarMaxHeight = 620f;
    public const float CapsuleFadeStart = 0.25f;
    public const float CapsuleFadeDuration = 0.15f;
    public const float CountStart = 0.3f;
    public const float CountEnd = 1.0f;
    public const float HighlightStart = 1.0f;
    public const float HighlightDuration = 0.35f;
    public const float BurstStart = 1.0f;
    public const float BurstDuration = 0.55f;
    public const float BurstEndScale = 280f / 170f;
    public const float ShineStart = 1.0f;
    public const float ShineDuration = 0.6f;

    /// <summary>숨김 상태 (Init · 재생 전)</summary>
    public static readonly ClearBannerFrame Hidden = new ClearBannerFrame
    {
        Visible = false, RootAlpha = 0f, LogoScale = 1f, ClockScale = 1f, BurstScale = 1f,
        MinuteAngle = MinuteStartAngle, HourAngle = HourStartAngle, PillarAlpha = 1f, ComboAlpha = -1f
    };

    /// <summary>연출 시작부터 t초 뒤 모습 (t &lt; 0이면 숨김, 끝 시각 없음: 결과 씬으로 바뀔 때까지 남는다). count = 끝에 보일 개수</summary>
    public ClearBannerFrame Evaluate(float t, int count)
    {
        if (t < 0f || float.IsNaN(t)) return Hidden;

        ClearBannerFrame f = Hidden;
        f.Visible = true;
        f.RootAlpha = 1f;

        f.BandScaleY = EaseOutCubic(Progress(t, 0f, BandDuration));

        // 반짝임: 0.05초에 22%까지 오르고 0.35초에 0
        if (t < FlashPeakTime) f.FlashAlpha = FlashPeak * t / FlashPeakTime;
        else if (t < FlashEnd) f.FlashAlpha = FlashPeak * (1f - (t - FlashPeakTime) / (FlashEnd - FlashPeakTime));

        // 12시 강조
        float p = 0f;
        if (t >= HighlightStart && t < HighlightStart + HighlightDuration)
            p = Mathf.Sin(Mathf.PI * (t - HighlightStart) / HighlightDuration);

        // 글자
        float logo = EaseOutCubic(Progress(t, LogoStart, LogoDuration));
        f.LogoAlpha = t < LogoStart ? 0f : logo;
        f.LogoScale = Mathf.Lerp(LogoStartScale, 1f, logo) * (1f + 0.08f * p);
        f.LogoOffsetX = LogoStartOffsetX * (1f - logo);
        f.LogoBright = 0.45f * p;
        f.FlashAlpha += 0.10f * p;

        // 빛 줄기
        if (t >= ShineStart && t < ShineStart + ShineDuration)
        {
            f.ShineVisible = true;
            f.ShineProgress = EaseInOutQuad(Progress(t, ShineStart, ShineDuration));
        }

        // 시계
        f.ClockAlpha = Progress(t, 0f, ClockFadeDuration);
        f.ClockScale = 1f + 0.05f * p;
        float hands = EaseOutQuad(Progress(t, 0f, HandsDuration));
        f.MinuteAngle = MinuteStartAngle * (1f - hands);
        f.HourAngle = HourStartAngle * (1f - hands);
        f.DashesAngle = DashesDegreesPerSecond * t;
        f.HighlightAlpha = 0.9f * p;
        f.TopDotAlpha = 0.9f * p;
        if (t >= BurstStart && t < BurstStart + BurstDuration)
        {
            float x = Progress(t, BurstStart, BurstDuration);
            f.BurstScale = Mathf.Lerp(1f, BurstEndScale, EaseOutCubic(x));
            f.BurstAlpha = 0.9f * (1f - x);
        }

        // 캡슐 · 개수
        f.CapsuleAlpha = Progress(t, CapsuleFadeStart, CapsuleFadeDuration);
        f.Count = CountAt(t, count);

        // 라인 빛 기둥 · 콤보
        f.PillarHeight = PillarMaxHeight * EaseOutCubic(Progress(t, 0f, PillarDuration));
        f.PillarAlpha = 1f;
        f.ComboAlpha = 1f;
        return f;
    }

    /// <summary>0.3~1.0초 개수 0 → count (easeOutCubic, 내림이라 정확히 1.0초에 count에 닿는다)</summary>
    public static int CountAt(float t, int count)
    {
        if (count <= 0) return 0;
        if (t >= CountEnd) return count;
        float e = EaseOutCubic(Progress(t, CountStart, CountEnd - CountStart));
        // 1.0초 바로 앞은 float 반올림으로 e가 1이 될 수 있어 전체 − 1까지만 둔다 (전체에는 정확히 1.0초에 닿는다)
        return Mathf.Min(count - 1, Mathf.FloorToInt(count * e));
    }

    /// <summary>index번째 고리(0부터)가 시작하는 연출 시각 (초) = 1.1 + 0.5 × index</summary>
    public static float RippleStart(int index) => RippleFirstStart + RippleInterval * index;

    /// <summary>
    /// index번째 고리의 t초(연출 시작 기준) 모습. 진행도 x = (t − 시작) / 1.0, 반지름 = Lerp(170, 320, easeOutCubic(x)),
    /// 두께 = Lerp(3, 1, x), 알파 0.85(1 − x). 시작 전 · 끝난 뒤(x ≥ 1)는 숨김
    /// </summary>
    public static ClearRipple RippleAt(int index, float t)
    {
        ClearRipple r = new ClearRipple { Radius = RippleStartRadius, Thickness = RippleStartThickness };
        if (index < 0 || index >= RippleCount || float.IsNaN(t)) return r;
        float start = RippleStart(index);
        if (t < start - RippleTimeEpsilon) return r;
        // 끝은 시각끼리 비교하고 반올림 오차를 봐준다 (1.1 + 1.0이 float로 2.1000001이 되어 2.1초에 끝난 고리가 남지 않게)
        float x = RippleDuration > 0f ? Mathf.Clamp01((t - start) / RippleDuration) : 1f;
        if (t >= start + RippleDuration - RippleTimeEpsilon || x >= 1f)
        {
            r.Progress = 1f;
            r.Radius = RippleEndRadius;
            r.Thickness = RippleEndThickness;
            return r;
        }
        r.Visible = true;
        r.Progress = x;
        r.Radius = Mathf.Lerp(RippleStartRadius, RippleEndRadius, EaseOutCubic(x));
        r.Thickness = Mathf.Lerp(RippleStartThickness, RippleEndThickness, x);
        r.Alpha = RippleMaxAlpha * (1f - x);
        return r;
    }

    /// <summary>t초에 보이는 고리 수</summary>
    public static int ActiveRippleCount(float t)
    {
        int n = 0;
        for (int i = 0; i < RippleCount; i++) if (RippleAt(i, t).Visible) n++;
        return n;
    }

    private static float Progress(float t, float start, float duration)
    {
        if (t <= start) return 0f;
        if (duration <= 0f) return 1f;
        return Mathf.Clamp01((t - start) / duration);
    }

    public static float EaseOutCubic(float x) { float y = 1f - x; return 1f - y * y * y; }

    public static float EaseOutQuad(float x) => 1f - (1f - x) * (1f - x);

    private static float EaseInOutQuad(float x) => x < 0.5f ? 2f * x * x : 1f - 2f * (1f - x) * (1f - x);
}
