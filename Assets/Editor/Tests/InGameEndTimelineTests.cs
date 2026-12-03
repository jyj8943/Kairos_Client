using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 곡 끝 → 결과 (12/3, 기획서 3-4 「곡 끝 → 결과」) 순수 함수 확인 (EditMode):
/// 진행률(곡 시간 ÷ 마지막 노트 시각, 판정 완료 1 고정) · 진행 시계 반짝 곡선 · 종류별 결과 · 암전 시각 · 배너 시간 오프셋 · 빛 번짐 겹침.
/// 사라짐을 뺀 ClearBannerTimeline은 ClearBannerTests.Timeline_ScheduleValues에서 본다.
/// </summary>
public class InGameEndTimelineTests
{
    // ───── 1. 진행률 ─────

    [Test]
    public void LastNoteTime_LongNoteEnd_EmptyZero()
    {
        List<PlayNote> notes = new List<PlayNote>
        {
            new PlayNote(0, 10.0),
            new PlayNote(1, 20.0, 26.5, null),
            new PlayNote(2, 24.0),
        };
        Assert.AreEqual(26.5, InGameHudRules.LastNoteTime(notes), 1e-9, "롱노트는 끝 시각 (시작이 늦은 숏노트보다 늦으면 그 값)");
        notes.Add(new PlayNote(3, 30.0));
        Assert.AreEqual(30.0, InGameHudRules.LastNoteTime(notes), 1e-9, "가장 늦은 끝 시각");
        Assert.AreEqual(0.0, InGameHudRules.LastNoteTime(new List<PlayNote>()), "노트 없음 0");
        Assert.AreEqual(0.0, InGameHudRules.LastNoteTime(null));
    }

    [Test]
    public void ProgressRatio_LastNoteBase_JudgedFlag_Monotonic()
    {
        const double last = 80.0;
        Assert.AreEqual(0f, InGameHudRules.ProgressRatio(0, last, false), "0초");
        Assert.AreEqual(0f, InGameHudRules.ProgressRatio(-1.7, last, false), "시작 전 대기");
        Assert.AreEqual(0.5f, InGameHudRules.ProgressRatio(40, last, false), 1e-6f, "중간");
        Assert.AreEqual(1f, InGameHudRules.ProgressRatio(last, last, false), "마지막 노트 시각에 정확히 1");
        Assert.AreEqual(1f, InGameHudRules.ProgressRatio(95, last, false), "넘어감은 1로 자름");
        Assert.AreEqual(100, InGameHudRules.ClockPercent(InGameHudRules.ProgressRatio(last, last, false)), "마지막 노트 시각 = 100%");
        Assert.AreEqual(99, InGameHudRules.ClockPercent(InGameHudRules.ProgressRatio(last - 0.05, last, false)), "그 전에는 100%가 아님");

        // 판정 완료 플래그: 일찍 쳐도 그 순간 1, 그 뒤 계속 1
        Assert.AreEqual(1f, InGameHudRules.ProgressRatio(last - 0.06, last, true), "일찍 친 마지막 노트 판정 순간 1");
        Assert.AreEqual(1f, InGameHudRules.ProgressRatio(last + 3.5, last, true), "판정 뒤 계속 1");
        Assert.AreEqual(1f, InGameHudRules.ProgressRatio(0, 0, true), "노트 없음 + 판정 완료면 1");

        // 단조 증가: 곡 시간이 늘면 줄지 않고, 판정 완료 순간(일찍 침 79.94초) 1로 오른 뒤 그대로
        const double judgedAt = 79.94;
        float previous = -1f;
        StringBuilder sb = new StringBuilder("[InGameEndTest] 진행률 (마지막 노트 80초, 79.94초에 일찍 쳐 판정 완료): 곡 시간 → 진행률 · 퍼센트\n");
        for (double t = -2.0; t <= 84.0; t += 0.02)
        {
            float r = InGameHudRules.ProgressRatio(t, last, t >= judgedAt);
            Assert.GreaterOrEqual(r, previous, $"{t:0.00}초 단조 증가");
            previous = r;
        }
        foreach (double t in new[] { -1.0, 0.0, 20.0, 40.0, 79.92, 79.94, 80.0, 83.0 })
        {
            float r = InGameHudRules.ProgressRatio(t, last, t >= judgedAt);
            sb.AppendLine($"{t:0.00} → {r:0.0000} · {InGameHudRules.ClockPercent(r)}%");
        }
        Debug.Log(sb.ToString());
    }

    // ───── 2. 진행 시계 반짝 ─────

    [Test]
    public void Flash_Curve_0To04()
    {
        InGameEndFlashFrame start = InGameEndTimeline.EvaluateFlash(0f);
        Assert.IsTrue(start.Visible, "0초 반짝 시작");
        Assert.AreEqual(0f, start.Pulse, 1e-6f);
        Assert.AreEqual(96f, start.RingRadius, 1e-4f, "링 반지름 96에서");
        Assert.AreEqual(0.9f, start.RingAlpha, 1e-6f, "링 알파 0.9에서");
        Assert.AreEqual(8f, start.StarSize, 1e-4f, "별 8에서");
        Assert.AreEqual(1f, start.PercentScale, 1e-6f);

        InGameEndFlashFrame peak = InGameEndTimeline.EvaluateFlash(0.2f);
        Assert.AreEqual(1f, peak.Pulse, 1e-6f, "0.2초 p = 1");
        Assert.AreEqual(0.9f, peak.GlowAlpha, 1e-5f, "호 빛 0.9p");
        Assert.AreEqual(22f, peak.StarSize, 1e-4f, "별 22");
        Assert.AreEqual(1.15f, peak.PercentScale, 1e-5f, "100% 1.15배");
        Assert.AreEqual(96f + 44f * 0.875f, peak.RingRadius, 1e-3f, "OutCubic(0.5) = 0.875");
        Assert.AreEqual(0.45f, peak.RingAlpha, 1e-5f, "알파 0.9 → 0 (선형)");

        InGameEndFlashFrame q = InGameEndTimeline.EvaluateFlash(0.1f);
        float p = Mathf.Sin(Mathf.PI * 0.25f);
        Assert.AreEqual(p, q.Pulse, 1e-5f);
        Assert.AreEqual(8f + 14f * p, q.StarSize, 1e-4f);
        Assert.AreEqual(1f + 0.15f * p, q.PercentScale, 1e-5f);
        Assert.AreEqual(96f + 44f * InGameEndTimeline.EaseOutCubic(0.25f), q.RingRadius, 1e-3f);

        Assert.AreEqual(140f, InGameEndTimeline.EvaluateFlash(0.39999f).RingRadius, 0.01f, "끝 직전 반지름 140");
        Assert.IsFalse(InGameEndTimeline.EvaluateFlash(0.4f).Visible, "0.4초 끝");
        Assert.IsFalse(InGameEndTimeline.EvaluateFlash(-0.01f).Visible, "판정 전 숨김");
        Assert.AreEqual(1f, InGameEndTimeline.EvaluateFlash(0.4f).PercentScale, "끝나면 100% 원래 크기");

        // 링 반지름은 줄지 않고, p는 0.2초까지 오르고 내려간다
        float lastRadius = 0f;
        for (float t = 0f; t < 0.4f; t += 0.005f)
        {
            InGameEndFlashFrame f = InGameEndTimeline.EvaluateFlash(t);
            Assert.GreaterOrEqual(f.RingRadius, lastRadius, "링 반지름 단조 증가");
            lastRadius = f.RingRadius;
        }

        StringBuilder sb = new StringBuilder("[InGameEndTest] 반짝 (판정 뒤 곡 시간): 시간 | p | 호 빛 알파 | 링 반지름 · 알파 · 이미지 크기 | 별 크기 · 알파 | 점 알파 | 100% 크기\n");
        foreach (float t in new[] { 0f, 0.1f, 0.2f, 0.3f, 0.399f, 0.4f })
        {
            InGameEndFlashFrame f = InGameEndTimeline.EvaluateFlash(t);
            sb.AppendLine($"{t:0.000} | {f.Pulse:0.000} | {f.GlowAlpha:0.000} | {f.RingRadius:0.0} · {f.RingAlpha:0.000} · {InGameEndTimeline.RingImageSize(f.RingRadius):0.0}px | " +
                          $"{f.StarSize:0.0} · {f.StarAlpha:0.000} | {f.DotAlpha:0.000} | {f.PercentScale:0.000}{(f.Visible ? "" : " (숨김)")}");
        }
        Debug.Log(sb.ToString());
    }

    [Test]
    public void Flash_GlowLayers_Thickness16_RingAndStarImageSizes()
    {
        int count = GameConstants.InGameEnd.ArcGlowLayerCount;
        float inner = GameConstants.InGameEnd.ArcRadiusPx * InGameEndTimeline.GlowLayerScale(0) - GameConstants.InGameEnd.ArcThicknessPx * 0.5f;
        float outer = GameConstants.InGameEnd.ArcRadiusPx * InGameEndTimeline.GlowLayerScale(count - 1) + GameConstants.InGameEnd.ArcThicknessPx * 0.5f;
        Assert.AreEqual(16f, outer - inner, 1e-3f, "겹친 호 띠 두께 16");
        Assert.AreEqual(1f, InGameEndTimeline.GlowLayerScale(count / 2), 1e-6f, "가운데 장은 호 그대로");
        Assert.AreEqual(1f, InGameEndTimeline.GlowLayerWeight(count / 2), 1e-6f, "가운데 알파 1");
        Assert.Less(InGameEndTimeline.GlowLayerWeight(0), InGameEndTimeline.GlowLayerWeight(1), "바깥으로 흐려짐");
        Assert.AreEqual(InGameEndTimeline.GlowLayerWeight(0), InGameEndTimeline.GlowLayerWeight(count - 1), 1e-6f, "안 · 밖 대칭");

        Assert.AreEqual(264f * 96f / 122f, InGameEndTimeline.RingImageSize(96f), 1e-3f, "Fx_Ring 264px · 링 반지름 122 기준");
        Vector2 arm = InGameEndTimeline.StarArmImageSize(22f);
        Assert.AreEqual(22f * 128f / 120f, arm.y, 1e-3f, "갈래 길이 = 별 크기 (이미지 여백 보정)");
        Assert.AreEqual(arm.y * 0.3f, arm.x, 1e-3f, "갈래 폭 30%");

        StringBuilder sb = new StringBuilder("[InGameEndTest] 호 빛 번짐 겹침: 장 | 크기 배율 | 반지름 | 알파 배율\n");
        for (int i = 0; i < count; i++)
            sb.AppendLine($"{i + 1} | {InGameEndTimeline.GlowLayerScale(i):0.0000} | {GameConstants.InGameEnd.ArcRadiusPx * InGameEndTimeline.GlowLayerScale(i):0.00} | {InGameEndTimeline.GlowLayerWeight(i):0.000}");
        sb.Append($"띠 안쪽 {inner:0.00} ~ 바깥 {outer:0.00} (두께 {outer - inner:0.00}), 링 두께(Fx_Ring 4px 배율) 반지름 96 → {4f * 96f / 122f:0.0}px · 140 → {4f * 140f / 122f:0.0}px");
        Debug.Log(sb.ToString());
    }

    // ───── 3. 종류별 대기 시간 · 배너 시간 오프셋 ─────

    [Test]
    public void Delays_ByType()
    {
        Assert.AreEqual(3.0, InGameEndTimeline.ResultDelaySeconds(ClearType.None), 1e-9, "일반 결과 3.0초");
        Assert.AreEqual(2.5, InGameEndTimeline.FadeStartSeconds(ClearType.None), 1e-9, "일반 암전 2.5초");
        Assert.AreEqual(4.0, InGameEndTimeline.ResultDelaySeconds(ClearType.FullCombo), 1e-9, "FC 결과 4.0초");
        Assert.AreEqual(3.5, InGameEndTimeline.FadeStartSeconds(ClearType.FullCombo), 1e-9, "FC 암전 3.5초");
        Assert.AreEqual(4.0, InGameEndTimeline.ResultDelaySeconds(ClearType.AllPerfect), 1e-9, "AP 결과 4.0초");
        Assert.AreEqual(3.5, InGameEndTimeline.FadeStartSeconds(ClearType.AllPerfect), 1e-9, "AP 암전 3.5초");
        foreach (ClearType type in new[] { ClearType.None, ClearType.FullCombo, ClearType.AllPerfect })
            Assert.AreEqual(GameConstants.FadeLoading.OpenSeconds, InGameEndTimeline.ResultDelaySeconds(type) - InGameEndTimeline.FadeStartSeconds(type), 1e-9, type + " 암전 0.5초");
        Assert.IsFalse(InGameEndTimeline.HasBanner(ClearType.None), "일반 · 테스트 · 자동 플레이는 배너 없음");
        Debug.Log("[InGameEndTest] 종류별: 일반 암전 2.5 → 결과 3.0, FULL COMBO · ALL PERFECT 암전 3.5 → 결과 4.0 (암전 0.5초)");
    }

    [Test]
    public void Banner_ClearStartsAtJudge_WithFlash_StartOnce()
    {
        // 종류별: 반짝은 모든 종류 0초부터, FC/AP는 같은 0초에 배너 · 소리도 시작 (반짝과 배너가 0 ~ 0.4초 겹침)
        foreach (float t in new[] { 0f, 0.1f, 0.2f, 0.39f })
        {
            Assert.IsTrue(InGameEndTimeline.EvaluateFlash(t).Visible, $"{t}초 반짝 중");
            Assert.GreaterOrEqual(InGameEndTimeline.BannerTime(ClearType.AllPerfect, t), 0f, $"{t}초 AP 배너도 보이는 시간");
        }

        Assert.AreEqual(0f, InGameEndTimeline.BannerTime(ClearType.AllPerfect, 0.0), 1e-6f, "판정 순간 배너 0초");
        Assert.AreEqual(1.0f, InGameEndTimeline.BannerTime(ClearType.AllPerfect, 1.0), 1e-6f, "판정 뒤 1.0초 = 배너 1.0초 (12시 강조 = AP 소리 철컥)");
        Assert.AreEqual(3.1f, InGameEndTimeline.BannerTime(ClearType.FullCombo, 3.1), 1e-6f, "판정 뒤 3.1초 = 연출 멈춤");
        Assert.Less(InGameEndTimeline.BannerTime(ClearType.None, 1.0), 0f, "배너 없는 종류는 숨김 (0 미만)");

        Assert.IsTrue(InGameEndTimeline.ShouldStartBanner(ClearType.AllPerfect, 0.0, false), "판정 순간 배너 · 소리");
        Assert.IsTrue(InGameEndTimeline.ShouldStartBanner(ClearType.FullCombo, 0.0, false));
        Assert.IsFalse(InGameEndTimeline.ShouldStartBanner(ClearType.FullCombo, 0.5, true), "한 번만");
        Assert.IsFalse(InGameEndTimeline.ShouldStartBanner(ClearType.None, 0.0, false), "일반은 배너 · 소리 없음");
        Assert.IsFalse(InGameEndTimeline.ShouldStartBanner(ClearType.AllPerfect, -0.01, false), "판정 전 없음");

        int starts = 0;
        bool started = false;
        foreach (double w in new[] { 0.0, 0.0, 0.1, 0.4, 1.0, 3.9 })
        {
            if (!InGameEndTimeline.ShouldStartBanner(ClearType.AllPerfect, w, started)) continue;
            started = true;
            starts++;
            Assert.AreEqual(0.0, w, 1e-9, "판정 순간 첫 값");
        }
        Assert.AreEqual(1, starts, "한 번만");

        // 연출 멈춤(3.1) ~ 암전(3.5) 틈
        double settle = ClearBannerTimeline.SettleSeconds;
        double fade = InGameEndTimeline.FadeStartSeconds(ClearType.AllPerfect);
        Assert.AreEqual(0.4, fade - settle, 1e-5, "연출 멈춤 3.1초 → 암전 3.5초 사이 0.4초 정지");
        Debug.Log($"[InGameEndTest] 종류별: 모든 종류 반짝 0 ~ {GameConstants.InGameEnd.FlashSeconds}초 / 일반 · 테스트 · 자동 = 배너 없음 · 암전 {InGameEndTimeline.FadeStartSeconds(ClearType.None)} → 결과 {InGameEndTimeline.ResultDelaySeconds(ClearType.None)}초 / " +
                  $"FC · AP = 반짝과 같이 배너 · 소리 판정 0초 (배너 시간 = 판정 뒤 곡 시간) · 연출 멈춤 {settle:0.0}초 · 암전 {fade} → 결과 {InGameEndTimeline.ResultDelaySeconds(ClearType.AllPerfect)}초 (멈춘 채 {fade - settle:0.0}초)");
    }
}
