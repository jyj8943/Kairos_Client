using System;
using System.Collections.Generic;

/// <summary>오프셋 측정 결과 종류 (04 적용 / 05 지금 설정이 맞음 / 06 다시 측정)</summary>
public enum OffsetMeasureOutcome
{
    Apply,
    Same,
    Fail
}

/// <summary>
/// 오프셋 측정 결과 한 번 (OffsetMeasureRules.Calculate).
/// </summary>
public readonly struct OffsetMeasureResult
{
    /// <summary>측정 구간에서 누른 횟수 (버린 입력 포함) = "유효 입력 a / b"의 b</summary>
    public readonly int PressCount;
    /// <summary>±DiscardMs 안 입력 수 = a</summary>
    public readonly int ValidCount;
    /// <summary>유효 입력의 중앙값 (ms, 반올림 전, 늦으면 +). 유효 입력이 없으면 0</summary>
    public readonly double MedianMs;
    /// <summary>유효 입력의 표준편차 (ms, 모집단). 유효 입력이 없으면 0</summary>
    public readonly double StdDevMs;
    /// <summary>권장 판정 오프셋 (ms) = 중앙값을 5ms로 반올림하고 ±200으로 자른 값</summary>
    public readonly int RecommendedMs;
    /// <summary>측정할 때의 판정 오프셋 (ms)</summary>
    public readonly int CurrentOffsetMs;
    public readonly OffsetMeasureOutcome Outcome;

    /// <summary>버린 입력 수 = b − a</summary>
    public int ExcludedCount => PressCount - ValidCount;

    public OffsetMeasureResult(int pressCount, int validCount, double medianMs, double stdDevMs, int recommendedMs, int currentOffsetMs, OffsetMeasureOutcome outcome)
    {
        PressCount = pressCount;
        ValidCount = validCount;
        MedianMs = medianMs;
        StdDevMs = stdDevMs;
        RecommendedMs = recommendedMs;
        CurrentOffsetMs = currentOffsetMs;
        Outcome = outcome;
    }
}

/// <summary>
/// 오프셋 측정 계산 · 시각 규칙 (순수 함수, EditMode 테스트). 값은 GameConstants.OffsetMeasure.
/// - 박 시각: 첫 박(준비 1박) DSP 시각부터 60/BPM 간격. 준비 ReadyBeats박 뒤 측정 MeasureBeats박.
/// - 측정 구간: 첫 측정 박 − 반 박 ~ 마지막 측정 박 + ResultDelaySeconds. 이 밖(준비 4박 동안 포함)의 입력은 버린다.
/// - 차이(ms) = 누른 시각 − 가장 가까운 측정 박 시각 (늦게 누르면 +). 박과 입력 모두 DSP 시각 기준이다.
/// - 계산: ±DiscardMs 밖 버림 → 중앙값 → 5ms 반올림(0에서 먼 쪽) → ±200 자름 = 권장값.
///   권장값은 중앙값 그 자체다: 측정 박에는 지금 판정 오프셋이 들어가지 않으므로 "지금 값 + 오차"가 아니다.
/// - 부호: 판정 오프셋 +N은 노트 시각을 N ms 늦춘다 (TimingMap offsetMs에 더해짐). 늦게 누르는 사람(+차이)이 +N을 쓰면 같은 늦은 입력이 노트 가운데에 온다.
/// - 실패: 유효 입력이 MinValidCount개 미만이거나 표준편차가 MaxStdDevMs보다 크면.
/// </summary>
public static class OffsetMeasureRules
{
    /// <summary>박 간격 (초)</summary>
    public static double BeatInterval => 60.0 / GameConstants.OffsetMeasure.Bpm;

    /// <summary>예약하는 박 전체 수 (준비 + 측정)</summary>
    public static int TotalBeats => GameConstants.OffsetMeasure.ReadyBeats + GameConstants.OffsetMeasure.MeasureBeats;

    /// <summary>안내 문구의 "약 N초" (준비 + 측정 박 시간, 반올림)</summary>
    public static int ApproxSeconds => (int)Math.Round(TotalBeats * BeatInterval, MidpointRounding.AwayFromZero);

    /// <summary>index번째 박의 DSP 시각 (0 = 준비 1박, ReadyBeats = 첫 측정 박)</summary>
    public static double BeatDsp(double firstBeatDsp, int index) => firstBeatDsp + index * BeatInterval;

    /// <summary>첫 측정 박 DSP 시각</summary>
    public static double FirstMeasureBeatDsp(double firstBeatDsp) => BeatDsp(firstBeatDsp, GameConstants.OffsetMeasure.ReadyBeats);

    /// <summary>마지막 측정 박 DSP 시각</summary>
    public static double LastMeasureBeatDsp(double firstBeatDsp) => BeatDsp(firstBeatDsp, TotalBeats - 1);

    /// <summary>측정 구간 시작 (첫 측정 박 − 반 박). 이때 준비 화면에서 측정 화면으로 바뀐다</summary>
    public static double MeasureStartDsp(double firstBeatDsp) => FirstMeasureBeatDsp(firstBeatDsp) - BeatInterval * 0.5;

    /// <summary>측정 구간 끝 (마지막 측정 박 + ResultDelaySeconds). 이때 결과로 넘어간다</summary>
    public static double MeasureEndDsp(double firstBeatDsp) => LastMeasureBeatDsp(firstBeatDsp) + GameConstants.OffsetMeasure.ResultDelaySeconds;

    /// <summary>
    /// 입력 DSP 시각을 가장 가까운 측정 박과의 차이(ms, 늦으면 +)로 바꾼다. 측정 구간 밖이면 false (준비 4박 동안 · 결과 뒤 입력은 버린다).
    /// </summary>
    public static bool TryGetDeltaMs(double inputDsp, double firstBeatDsp, out double deltaMs)
    {
        deltaMs = 0;
        if (inputDsp < MeasureStartDsp(firstBeatDsp) || inputDsp >= MeasureEndDsp(firstBeatDsp)) return false;

        double first = FirstMeasureBeatDsp(firstBeatDsp);
        int index = (int)Math.Round((inputDsp - first) / BeatInterval, MidpointRounding.AwayFromZero);
        index = Math.Max(0, Math.Min(GameConstants.OffsetMeasure.MeasureBeats - 1, index));
        deltaMs = (inputDsp - (first + index * BeatInterval)) * 1000.0;
        return true;
    }

    /// <summary>차이가 ±DiscardMs 안이면 true (유효 입력)</summary>
    public static bool IsValid(double deltaMs) => Math.Abs(deltaMs) <= GameConstants.OffsetMeasure.DiscardMs;

    /// <summary>중앙값 (짝수 개면 가운데 두 값의 평균). 비었으면 0</summary>
    public static double Median(IReadOnlyList<double> values)
    {
        if (values == null || values.Count == 0) return 0;
        List<double> sorted = new List<double>(values);
        sorted.Sort();
        int mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) * 0.5;
    }

    /// <summary>표준편차 (모집단). 비었으면 0</summary>
    public static double StdDev(IReadOnlyList<double> values)
    {
        if (values == null || values.Count == 0) return 0;
        double mean = 0;
        for (int i = 0; i < values.Count; i++) mean += values[i];
        mean /= values.Count;
        double sum = 0;
        for (int i = 0; i < values.Count; i++) sum += (values[i] - mean) * (values[i] - mean);
        return Math.Sqrt(sum / values.Count);
    }

    /// <summary>권장값 = 중앙값을 5ms 단위로 반올림(.5는 0에서 먼 쪽)하고 판정 오프셋 범위(±200)로 자른 값</summary>
    public static int Recommend(double medianMs)
    {
        int step = GameConstants.OffsetMeasure.RoundStepMs;
        int rounded = (int)Math.Round(medianMs / step, MidpointRounding.AwayFromZero) * step;
        return Math.Max(GameConstants.Settings.MinOffsetMs, Math.Min(GameConstants.Settings.MaxOffsetMs, rounded));
    }

    /// <summary>
    /// 측정 구간에서 받은 차이 목록(버릴 입력 포함)으로 결과를 낸다. 권장값은 지금 오프셋과 상관없이 중앙값으로만 정하고,
    /// 지금 오프셋은 "같음" 판단에만 쓴다.
    /// </summary>
    public static OffsetMeasureResult Calculate(IReadOnlyList<double> deltasMs, int currentOffsetMs)
    {
        List<double> valid = new List<double>();
        int pressCount = deltasMs != null ? deltasMs.Count : 0;
        for (int i = 0; i < pressCount; i++)
        {
            if (IsValid(deltasMs[i])) valid.Add(deltasMs[i]);
        }

        double median = Median(valid);
        double stdDev = StdDev(valid);
        int recommended = Recommend(median);

        OffsetMeasureOutcome outcome;
        if (valid.Count < GameConstants.OffsetMeasure.MinValidCount || stdDev > GameConstants.OffsetMeasure.MaxStdDevMs) outcome = OffsetMeasureOutcome.Fail;
        else if (recommended == currentOffsetMs) outcome = OffsetMeasureOutcome.Same;
        else outcome = OffsetMeasureOutcome.Apply;

        return new OffsetMeasureResult(pressCount, valid.Count, median, stdDev, recommended, currentOffsetMs, outcome);
    }

    // ───── 여는 곳 ─────

    /// <summary>
    /// 이 씬에서 오프셋 측정을 막으면 true (인게임만, 일반 · 테스트 플레이 모두).
    /// 판정 오프셋은 바꾸면 재시작해야 적용돼 판 중간 측정은 의미가 적고, 측정 키(라인 키) · 박 소리 예약 · 노래 줄임이
    /// 일시정지 중 판정 입력 · 인게임 예약 효과음 · 노래 상태와 서로 얽혀서 막는다. 판정 오프셋 ± 직접 조절은 막지 않는다.
    /// </summary>
    /// <param name="sceneName">지금 씬 이름 (GameConstants.Scenes)</param>
    public static bool IsBlockedScene(string sceneName) => sceneName == GameConstants.Scenes.InGame;

    // ───── 화면 ─────

    /// <summary>차이가 막대 안(±BarRangeMs)이면 true. 밖이면 점을 찍지 않는다</summary>
    public static bool IsOnBar(double deltaMs) => Math.Abs(deltaMs) <= GameConstants.OffsetMeasure.BarRangeMs;

    /// <summary>막대 가운데(0)에서 점까지 가로 거리 (px, 빠르면 −, 늦으면 +). 막대 밖 값은 끝으로 자른다</summary>
    public static float BarX(double deltaMs)
    {
        double range = GameConstants.OffsetMeasure.BarRangeMs;
        double clamped = Math.Max(-range, Math.Min(range, deltaMs));
        return (float)(clamped / range * GameConstants.OffsetMeasure.BarWidth * 0.5);
    }

    /// <summary>측정 시계 진행률 0~1 (측정 구간 시간 비율, 박과 상관없이 일정하게)</summary>
    public static float MeasureProgress(double dspNow, double firstBeatDsp)
    {
        double start = MeasureStartDsp(firstBeatDsp);
        double end = MeasureEndDsp(firstBeatDsp);
        double ratio = (dspNow - start) / (end - start);
        return (float)Math.Max(0, Math.Min(1, ratio));
    }

    /// <summary>지금까지 울린 준비 박 수 (0 ~ ReadyBeats)</summary>
    public static int ReadyBeatsPassed(double dspNow, double firstBeatDsp)
    {
        if (dspNow < firstBeatDsp) return 0;
        int passed = (int)Math.Floor((dspNow - firstBeatDsp) / BeatInterval + 1e-9) + 1;
        return Math.Min(GameConstants.OffsetMeasure.ReadyBeats, passed);
    }

    /// <summary>둘레 점 index의 각도 (도, 12시 = 0, 시계 방향으로 −). UI 회전 z와 같은 부호</summary>
    public static float DotAngle(int index, int count) => count > 0 ? -360f * index / count : 0f;

    /// <summary>값 표시: 양수 "+10ms", 0 "±0ms", 음수 "-10ms"</summary>
    public static string FormatValue(int ms)
    {
        if (ms > 0) return string.Format(GameConstants.OffsetMeasure.ValuePositiveFormat, ms);
        if (ms < 0) return string.Format(GameConstants.OffsetMeasure.ValueNegativeFormat, -ms);
        return GameConstants.OffsetMeasure.ValueZeroText;
    }

    /// <summary>"대체로 12ms 늦게 눌렀어요 → 판정 오프셋 +10ms 권장" (중앙값은 반올림 전 값을 정수 ms로)</summary>
    public static string BuildResultLine(in OffsetMeasureResult result)
    {
        int shown = (int)Math.Round(Math.Abs(result.MedianMs), MidpointRounding.AwayFromZero);
        string value = FormatValue(result.RecommendedMs);
        if (shown == 0) return string.Format(GameConstants.OffsetMeasure.ResultOnBeatFormat, value);
        return string.Format(result.MedianMs > 0 ? GameConstants.OffsetMeasure.ResultLateFormat : GameConstants.OffsetMeasure.ResultEarlyFormat, shown, value);
    }

    /// <summary>"유효 입력 19 / 20 (박에서 150ms 넘게 벗어난 1개 제외)". 버린 입력이 없으면 "유효 입력 20 / 20"</summary>
    public static string BuildValidLine(in OffsetMeasureResult result)
    {
        if (result.ExcludedCount <= 0) return string.Format(GameConstants.OffsetMeasure.ResultValidFormat, result.ValidCount, result.PressCount);
        return string.Format(GameConstants.OffsetMeasure.ResultValidExcludedFormat, result.ValidCount, result.PressCount,
            (int)GameConstants.OffsetMeasure.DiscardMs, result.ExcludedCount);
    }

    /// <summary>"유효 입력 12 / 20 · 흩어짐 ±58ms"</summary>
    public static string BuildFailDetail(in OffsetMeasureResult result)
    {
        int spread = (int)Math.Round(result.StdDevMs, MidpointRounding.AwayFromZero);
        return string.Format(GameConstants.OffsetMeasure.ResultFailDetailFormat, result.ValidCount, result.PressCount, spread);
    }

    /// <summary>"준비 4박 + 측정 20박 · 120 BPM · 약 12초"</summary>
    public static string BuildGuideSummary()
    {
        return string.Format(GameConstants.OffsetMeasure.GuideSummaryFormat, GameConstants.OffsetMeasure.ReadyBeats,
            GameConstants.OffsetMeasure.MeasureBeats, (int)GameConstants.OffsetMeasure.Bpm, ApproxSeconds);
    }
}
