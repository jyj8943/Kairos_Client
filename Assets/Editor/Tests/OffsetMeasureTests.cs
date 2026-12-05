using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// 오프셋 측정 EditMode 테스트 (와이어프레임 27_Popup_OffsetMeasure).
/// - 계산(OffsetMeasureRules): 버림 · 중앙값 · 5ms 반올림 · ±200 자름 · 실패 기준, 권장값 = 중앙값 (지금 오프셋과 무관)
/// - 시각: 준비 4박 · 측정 구간 밖 입력 버림, 가장 가까운 박, 늦으면 +
/// - 부호: 판정 오프셋 +N이 노트를 N ms 늦추고, 늦게 누르는 사람이 권장값을 쓰면 같은 입력이 PERFECT 가운데로 온다 (TimingMap · NoteJudge)
/// - 상태 기계(OffsetMeasureFlow): 안내 → 준비 → 측정 → 결과, ESC 경로, 다시 측정
/// - DSP ↔ realtime 변환(DspClock): 곡 시계와 따로, 보간 · 다시 맞춤
/// - 화면 계산: 막대 x · 준비 점 · 진행률 · 문구
/// </summary>
public class OffsetMeasureTests
{
    private const double Interval = 0.5;
    private const double First = 100.0;

    /// <summary>측정 박 k(0부터)의 DSP 시각</summary>
    private static double MeasureBeat(int k) => First + (GameConstants.OffsetMeasure.ReadyBeats + k) * Interval;

    private static List<double> Repeat(double value, int count)
    {
        List<double> list = new List<double>();
        for (int i = 0; i < count; i++) list.Add(value);
        return list;
    }

    // ───── 상수 ─────

    [Test]
    public void Constants_MatchDesign()
    {
        Assert.AreEqual(Interval, OffsetMeasureRules.BeatInterval, 1e-12, "120 BPM = 0.5초 간격");
        Assert.AreEqual(24, OffsetMeasureRules.TotalBeats, "준비 4 + 측정 20");
        Assert.AreEqual(12, OffsetMeasureRules.ApproxSeconds, "약 12초");
        Assert.AreEqual(150.0, GameConstants.OffsetMeasure.DiscardMs);
        Assert.AreEqual(12, GameConstants.OffsetMeasure.MinValidCount);
        Assert.AreEqual(35.0, GameConstants.OffsetMeasure.MaxStdDevMs);
        Assert.AreEqual(0.5, GameConstants.OffsetMeasure.ResultDelaySeconds);
        Assert.IsTrue(GameConstants.Settings.MeasureOffsetAvailable, "설정 창 버튼이 \"오프셋 측정하기\"로 켜짐");
        Assert.AreEqual("준비 4박 + 측정 20박 · 120 BPM · 약 12초", OffsetMeasureRules.BuildGuideSummary());
    }

    // ───── 계산 ─────

    [Test]
    public void Calculate_DiscardsOutside150_UsesMedian_RoundsTo5()
    {
        // 유효 15개: 10 ~ 24 (중앙값 17) + 버릴 것 3개 (151, -200, 400)
        List<double> deltas = new List<double>();
        for (int i = 0; i < 15; i++) deltas.Add(10 + i);
        deltas.Add(151); deltas.Add(-200); deltas.Add(400);

        OffsetMeasureResult r = OffsetMeasureRules.Calculate(deltas, 0);
        Assert.AreEqual(18, r.PressCount, "누른 횟수 = 버린 것 포함");
        Assert.AreEqual(15, r.ValidCount, "±150 안");
        Assert.AreEqual(3, r.ExcludedCount);
        Assert.AreEqual(17.0, r.MedianMs, 1e-9, "중앙값 (버린 입력 빼고)");
        Assert.AreEqual(15, r.RecommendedMs, "17 → 5ms 반올림 15");
        Assert.AreEqual(OffsetMeasureOutcome.Apply, r.Outcome);
        Assert.AreEqual("유효 입력 15 / 18 (박에서 150ms 넘게 벗어난 3개 제외)", OffsetMeasureRules.BuildValidLine(r));
    }

    [Test]
    public void Calculate_Boundary150IsValid_EvenCountMedianAverages()
    {
        List<double> deltas = Repeat(150, 7);
        deltas.AddRange(Repeat(-150, 7));
        OffsetMeasureResult r = OffsetMeasureRules.Calculate(deltas, 0);
        Assert.AreEqual(14, r.ValidCount, "±150은 유효");
        Assert.AreEqual(0.0, r.MedianMs, 1e-9, "짝수 개 = 가운데 두 값 평균");
        Assert.AreEqual(OffsetMeasureOutcome.Fail, r.Outcome, "표준편차 150 > 35 → 실패");
    }

    [TestCase(12.0, 10)]
    [TestCase(12.5, 15)]
    [TestCase(-12.5, -15)]
    [TestCase(-12.4, -10)]
    [TestCase(2.4, 0)]
    [TestCase(197.6, 200)]
    [TestCase(260.0, 200)]
    [TestCase(-260.0, -200)]
    public void Recommend_RoundsAwayFromZeroAndClamps(double median, int expected)
    {
        Assert.AreEqual(expected, OffsetMeasureRules.Recommend(median));
    }

    [Test]
    public void Calculate_FailWhenFewerThan12Valid()
    {
        List<double> deltas = Repeat(20, 11);
        deltas.AddRange(Repeat(300, 9));
        OffsetMeasureResult r = OffsetMeasureRules.Calculate(deltas, 0);
        Assert.AreEqual(11, r.ValidCount);
        Assert.AreEqual(OffsetMeasureOutcome.Fail, r.Outcome, "유효 11개 < 12");

        deltas = Repeat(20, 12);
        Assert.AreEqual(OffsetMeasureOutcome.Apply, OffsetMeasureRules.Calculate(deltas, 0).Outcome, "유효 12개면 통과");
    }

    [Test]
    public void Calculate_FailWhenStdDevAbove35()
    {
        // ±35 번갈아 = 표준편차 35 (경계 통과), ±36 = 실패
        List<double> ok = new List<double>();
        List<double> bad = new List<double>();
        for (int i = 0; i < 20; i++)
        {
            ok.Add(i % 2 == 0 ? 35 : -35);
            bad.Add(i % 2 == 0 ? 36 : -36);
        }
        OffsetMeasureResult okResult = OffsetMeasureRules.Calculate(ok, 5);
        Assert.AreEqual(35.0, okResult.StdDevMs, 1e-9);
        Assert.AreNotEqual(OffsetMeasureOutcome.Fail, okResult.Outcome, "35는 통과");
        OffsetMeasureResult badResult = OffsetMeasureRules.Calculate(bad, 5);
        Assert.AreEqual(OffsetMeasureOutcome.Fail, badResult.Outcome, "36 > 35 실패");
        Assert.AreEqual("유효 입력 20 / 20 · 흩어짐 ±36ms", OffsetMeasureRules.BuildFailDetail(badResult));
    }

    /// <summary>권장값은 중앙값 그 자체: 측정 박에 지금 오프셋이 들어가지 않으므로 지금 값이 무엇이든 같은 권장값</summary>
    [Test]
    public void Recommended_IsMedianItself_NotCurrentPlusError()
    {
        List<double> deltas = new List<double>();
        for (int i = 0; i < 20; i++) deltas.Add(28 + (i % 5) * 2); // 28 ~ 36, 중앙값 32
        foreach (int current in new[] { -100, 0, 30, 50, 200 })
        {
            OffsetMeasureResult r = OffsetMeasureRules.Calculate(deltas, current);
            Assert.AreEqual(30, r.RecommendedMs, $"지금 {current}ms여도 권장 = 중앙값 32 → 30");
            Assert.AreEqual(current == 30 ? OffsetMeasureOutcome.Same : OffsetMeasureOutcome.Apply, r.Outcome, $"지금 {current}ms");
        }
    }

    // ───── 시각 ─────

    [Test]
    public void TryGetDeltaMs_NearestMeasureBeat_LateIsPositive_DiscardsReadyAndOutside()
    {
        Assert.IsFalse(OffsetMeasureRules.TryGetDeltaMs(First, First, out _), "준비 1박");
        Assert.IsFalse(OffsetMeasureRules.TryGetDeltaMs(First + 3 * Interval + 0.02, First, out _), "준비 4박 + 20ms");
        Assert.IsFalse(OffsetMeasureRules.TryGetDeltaMs(MeasureBeat(0) - 0.2501, First, out _), "첫 측정 박 − 반 박보다 앞");

        Assert.IsTrue(OffsetMeasureRules.TryGetDeltaMs(MeasureBeat(0) - 0.25, First, out double early), "측정 구간 시작");
        Assert.AreEqual(-250.0, early, 1e-6);
        Assert.IsTrue(OffsetMeasureRules.TryGetDeltaMs(MeasureBeat(3) + 0.030, First, out double late));
        Assert.AreEqual(30.0, late, 1e-6, "늦게 누르면 +");
        Assert.IsTrue(OffsetMeasureRules.TryGetDeltaMs(MeasureBeat(7) - 0.045, First, out double fast));
        Assert.AreEqual(-45.0, fast, 1e-6, "빠르게 누르면 −");
        Assert.IsTrue(OffsetMeasureRules.TryGetDeltaMs(MeasureBeat(19) + 0.4, First, out double afterLast), "마지막 박 + 0.4초 (구간 안, 마지막 박 기준)");
        Assert.AreEqual(400.0, afterLast, 1e-6);
        Assert.IsFalse(OffsetMeasureRules.TryGetDeltaMs(MeasureBeat(19) + 0.5, First, out _), "마지막 박 + 0.5초 = 결과");
    }

    // ───── 부호 · 판정 ─────

    /// <summary>판정 오프셋 +N이 노트 시각을 N ms 늦춘다 (InGameScene: TimingMap.FromChart(chart, 곡 offset + appliedOffsetMs))</summary>
    [Test]
    public void Sign_PositiveOffsetDelaysNotes()
    {
        TimingMap zero = TimingMap.Single(120f, 0);
        TimingMap plus = TimingMap.Single(120f, 30);
        for (int beat = 0; beat < 8; beat++)
            Assert.AreEqual(zero.BeatToSeconds(beat) + 0.030, plus.BeatToSeconds(beat), 1e-9, $"{beat}박: +30ms = 노트 30ms 늦게");
    }

    /// <summary>늦게 누르는 사람(+60ms 안팎) → 권장 + → 적용하면 같은 늦은 입력이 PERFECT 가운데로</summary>
    [Test]
    public void Sign_LatePlayer_RecommendPositive_ApplyCentersJudgement()
    {
        double[] jitter = { -8, 4, 0, 6, -3, 9, -6, 2, 5, -1, 3, -4, 7, 0, -2, 1, 8, -7, 4, -5 };
        List<double> measured = new List<double>();
        foreach (double j in jitter) measured.Add(60 + j);
        OffsetMeasureResult r = OffsetMeasureRules.Calculate(measured, 0);
        Assert.AreEqual(OffsetMeasureOutcome.Apply, r.Outcome);
        Assert.AreEqual(60, r.RecommendedMs, "늦게 눌렀다 → +60 권장");
        StringAssert.Contains("늦게 눌렀어요", OffsetMeasureRules.BuildResultLine(r));
        StringAssert.Contains("+60ms 권장", OffsetMeasureRules.BuildResultLine(r));

        // 같은 사람이 인게임에서 같은 습관(+60 안팎)으로 누른다: 오프셋 0과 권장값으로 판정을 비교
        double before = 0, after = 0;
        int perfectBefore = 0, perfectAfter = 0;
        for (int i = 0; i < jitter.Length; i++)
        {
            double beat = 4 + i;
            JudgeAt(0, beat, 60 + jitter[i], out double deltaBefore, out JudgeType typeBefore);
            JudgeAt(r.RecommendedMs, beat, 60 + jitter[i], out double deltaAfter, out JudgeType typeAfter);
            before += System.Math.Abs(deltaBefore);
            after += System.Math.Abs(deltaAfter);
            if (typeBefore == JudgeType.Perfect) perfectBefore++;
            if (typeAfter == JudgeType.Perfect) perfectAfter++;
        }
        before /= jitter.Length;
        after /= jitter.Length;
        Assert.AreEqual(60.0, before, 2.0, "오프셋 0: 평균 |차이| ≈ 60ms (늦음)");
        Assert.Less(after, 6.0, "권장값 적용: 평균 |차이| < 6ms (가운데)");
        Assert.AreEqual(0, perfectBefore, "오프셋 0이면 PERFECT(±40) 없음");
        Assert.AreEqual(jitter.Length, perfectAfter, "적용하면 모두 PERFECT");
    }

    [Test]
    public void Sign_EarlyPlayer_RecommendNegative()
    {
        OffsetMeasureResult r = OffsetMeasureRules.Calculate(Repeat(-23, 16), 0);
        Assert.AreEqual(-25, r.RecommendedMs, "-23 → -25");
        Assert.AreEqual("대체로 23ms 빠르게 눌렀어요  →  판정 오프셋 -25ms 권장", OffsetMeasureRules.BuildResultLine(r));
        JudgeAt(r.RecommendedMs, 4, -23, out double delta, out JudgeType type);
        Assert.AreEqual(2.0, delta, 1e-6, "-25 적용 → -23ms 입력이 +2ms");
        Assert.AreEqual(JudgeType.Perfect, type);
    }

    /// <summary>오프셋 offsetMs인 120 BPM 숏노트 한 개(beat)를 원래 박 + lateMs에 눌러 판정한다 (곡 offset 0)</summary>
    private static void JudgeAt(int offsetMs, double beat, double lateMs, out double deltaMs, out JudgeType type)
    {
        TimingMap timing = TimingMap.Single(120f, offsetMs);
        double beatTime = TimingMap.Single(120f, 0).BeatToSeconds(beat);
        NoteJudge judge = new NoteJudge(new[] { new PlayNote(0, timing.BeatToSeconds(beat)) }, GameConstants.Editor.LaneCount,
            new JudgeWindows(GameConstants.Play.DefaultPerfectMs, GameConstants.Play.DefaultGreatMs, GameConstants.Play.DefaultGoodMs, GameConstants.Play.DefaultMissMs));
        Assert.IsTrue(judge.TryHit(0, beatTime + lateMs / 1000.0, out JudgeResult result), "판정됨");
        deltaMs = result.DeltaMs;
        type = result.Type;
    }

    // ───── 상태 기계 ─────

    [Test]
    public void Flow_GuideReadyMeasureResult()
    {
        OffsetMeasureFlow flow = new OffsetMeasureFlow();
        Assert.AreEqual(OffsetMeasureState.Closed, flow.State);
        flow.Open();
        Assert.AreEqual(OffsetMeasureState.Guide, flow.State);
        Assert.IsFalse(flow.Press(10, out _), "안내에서 입력 안 받음");

        Assert.IsTrue(flow.Start(99.7, 0));
        Assert.AreEqual(OffsetMeasureState.Ready, flow.State);
        Assert.AreEqual(First, flow.FirstBeatDsp, 1e-9, "첫 박 = 지금 + 0.3초");
        double f = flow.FirstBeatDsp;
        double Beat(int k) => f + (GameConstants.OffsetMeasure.ReadyBeats + k) * Interval;

        Assert.IsFalse(flow.Press(f + 0.01, out _), "준비 1박 입력 버림");
        Assert.IsFalse(flow.Tick(Beat(0) - 0.26), "반 박 전까지 준비");
        Assert.IsTrue(flow.Tick(Beat(0) - 0.25), "측정 구간 시작 = 측정");
        Assert.AreEqual(OffsetMeasureState.Measuring, flow.State);

        for (int k = 0; k < 15; k++) Assert.IsTrue(flow.Press(Beat(k) + 0.012, out _), $"측정 박 {k}");
        Assert.AreEqual(15, flow.PressCount);
        Assert.IsFalse(flow.Tick(Beat(19) + 0.49), "마지막 박 + 0.49초는 아직 측정");
        Assert.IsTrue(flow.Tick(Beat(19) + 0.5), "마지막 박 + 0.5초 = 결과 (20번 다 안 눌러도)");
        Assert.AreEqual(OffsetMeasureState.Result, flow.State);
        Assert.AreEqual(10, flow.Result.RecommendedMs, "12ms → 10");
        Assert.AreEqual(15, flow.Result.ValidCount);
        Assert.IsFalse(flow.Press(Beat(19) + 0.6, out _), "결과에서 입력 안 받음");

        // 다시 측정: 비우고 준비로
        Assert.IsTrue(flow.Start(200, 10));
        Assert.AreEqual(OffsetMeasureState.Ready, flow.State);
        Assert.AreEqual(0, flow.PressCount);
    }

    [Test]
    public void Flow_CancelPaths()
    {
        OffsetMeasureFlow flow = new OffsetMeasureFlow();
        flow.Open();
        flow.Start(0, 0);
        Assert.AreEqual(OffsetMeasureState.Guide, flow.Cancel(), "준비 ESC → 안내");

        flow.Start(0, 0);
        flow.Tick(OffsetMeasureRules.MeasureStartDsp(flow.FirstBeatDsp));
        flow.Press(OffsetMeasureRules.FirstMeasureBeatDsp(flow.FirstBeatDsp), out _);
        Assert.AreEqual(OffsetMeasureState.Guide, flow.Cancel(), "측정 ESC → 안내");
        Assert.AreEqual(0, flow.PressCount, "모은 입력 비움");
        Assert.AreEqual(OffsetMeasureState.Closed, flow.Cancel(), "안내 ESC → 닫힘");

        flow.Open();
        flow.Start(0, 0);
        Assert.IsTrue(flow.Tick(1000), "멈췄다 돌아와 구간 끝을 지났으면 바로 결과");
        Assert.AreEqual(OffsetMeasureState.Result, flow.State);
        Assert.AreEqual(OffsetMeasureOutcome.Fail, flow.Result.Outcome, "입력 0개 = 실패");
        Assert.AreEqual(OffsetMeasureState.Closed, flow.Cancel(), "결과 ESC → 닫힘");
        Assert.IsFalse(flow.Start(0, 0), "닫힌 뒤 시작 안 됨");
    }

    // ───── DSP ↔ realtime ─────

    [Test]
    public void DspClock_InterpolatesAndResyncs()
    {
        DspClock clock = new DspClock();
        clock.Tick(50.0, 10.0);
        Assert.AreEqual(50.0, clock.DspAtRealtime(10.0), 1e-9);
        Assert.AreEqual(50.25, clock.DspAtRealtime(10.25), 1e-9, "realtime 차이만큼 앞으로");
        Assert.AreEqual(10.25, clock.RealtimeAtDsp(50.25), 1e-9, "반대 변환");

        // dspTime이 같은 값이면 기준점 유지 (보간)
        clock.Tick(50.0, 10.01);
        Assert.AreEqual(50.02, clock.DspAtRealtime(10.02), 1e-9);

        // 작은 차이(10ms)는 20%만 맞춘다
        clock.Tick(50.03, 10.02);
        Assert.AreEqual(50.02 + 0.01 * MusicClock.SoftCorrectionRate, clock.DspAtRealtime(10.02), 1e-9);

        // 큰 차이(> 50ms)는 바로 맞춘다
        clock.Tick(51.0, 10.03);
        Assert.AreEqual(51.0, clock.DspAtRealtime(10.03), 1e-9);
    }

    [Test]
    public void DspClock_IndependentOfMusicClockPause()
    {
        MusicClock music = new MusicClock();
        DspClock dsp = new DspClock();
        music.Schedule(10.1, 0, 10.0, 5.0);
        music.Tick(11.0, 5.9);
        dsp.Tick(11.0, 5.9);
        music.Pause(11.0, 5.9);
        double songAtPause = music.SongTime;

        // 일시정지 중에도 DSP 변환은 실제 시간으로 흐르고, 곡 시간은 그대로
        music.Tick(13.0, 7.9);
        dsp.Tick(13.0, 7.9);
        Assert.AreEqual(songAtPause, music.GetSongTimeAtRealtime(8.0), 1e-9, "곡 시계는 멈춤");
        Assert.AreEqual(13.1, dsp.DspAtRealtime(8.0), 1e-9, "DSP 변환은 실제 시간");
    }

    // ───── 화면 계산 · 문구 ─────

    [Test]
    public void Screen_BarXReadyDotsProgress()
    {
        Assert.AreEqual(0f, OffsetMeasureRules.BarX(0), 1e-4);
        Assert.AreEqual(320f, OffsetMeasureRules.BarX(150), 1e-4, "+150 = 오른쪽 끝 (느림)");
        Assert.AreEqual(-320f, OffsetMeasureRules.BarX(-150), 1e-4, "-150 = 왼쪽 끝 (빠름)");
        Assert.AreEqual(320f, OffsetMeasureRules.BarX(400), 1e-4, "밖은 끝으로 자름");
        Assert.AreEqual(320f / 150f * 20f * 2f, OffsetMeasureRules.BarX(20) * 2f, 1e-3, "±20 초록 칸 폭");
        Assert.IsTrue(OffsetMeasureRules.IsOnBar(150));
        Assert.IsFalse(OffsetMeasureRules.IsOnBar(150.1), "±150 밖은 찍지 않음");

        Assert.AreEqual(0, OffsetMeasureRules.ReadyBeatsPassed(First - 0.01, First));
        Assert.AreEqual(1, OffsetMeasureRules.ReadyBeatsPassed(First, First));
        Assert.AreEqual(2, OffsetMeasureRules.ReadyBeatsPassed(First + 0.5, First));
        Assert.AreEqual(4, OffsetMeasureRules.ReadyBeatsPassed(First + 10, First), "4에서 멈춤");

        double start = OffsetMeasureRules.MeasureStartDsp(First);
        double end = OffsetMeasureRules.MeasureEndDsp(First);
        Assert.AreEqual(0f, OffsetMeasureRules.MeasureProgress(start - 1, First));
        Assert.AreEqual(0.5f, OffsetMeasureRules.MeasureProgress((start + end) / 2, First), 1e-5, "시간 비율로 일정하게");
        Assert.AreEqual(1f, OffsetMeasureRules.MeasureProgress(end + 1, First));

        Assert.AreEqual(0f, OffsetMeasureRules.DotAngle(0, 20));
        Assert.AreEqual(-90f, OffsetMeasureRules.DotAngle(5, 20), 1e-4, "5번째 점 = 3시");
    }

    /// <summary>오프셋 측정은 인게임에서만 막는다 (타이틀 · 곡 선택 · 결과 · 에디터는 켜짐)</summary>
    [Test]
    public void BlockedScene_InGameOnly()
    {
        Assert.IsTrue(OffsetMeasureRules.IsBlockedScene(GameConstants.Scenes.InGame), "인게임");
        Assert.IsFalse(OffsetMeasureRules.IsBlockedScene(GameConstants.Scenes.Title), "타이틀");
        Assert.IsFalse(OffsetMeasureRules.IsBlockedScene(GameConstants.Scenes.SongSelect), "곡 선택");
        Assert.IsFalse(OffsetMeasureRules.IsBlockedScene(GameConstants.Scenes.Result), "결과");
        Assert.IsFalse(OffsetMeasureRules.IsBlockedScene(GameConstants.Scenes.Editor), "에디터");
        Assert.IsFalse(OffsetMeasureRules.IsBlockedScene(null), "씬 없음");
        Assert.AreNotEqual(GameConstants.Settings.MeasureOffsetDescription, GameConstants.Settings.MeasureOffsetInGameDescription, "인게임 설명은 평소 설명과 다름");
        Assert.AreNotEqual(GameConstants.Settings.MeasureOffsetLabel, GameConstants.Settings.MeasureOffsetInGameLabel, "인게임 라벨은 평소 라벨과 다름");
    }

    [Test]
    public void Texts_FormatLikeWireframe()
    {
        Assert.AreEqual("+10ms", OffsetMeasureRules.FormatValue(10));
        Assert.AreEqual("±0ms", OffsetMeasureRules.FormatValue(0));
        Assert.AreEqual("-15ms", OffsetMeasureRules.FormatValue(-15));

        OffsetMeasureResult late = new OffsetMeasureResult(20, 19, 12.0, 8, 10, 0, OffsetMeasureOutcome.Apply);
        Assert.AreEqual("대체로 12ms 늦게 눌렀어요  →  판정 오프셋 +10ms 권장", OffsetMeasureRules.BuildResultLine(late));
        Assert.AreEqual("유효 입력 19 / 20 (박에서 150ms 넘게 벗어난 1개 제외)", OffsetMeasureRules.BuildValidLine(late));

        OffsetMeasureResult onBeat = new OffsetMeasureResult(20, 20, 0.4, 8, 0, 10, OffsetMeasureOutcome.Apply);
        Assert.AreEqual("대체로 박에 맞춰 눌렀어요  →  판정 오프셋 ±0ms 권장", OffsetMeasureRules.BuildResultLine(onBeat));
        Assert.AreEqual("유효 입력 20 / 20", OffsetMeasureRules.BuildValidLine(onBeat));
    }
}
