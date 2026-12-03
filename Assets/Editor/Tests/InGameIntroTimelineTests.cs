using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 인게임 입장 연출 시간표 (12/3, InGameIntroTimeline) EditMode 확인.
/// 1. 시각별 값 (0 · 0.3 · 0.6 · 0.9 · 1.3초): 0초에 모두 숨김, 1.3초에 모두 최종 상태 (= End)
/// 2. 요소별 시작 · 끝 시각 (기어 0~0.3, 판정선 0.1~0.4, 틀 0.15~0.5, 키 0.3~0.6, 판정선 마름모 0.45~0.65)
/// 3. 라인 마름모 0.05초 간격 · 카드 0.08초 간격 · 눈금 0.03초 간격, 눈금 fill (사이 가운데에서 자름)
/// 4. 바늘 한 바퀴 (InOutCubic, 끝나면 0°) · 판정선 마름모 넘침 (1보다 커졌다 1로)
/// 5. 메트로놈 펄스: 클릭 시각부터 0.3초, 마름모 1 → 1.25 → 1, 테두리 1 → 1.9 · 알파 1 → 0, 클릭 없으면 펄스 없음
/// </summary>
public class InGameIntroTimelineTests
{
    private const float Eps = 1e-4f;

    // ───── 1. 시각별 값 ─────

    [Test]
    public void Frames_ZeroHiddenEndFinal()
    {
        InGameIntroFrame zero = InGameIntroTimeline.Evaluate(0f);
        Assert.AreEqual(0f, zero.GearScaleY, Eps, "기어 세로 0");
        Assert.AreEqual(0f, zero.GearAlpha, Eps);
        Assert.AreEqual(0f, zero.JudgeLineWidth, Eps, "판정선 폭 0");
        Assert.AreEqual(0f, zero.SideFrameScaleY, Eps, "틀 세로 0");
        Assert.AreEqual(0f, zero.KeyAlpha, Eps);
        Assert.AreEqual(GameConstants.InGameIntro.KeyRisePx, zero.KeyOffsetPx, Eps, "키 받침 아래 40px");
        Assert.AreEqual(0f, zero.JudgeDiamondAlpha, Eps);
        Assert.AreEqual(0, zero.TickCount);
        Assert.AreEqual(0f, zero.HandAngle, Eps);
        for (int lane = 0; lane < 4; lane++) Assert.AreEqual(0f, InGameIntroTimeline.KeyDiamondAlpha(0f, lane), Eps);
        for (int card = 0; card < 3; card++) Assert.AreEqual(0f, InGameIntroTimeline.CardProgress(0f, card), Eps);

        InGameIntroFrame end = InGameIntroTimeline.Evaluate(GameConstants.InGameIntro.TotalSeconds);
        InGameIntroFrame final = InGameIntroTimeline.End;
        Assert.AreEqual(final, end, "1.3초 = 최종 상태");
        Assert.AreEqual(1f, end.GearScaleY); Assert.AreEqual(1f, end.GearAlpha); Assert.AreEqual(1f, end.JudgeLineWidth);
        Assert.AreEqual(1f, end.SideFrameScaleY); Assert.AreEqual(1f, end.KeyAlpha); Assert.AreEqual(0f, end.KeyOffsetPx);
        Assert.AreEqual(1f, end.JudgeDiamondScale); Assert.AreEqual(1f, end.JudgeDiamondAlpha);
        Assert.AreEqual(12, end.TickCount); Assert.AreEqual(0f, end.HandAngle);
        for (int lane = 0; lane < 4; lane++) Assert.AreEqual(1f, InGameIntroTimeline.KeyDiamondAlpha(1.3f, lane));
        for (int card = 0; card < 3; card++) Assert.AreEqual(1f, InGameIntroTimeline.CardProgress(1.3f, card));

        // 시각별 표 (확인 로그)
        System.Text.StringBuilder log = new System.Text.StringBuilder("[InGameIntroTest] 시각별 값\n| 초 | 기어 세로·알파 | 판정선 폭 | 틀 세로 | 키 오프셋·알파 | 키 마름모 0~3 | 판정선 마름모 크기·알파 | 카드 0~2 | 눈금 | 바늘 |\n|---|---|---|---|---|---|---|---|---|---|\n");
        foreach (float t in new[] { 0f, 0.3f, 0.6f, 0.9f, 1.3f })
        {
            InGameIntroFrame f = InGameIntroTimeline.Evaluate(t);
            log.Append($"| {t:0.0} | {f.GearScaleY:0.00}·{f.GearAlpha:0.00} | {f.JudgeLineWidth:0.00} | {f.SideFrameScaleY:0.00} | {f.KeyOffsetPx:0.0}px·{f.KeyAlpha:0.00} | ");
            for (int lane = 0; lane < 4; lane++) log.Append($"{InGameIntroTimeline.KeyDiamondAlpha(t, lane):0.00} ");
            log.Append($"| {f.JudgeDiamondScale:0.00}·{f.JudgeDiamondAlpha:0.00} | ");
            for (int card = 0; card < 3; card++) log.Append($"{InGameIntroTimeline.CardProgress(t, card):0.00} ");
            log.Append($"| {f.TickCount} | {f.HandAngle:0.0}° |\n");
        }
        Debug.Log(log.ToString());
    }

    // ───── 2. 요소별 시작 · 끝 ─────

    [TestCase(0.3f, 1f, 1f, 0.875f, 0.784f, 0f)]
    [TestCase(0.6f, 1f, 1f, 1f, 1f, 1f)]
    public void Frames_ElementWindows(float t, float gear, float judgeLine, float minLine, float minFrame, float key)
    {
        InGameIntroFrame f = InGameIntroTimeline.Evaluate(t);
        Assert.AreEqual(gear, f.GearScaleY, Eps, "기어는 0.3초에 끝");
        Assert.GreaterOrEqual(f.JudgeLineWidth, minLine - Eps, "판정선 (0.1~0.4)");
        Assert.GreaterOrEqual(f.SideFrameScaleY, minFrame - Eps, "틀 (0.15~0.5)");
        Assert.AreEqual(key, f.KeyAlpha, Eps, "키 받침 (0.3~0.6)");
    }

    [Test]
    public void Elements_StartAndEndTimes()
    {
        Assert.AreEqual(0f, InGameIntroTimeline.Evaluate(0.1f).JudgeLineWidth, Eps, "판정선 0.1초 시작");
        Assert.AreEqual(1f, InGameIntroTimeline.Evaluate(0.4f).JudgeLineWidth, Eps, "판정선 0.4초 끝");
        Assert.AreEqual(0f, InGameIntroTimeline.Evaluate(0.15f).SideFrameScaleY, Eps);
        Assert.AreEqual(1f, InGameIntroTimeline.Evaluate(0.5f).SideFrameScaleY, Eps);
        Assert.AreEqual(0f, InGameIntroTimeline.Evaluate(0.3f).KeyAlpha, Eps);
        Assert.AreEqual(1f, InGameIntroTimeline.Evaluate(0.6f).KeyAlpha, Eps);
        Assert.AreEqual(0f, InGameIntroTimeline.Evaluate(0.45f).JudgeDiamondAlpha, Eps);
        Assert.AreEqual(1f, InGameIntroTimeline.Evaluate(0.65f).JudgeDiamondAlpha, Eps);
        Assert.AreEqual(1f, InGameIntroTimeline.Evaluate(0.65f).JudgeDiamondScale, Eps);
        // 중간값: OutCubic (0.15초 = 기어 진행 0.5 → 0.875)
        Assert.AreEqual(0.875f, InGameIntroTimeline.Evaluate(0.15f).GearScaleY, Eps);
    }

    // ───── 3. 간격 ─────

    [Test]
    public void Steps_LanesCardsTicks()
    {
        for (int lane = 0; lane < 4; lane++)
        {
            float start = 0.45f + 0.05f * lane;
            Assert.AreEqual(start, InGameIntroTimeline.KeyDiamondStartTime(lane), Eps, $"라인 {lane} 시작");
            Assert.AreEqual(0f, InGameIntroTimeline.KeyDiamondAlpha(start, lane), Eps);
            Assert.AreEqual(0.5f, InGameIntroTimeline.KeyDiamondAlpha(start + 0.075f, lane), Eps, "0.15초 선형");
            Assert.AreEqual(1f, InGameIntroTimeline.KeyDiamondAlpha(start + 0.15f, lane), Eps);
        }
        Assert.AreEqual(0.75f, InGameIntroTimeline.KeyDiamondStartTime(3) + 0.15f, Eps, "라인 3은 0.75초에 끝");

        for (int card = 0; card < 3; card++)
        {
            float start = 0.4f + 0.08f * card;
            Assert.AreEqual(start, InGameIntroTimeline.CardStartTime(card), Eps, $"카드 {card} 시작");
            Assert.AreEqual(0f, InGameIntroTimeline.CardProgress(start, card), Eps);
            Assert.AreEqual(1f, InGameIntroTimeline.CardProgress(start + 0.35f, card), Eps);
        }
        Assert.AreEqual(0.91f, InGameIntroTimeline.CardStartTime(2) + 0.35f, Eps, "카드 3은 0.91초에 끝");
        Assert.AreEqual(-40f, InGameIntroTimeline.CardOffsetPx(0f), Eps);
        Assert.AreEqual(0f, InGameIntroTimeline.CardOffsetPx(1f), Eps);

        Assert.AreEqual(0, InGameIntroTimeline.TickCount(0.749f));
        for (int i = 0; i < 12; i++)
        {
            float at = 0.75f + 0.03f * i;
            Assert.AreEqual(i + 1, InGameIntroTimeline.TickCount(at), $"눈금 {i}는 {at:0.00}초에 켜짐");
            if (i > 0) Assert.AreEqual(i, InGameIntroTimeline.TickCount(at - 0.005f), "그 전에는 하나 적다");
        }
        Assert.AreEqual(12, InGameIntroTimeline.TickCount(1.11f));
    }

    [Test]
    public void TickFill_CutsBetweenTicks()
    {
        Assert.AreEqual(0f, InGameIntroTimeline.TickFill(0));
        Assert.AreEqual(0.5f / 12f, InGameIntroTimeline.TickFill(1), Eps, "12시 눈금 오른쪽 반 ~ 1시 앞 (15°)");
        Assert.AreEqual(5.5f / 12f, InGameIntroTimeline.TickFill(6), Eps, "6개 = 5시 뒤 15°까지");
        Assert.AreEqual(1f, InGameIntroTimeline.TickFill(12));
        Assert.AreEqual(0f, InGameIntroTimeline.TickStartHalfFill(0), "눈금 없으면 왼쪽 반도 없음");
        Assert.AreEqual(1f / 24f, InGameIntroTimeline.TickStartHalfFill(1), Eps, "12시 왼쪽 반 (반시계 15°)");
        Assert.AreEqual(0f, InGameIntroTimeline.TickStartHalfFill(12), "12개면 fill 1이 다 덮어 겹치지 않게 끈다");
    }

    // ───── 4. 바늘 · 넘침 ─────

    [Test]
    public void Hand_OneTurnInOutCubic()
    {
        Assert.AreEqual(0f, InGameIntroTimeline.HandAngle(0.75f), Eps, "0.75초 12시");
        Assert.AreEqual(-180f, InGameIntroTimeline.HandAngle(0.975f), 0.01f, "가운데 = 반 바퀴 (InOutCubic 대칭)");
        Assert.Less(InGameIntroTimeline.HandAngle(0.80f), 0f);
        Assert.Greater(InGameIntroTimeline.HandAngle(0.80f), -20f, "처음은 천천히 (InOutCubic)");
        Assert.Less(InGameIntroTimeline.HandAngle(1.15f), -340f, "끝도 천천히");
        Assert.AreEqual(0f, InGameIntroTimeline.HandAngle(1.2f), Eps, "1.2초에 12시 (−360° = 0°)");
        Assert.AreEqual(0f, InGameIntroTimeline.HandAngle(1.25f), Eps, "그 뒤 12시 (진행률 0과 이어짐)");
        Assert.AreEqual(InGameHudRules.ClockHandAngle(0f), InGameIntroTimeline.HandAngle(1.3f), Eps, "끝 각도 = 진행률 0의 바늘");
    }

    [Test]
    public void JudgeDiamond_Overshoot()
    {
        Assert.AreEqual(0.4f, InGameIntroTimeline.JudgeDiamondScale(0f), Eps);
        Assert.AreEqual(1f, InGameIntroTimeline.JudgeDiamondScale(1f), Eps);
        float peak = 0f;
        for (int i = 0; i <= 100; i++) peak = Mathf.Max(peak, InGameIntroTimeline.JudgeDiamondScale(i / 100f));
        Assert.Greater(peak, 1.05f, "살짝 넘친다");
        Assert.Less(peak, 1.2f, "넘침은 0.15 안쪽");
        Debug.Log($"[InGameIntroTest] 판정선 마름모 최대 크기 {peak:0.000}배");
    }

    // ───── 5. 메트로놈 펄스 ─────

    [Test]
    public void Pulse_FromClickTimeFor03Seconds()
    {
        List<double> clicks = new List<double> { -1.431, -1.031, -0.631, -0.231 };
        Assert.Less(InGameIntroTimeline.PulseAt(-1.5, clicks, out int before), 0f, "첫 클릭 전 펄스 없음");
        Assert.AreEqual(-1, before);
        for (int i = 0; i < clicks.Count; i++)
        {
            Assert.AreEqual(0f, InGameIntroTimeline.PulseAt(clicks[i], clicks, out int index), Eps, $"클릭 {i} 시각에 시작");
            Assert.AreEqual(i, index);
            Assert.AreEqual(0.5f, InGameIntroTimeline.PulseAt(clicks[i] + 0.15, clicks, out _), Eps);
        }
        Assert.Less(InGameIntroTimeline.PulseAt(-0.231 + 0.301, clicks, out int after), 0f, "0.3초 뒤 끝");
        Assert.AreEqual(-1, after);
        Assert.Less(InGameIntroTimeline.PulseAt(0.0, new List<double>(), out _), 0f, "메트로놈 없음 = 펄스 없음");

        Assert.AreEqual(1f, InGameIntroTimeline.PulseDiamondScale(0f), Eps);
        Assert.AreEqual(1.25f, InGameIntroTimeline.PulseDiamondScale(0.5f), Eps, "가운데 1.25배");
        Assert.AreEqual(1f, InGameIntroTimeline.PulseDiamondScale(-1f), Eps);
        Assert.AreEqual(1f, InGameIntroTimeline.PulseRingScale(0f), Eps);
        Assert.AreEqual(1.9f, InGameIntroTimeline.PulseRingScale(0.9999f), 1e-3f, "테두리 1.9배까지");
        Assert.AreEqual(1f, InGameIntroTimeline.PulseRingAlpha(0f), Eps);
        Assert.AreEqual(0.5f, InGameIntroTimeline.PulseRingAlpha(0.5f), Eps);
        Assert.AreEqual(0f, InGameIntroTimeline.PulseRingAlpha(-1f), "펄스 밖 숨김");
    }
}
