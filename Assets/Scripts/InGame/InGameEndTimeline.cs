using UnityEngine;

/// <summary>한 순간의 진행 시계 반짝 모습 (InGameEndTimeline.EvaluateFlash 결과)</summary>
public struct InGameEndFlashFrame
{
    /// <summary>반짝 중이면 true (판정 뒤 0 ~ 0.4초, 모든 종류. FC/AP는 배너 뒤에서)</summary>
    public bool Visible;
    /// <summary>p = sin(π × 진행도) (0 → 1 → 0)</summary>
    public float Pulse;
    /// <summary>진행 호 빛 번짐 알파 (0.9p, 겹친 장마다 InGameEndTimeline.GlowLayerWeight를 곱한다)</summary>
    public float GlowAlpha;
    /// <summary>하늘색 링 반지름 (px, 96 → 140 OutCubic) · 알파 (0.9 → 0)</summary>
    public float RingRadius;
    public float RingAlpha;
    /// <summary>12시 네 갈래 별 크기 (px, 8 → 22 → 8) · 알파 (p)</summary>
    public float StarSize;
    public float StarAlpha;
    /// <summary>12시 흰 점 알파 (p, 지름 8 고정)</summary>
    public float DotAlpha;
    /// <summary>"100%" 글자 크기 (1 → 1.15 → 1)</summary>
    public float PercentScale;
}

/// <summary>
/// 곡 끝 → 결과 시간표 (12/3, 기획서 3-4 「곡 끝 → 결과」, 상수는 GameConstants.InGameEnd). MonoBehaviour가 아니어서 EditMode로 테스트한다.
/// 시간 t = 마지막 노트 판정 순간부터 지난 곡 시간(초) = InGameScene의 결과 대기 시간 (일시정지 · 카운트다운 중에는 곡 시간이 멈춰 같이 멈춘다).
/// - 모든 종류: 0 ~ 0.4 진행 시계 반짝 (호 빛 번짐 0.9p, 링 96 → 140 · 알파 0.9 → 0, 12시 별 8 → 22 → 8 + 흰 점, "100%" 1 → 1.15 → 1)
/// - FC/AP: 0초(판정 순간)에 ClearBanner · 소리도 같이 시작 (배너 시간 = t 그대로). 반짝은 배너 뒤(아래)에 그려진다
/// - 결과: 일반 3.0초 (암전 2.5초부터), FC/AP 4.0초 (암전 3.5초부터)
/// </summary>
public static class InGameEndTimeline
{
    /// <summary>숨김 상태 (반짝 전 · 끝난 뒤)</summary>
    public static readonly InGameEndFlashFrame Hidden = new InGameEndFlashFrame
    {
        Visible = false, RingRadius = GameConstants.InGameEnd.RingStartRadiusPx, StarSize = GameConstants.InGameEnd.StarMinSizePx, PercentScale = 1f
    };

    /// <summary>판정 뒤 t초의 반짝 모습 (모든 종류 같은 곡선, 0 ≤ t &lt; 0.4초만 보임)</summary>
    public static InGameEndFlashFrame EvaluateFlash(float t)
    {
        float duration = GameConstants.InGameEnd.FlashSeconds;
        if (t < 0f || t >= duration || float.IsNaN(t)) return Hidden;

        float x = Mathf.Clamp01(t / duration);
        float p = Mathf.Sin(Mathf.PI * x);
        InGameEndFlashFrame f = Hidden;
        f.Visible = true;
        f.Pulse = p;
        f.GlowAlpha = GameConstants.InGameEnd.ArcGlowPeakAlpha * p;
        f.RingRadius = Mathf.Lerp(GameConstants.InGameEnd.RingStartRadiusPx, GameConstants.InGameEnd.RingEndRadiusPx, EaseOutCubic(x));
        f.RingAlpha = GameConstants.InGameEnd.RingStartAlpha * (1f - x);
        f.StarSize = Mathf.Lerp(GameConstants.InGameEnd.StarMinSizePx, GameConstants.InGameEnd.StarMaxSizePx, p);
        f.StarAlpha = p;
        f.DotAlpha = p;
        f.PercentScale = Mathf.Lerp(1f, GameConstants.InGameEnd.PercentPeakScale, p);
        return f;
    }

    /// <summary>FC/AP 배너를 띄우는 종류인지 (None이면 배너 · 소리 없음)</summary>
    public static bool HasBanner(ClearType type) => type == ClearType.FullCombo || type == ClearType.AllPerfect;

    /// <summary>판정 뒤 결과 씬으로 바뀌는 시각 (초): 일반 3.0, FC/AP 4.0</summary>
    public static double ResultDelaySeconds(ClearType type)
    {
        return HasBanner(type) ? GameConstants.InGameEnd.ClearResultDelaySeconds : GameConstants.InGameEnd.NormalResultDelaySeconds;
    }

    /// <summary>판정 뒤 암전 로딩을 시작하는 시각 (초) = 결과 시각 − 열기 시간 0.5: 일반 2.5, FC/AP 3.5</summary>
    public static double FadeStartSeconds(ClearType type) => ResultDelaySeconds(type) - GameConstants.FadeLoading.OpenSeconds;

    /// <summary>ClearBanner에 넘기는 시간 (초): FC/AP면 판정 뒤 곡 시간 그대로 (판정 순간 0), 배너 없는 종류는 −1 (숨김)</summary>
    public static float BannerTime(ClearType type, double waited) => HasBanner(type) ? (float)waited : -1f;

    /// <summary>FC/AP 배너 · 소리를 시작할 때인지 (판정 순간 프레임에 한 번, 이미 냈으면 false)</summary>
    public static bool ShouldStartBanner(ClearType type, double waited, bool alreadyStarted)
    {
        return HasBanner(type) && !alreadyStarted && waited >= 0.0;
    }

    /// <summary>
    /// 빛 번짐 i번째 장(0 ~ ArcGlowLayerCount − 1)의 크기 배율: 호 반지름을 −(16 − 5)/2 ~ +(16 − 5)/2px로 고르게 옮긴 배율.
    /// 겹친 호 띠의 바깥 끝 ~ 안쪽 끝이 두께 16px가 된다.
    /// </summary>
    public static float GlowLayerScale(int index)
    {
        int count = GameConstants.InGameEnd.ArcGlowLayerCount;
        if (count <= 1) return 1f;
        float half = (GameConstants.InGameEnd.ArcGlowThicknessPx - GameConstants.InGameEnd.ArcThicknessPx) * 0.5f;
        float offset = Mathf.Lerp(-half, half, index / (float)(count - 1));
        return (GameConstants.InGameEnd.ArcRadiusPx + offset) / GameConstants.InGameEnd.ArcRadiusPx;
    }

    /// <summary>빛 번짐 i번째 장의 알파 배율: 가운데 1, 바깥으로 갈수록 줄어든다 (1 − |k| ÷ (반 + 1), 흐린 가장자리)</summary>
    public static float GlowLayerWeight(int index)
    {
        int count = GameConstants.InGameEnd.ArcGlowLayerCount;
        if (count <= 1) return 1f;
        float half = (count - 1) * 0.5f;
        return 1f - Mathf.Abs(index - half) / (half + 1f);
    }

    /// <summary>링 이미지(Fx_Ring) 표시 크기 (px) = 264 × 반지름 ÷ 122 (이미지의 링 두께 4px도 같은 배율이라 96 → 140에서 약 3.1 → 4.6px)</summary>
    public static float RingImageSize(float radius)
    {
        return GameConstants.InGameEnd.RingSpriteSizePx * radius / GameConstants.InGameEnd.RingSpriteRadiusPx;
    }

    /// <summary>별 갈래 이미지(Fx_Diamond) 크기: 길이 = 별 크기, 폭 = 길이 × 0.3 (이미지 여백을 빼고 마름모가 그 크기로 보이게)</summary>
    public static Vector2 StarArmImageSize(float starSize)
    {
        float scale = GameConstants.InGameEnd.StarSpriteSizePx / GameConstants.InGameEnd.StarSpriteDiamondPx;
        return new Vector2(starSize * GameConstants.InGameEnd.StarArmWidthRatio * scale, starSize * scale);
    }

    public static float EaseOutCubic(float x)
    {
        float y = 1f - Mathf.Clamp01(x);
        return 1f - y * y * y;
    }
}
