using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// 곡 끝 FULL COMBO · ALL PERFECT 연출 (기획서 3-4 「FC/AP 연출 (11/19)」) EditMode 확인.
/// 1. 분기: AP / FC / 일반(MISS 있음) / 테스트 플레이 / 자동 플레이 (판정 개수 기준, AP 우선)
/// 2. 시간표 값 (README 5절): 띠 · 반짝임 · 글자 · 바늘(1.0초에 정확히 0°) · 개수(1.0초에 전체) · 강조 · 링 · 시간의 파문 고리 3개 · 사라짐 없음
/// 3. 실제 씬(InGameScene.unity)의 ClearBanner: 고리 계층 순서 · 마스크 없음, 시간별 값 표, 캡슐 폭이 0.3~1.0초 동안 그대로, 글자 넘침 없음, 줄맞춤, Canvas 안
/// 4. 연출 중 ESC(OnBack) 무시
/// 씬을 여는 테스트는 열려 있던 씬 구성을 저장해 두고 끝나면 되돌린다 (씬 파일은 저장하지 않는다). 저장 안 한 씬이 있으면 건너뛴다.
/// </summary>
public class ClearBannerTests
{
    private const string ScenePath = "Assets/Scenes/InGameScene.unity";
    /// <summary>고리 값 로그 시각 (연출 기준: 고리 시작 1.1 · 1.6 · 2.1, 끝 2.1 · 2.6 · 3.1)</summary>
    private static readonly float[] RippleReportTimes = { 1.1f, 1.6f, 2.1f, 2.6f, 3.1f };
    private static readonly float[] ReportTimes = { 0.15f, 0.6f, 1.0f, 1.1f, 1.15f, 1.6f, 1.8f, 2.1f, 2.4f, 2.6f, 2.7f, 3.1f, 3.6f };

    [Test]
    public void Select_ApFcNormalTestPlay()
    {
        Assert.AreEqual(ClearType.AllPerfect, ClearBannerRules.Select(false, false, 329, 0, 329, 329), "전부 PERFECT → AP (FC이기도 하지만 AP 우선)");
        Assert.AreEqual(ClearType.FullCombo, ClearBannerRules.Select(false, false, 301, 0, 329, 329), "MISS 0 → FC");
        Assert.AreEqual(ClearType.None, ClearBannerRules.Select(false, false, 320, 1, 329, 329), "MISS 1 → 연출 없음");
        Assert.AreEqual(ClearType.None, ClearBannerRules.Select(true, false, 329, 0, 329, 329), "테스트 플레이는 AP여도 없음");
        Assert.AreEqual(ClearType.None, ClearBannerRules.Select(true, false, 301, 0, 329, 329), "테스트 플레이 FC도 없음");
        Assert.AreEqual(ClearType.None, ClearBannerRules.Select(false, true, 329, 0, 329, 329), "자동 플레이 없음");
        Assert.AreEqual(ClearType.None, ClearBannerRules.Select(false, false, 0, 0, 0, 0), "노트 0개");
        Assert.AreEqual(ClearType.None, ClearBannerRules.Select(false, false, 300, 0, 300, 329), "다 판정하지 않음");

        // 점수 계산기와 같은 기준 (랭크 AP = RankRules.IsAllPerfect)
        ScoreCalculator ap = new ScoreCalculator(3);
        for (int i = 0; i < 3; i++) ap.Add(JudgeType.Perfect);
        Assert.AreEqual(PlayRank.AP, ap.Rank);
        Assert.AreEqual(ClearType.AllPerfect, ClearBannerRules.Select(false, false, ap.PerfectCount, ap.MissCount, ap.JudgedCount, ap.TotalNotes));

        Debug.Log("[ClearBannerTest] 분기: AP(329/329 PERFECT) → AllPerfect, FC(MISS 0) → FullCombo, 일반(MISS 1) → None, 테스트 플레이 → None, 자동 플레이 → None");
    }

    [Test]
    public void Timeline_ScheduleValues()
    {
        ClearBannerTimeline tl = new ClearBannerTimeline();
        const int n = 329;

        Assert.IsFalse(tl.Evaluate(-0.01f, n).Visible, "시작 전 숨김");
        Assert.IsTrue(tl.Evaluate(3.6f, n).Visible, "끝 시각 없음: 결과 씬(연출 3.6초 = 판정 뒤 4.0초)까지 남음");

        Assert.AreEqual(0f, tl.Evaluate(0f, n).BandScaleY, 1e-4f);
        Assert.AreEqual(1f, tl.Evaluate(0.2f, n).BandScaleY, 1e-4f, "0.2초에 띠 다 펼침");
        Assert.AreEqual(1f - 0.125f, tl.Evaluate(0.1f, n).BandScaleY, 1e-4f, "easeOutCubic(0.5)");

        Assert.AreEqual(0.22f, tl.Evaluate(0.05f, n).FlashAlpha, 1e-4f, "0.05초 반짝임 22%");
        Assert.AreEqual(0f, tl.Evaluate(0.35f, n).FlashAlpha, 1e-4f, "0.35초 반짝임 0");

        ClearBannerFrame before = tl.Evaluate(0.08f, n);
        Assert.AreEqual(0f, before.LogoAlpha, 1e-4f);
        Assert.AreEqual(1.15f, before.LogoScale, 1e-4f);
        Assert.AreEqual(60f, before.LogoOffsetX, 1e-4f);
        ClearBannerFrame logo = tl.Evaluate(0.38f, n);
        Assert.AreEqual(1f, logo.LogoAlpha, 1e-4f, "0.38초 글자 다 나타남");
        Assert.AreEqual(1f, logo.LogoScale, 1e-4f);
        Assert.AreEqual(0f, logo.LogoOffsetX, 1e-4f);

        ClearBannerFrame start = tl.Evaluate(0f, n);
        Assert.AreEqual(-720f, start.MinuteAngle, 1e-3f);
        Assert.AreEqual(-60f, start.HourAngle, 1e-3f);
        ClearBannerFrame noon = tl.Evaluate(1.0f, n);
        Assert.AreEqual(0f, noon.MinuteAngle, 1e-4f, "1.0초 분침 12시");
        Assert.AreEqual(0f, noon.HourAngle, 1e-4f, "1.0초 시침 12시");
        Assert.AreEqual(n, noon.Count, "1.0초 개수 = 전체");
        Assert.Less(tl.Evaluate(0.999f, n).Count, n, "1.0초 전에는 전체에 닿지 않음");
        Assert.AreEqual(0, tl.Evaluate(0.3f, n).Count, "0.3초까지 0");
        Assert.AreEqual(-720f * 0.16f, tl.Evaluate(0.6f, n).MinuteAngle, 1e-3f, "easeOutQuad(0.6) = 0.84");
        Assert.AreEqual(20f * 2.5f, tl.Evaluate(2.5f, n).DashesAngle, 1e-3f, "점선 원 초당 20°");
        int last = -1;
        for (float t = 0.3f; t <= 1.0f; t += 0.01f)
        {
            int c = tl.Evaluate(t, n).Count;
            Assert.GreaterOrEqual(c, last, "개수는 줄지 않음");
            last = c;
        }

        ClearBannerFrame peak = tl.Evaluate(1.175f, n);
        Assert.AreEqual(1.05f, peak.ClockScale, 1e-3f, "강조 최고: 시계 1.05");
        Assert.AreEqual(1.08f, peak.LogoScale, 1e-3f, "글자 1.08");
        Assert.AreEqual(0.45f, peak.LogoBright, 1e-3f, "밝기 +45%p");
        Assert.AreEqual(0.9f, peak.HighlightAlpha, 1e-3f);
        Assert.AreEqual(0.9f, peak.TopDotAlpha, 1e-3f);
        Assert.AreEqual(0.10f, peak.FlashAlpha, 1e-3f, "반짝임 +10%p");
        Assert.AreEqual(0f, tl.Evaluate(1.35f, n).HighlightAlpha, 1e-4f, "1.35초 강조 끝");

        Assert.AreEqual(1f, tl.Evaluate(1.0f, n).BurstScale, 1e-4f);
        Assert.AreEqual(0.9f, tl.Evaluate(1.0001f, n).BurstAlpha, 1e-3f);
        Assert.AreEqual(0f, tl.Evaluate(1.55f, n).BurstAlpha, 1e-4f, "1.55초 링 끝");
        Assert.AreEqual(280f / 170f, tl.Evaluate(1.5499f, n).BurstScale, 1e-3f, "반지름 170 → 280");
        Assert.IsTrue(tl.Evaluate(1.3f, n).ShineVisible);
        Assert.IsFalse(tl.Evaluate(1.6f, n).ShineVisible, "1.6초 빛 줄기 끝");

        Assert.AreEqual(620f, tl.Evaluate(0.8f, n).PillarHeight, 1e-3f, "0.8초 기둥 620");
        Assert.AreEqual(1f, tl.Evaluate(0.4f, n).CapsuleAlpha, 1e-4f, "0.4초 캡슐 다 나타남");

        // 사라짐 없음 (12/3): 2.4초 뒤로도 전체 · 글자 · 시계 · 캡슐 알파 1, 기둥 · 콤보 그대로, 점선 원만 돈다
        ClearBannerFrame at24 = tl.Evaluate(2.4f, n);
        foreach (float t in new[] { 2.4f, 2.7f, 3.0f, 3.1f, 3.5f, 3.6f })
        {
            ClearBannerFrame f = tl.Evaluate(t, n);
            Assert.IsTrue(f.Visible, $"{t}초 보임");
            Assert.AreEqual(1f, f.RootAlpha, 1e-6f, $"{t}초 전체 알파 1");
            Assert.AreEqual(1f, f.LogoAlpha, 1e-6f, $"{t}초 글자 알파 1");
            Assert.AreEqual(1f, f.ClockAlpha, 1e-6f, $"{t}초 시계 알파 1");
            Assert.AreEqual(1f, f.CapsuleAlpha, 1e-6f, $"{t}초 캡슐 알파 1");
            Assert.AreEqual(1f, f.BandScaleY, 1e-6f, $"{t}초 띠 그대로");
            Assert.AreEqual(at24.PillarAlpha, f.PillarAlpha, 1e-6f, $"{t}초 기둥 알파 = 2.4초 값");
            Assert.AreEqual(at24.ComboAlpha, f.ComboAlpha, 1e-6f, $"{t}초 콤보 알파 = 2.4초 값");
            Assert.AreEqual(at24.PillarHeight, f.PillarHeight, 1e-4f, $"{t}초 기둥 높이 그대로");
            Assert.AreEqual(n, f.Count, $"{t}초 개수 그대로");
            Assert.AreEqual(0f, f.MinuteAngle, 1e-4f, $"{t}초 분침 그대로");
            Assert.AreEqual(20f * t, f.DashesAngle, 1e-3f, $"{t}초 점선 원만 계속 돈다");
        }
        Assert.AreEqual(1f, at24.PillarAlpha, 1e-6f, "기둥 흐려지지 않음 (예전 35%)");
        Assert.AreEqual(1f, at24.ComboAlpha, 1e-6f, "콤보 흐려지지 않음 (예전 40%)");
        Assert.AreEqual(3.1f, ClearBannerTimeline.SettleSeconds, 1e-5f, "마지막 고리 시작 2.1 + 1.0");
        Assert.LessOrEqual(ClearBannerTimeline.SettleSeconds, InGameEndTimeline.FadeStartSeconds(ClearType.AllPerfect) + 1e-5,
            "마지막 고리는 암전 시작(판정 뒤 3.5초)까지 끝남 (연출 시간 = 판정 뒤 시간)");

        StringBuilder sb = new StringBuilder("[ClearBannerTest] 시간표 (전체 329): 시간 | 띠 scaleY | 글자 알파·크기 | 분침·시침 | 개수 | 고리\n");
        foreach (float t in ReportTimes)
        {
            ClearBannerFrame f = tl.Evaluate(t, n);
            sb.AppendLine($"{t:0.00} | {f.BandScaleY:0.000} | {f.LogoAlpha:0.000}·{f.LogoScale:0.000} | {f.MinuteAngle:0.0}°·{f.HourAngle:0.0}° | {f.Count} | {ClearBannerTimeline.ActiveRippleCount(t)} (보임 {f.Visible})");
        }
        Debug.Log(sb.ToString());
    }

    [Test]
    public void Timeline_Ripples_StartEndRadiusAlpha()
    {
        Assert.AreEqual(3, ClearBannerTimeline.RippleCount);
        float[] starts = { 1.1f, 1.6f, 2.1f };
        for (int i = 0; i < starts.Length; i++)
        {
            Assert.AreEqual(starts[i], ClearBannerTimeline.RippleStart(i), 1e-5f, $"고리 {i + 1} 시작 (판정 뒤 {starts[i]:0.0}초)");
            Assert.IsFalse(ClearBannerTimeline.RippleAt(i, starts[i] - 0.001f).Visible, $"고리 {i + 1} 시작 전 꺼짐");
            ClearRipple first = ClearBannerTimeline.RippleAt(i, starts[i]);
            Assert.IsTrue(first.Visible, $"고리 {i + 1} 시작 순간 켜짐");
            Assert.AreEqual(0f, first.Progress, 1e-5f);
            Assert.AreEqual(170f, first.Radius, 1e-3f, "반지름 170에서 시작");
            Assert.AreEqual(3f, first.Thickness, 1e-5f, "두께 3에서 시작");
            Assert.AreEqual(0.85f, first.Alpha, 1e-5f, "알파 85%");

            ClearRipple mid = ClearBannerTimeline.RippleAt(i, starts[i] + 0.5f);
            Assert.AreEqual(0.5f, mid.Progress, 1e-4f);
            Assert.AreEqual(170f + 150f * 0.875f, mid.Radius, 1e-2f, "easeOutCubic(0.5) = 0.875");
            Assert.AreEqual(2f, mid.Thickness, 1e-4f, "두께 3 → 1 직선, 진행 0.5 = 2");
            Assert.AreEqual(0.425f, mid.Alpha, 1e-4f, "0.85 × (1 − 0.5)");

            ClearRipple nearEnd = ClearBannerTimeline.RippleAt(i, starts[i] + 0.999f);
            Assert.IsTrue(nearEnd.Visible);
            Assert.AreEqual(320f, nearEnd.Radius, 1e-2f, "반지름 320까지");
            Assert.Less(nearEnd.Alpha, 0.001f);
            Assert.AreEqual(1f, nearEnd.Thickness, 1e-2f, "두께 1까지");
            Assert.IsFalse(ClearBannerTimeline.RippleAt(i, starts[i] + 1.0f).Visible, $"고리 {i + 1} 1.0초 뒤 꺼짐");
            Assert.AreEqual(1f, ClearBannerTimeline.RippleAt(i, starts[i] + 1.0f).Progress, 1e-6f);

            // 반지름은 줄지 않고 알파 · 두께는 늘지 않음
            float lastRadius = 0f, lastAlpha = 1f, lastThickness = 3f;
            for (float t = starts[i]; t < starts[i] + 1f; t += 0.01f)
            {
                ClearRipple r = ClearBannerTimeline.RippleAt(i, t);
                Assert.GreaterOrEqual(r.Radius, lastRadius - 1e-4f);
                Assert.LessOrEqual(r.Alpha, lastAlpha + 1e-4f);
                Assert.LessOrEqual(r.Thickness, lastThickness + 1e-4f, "두께는 늘지 않음");
                lastRadius = r.Radius;
                lastAlpha = r.Alpha;
                lastThickness = r.Thickness;
            }
        }
        Assert.IsFalse(ClearBannerTimeline.RippleAt(3, 2.0f).Visible, "고리는 3개뿐");
        Assert.IsFalse(ClearBannerTimeline.RippleAt(0, float.NaN).Visible);

        Assert.AreEqual(0, ClearBannerTimeline.ActiveRippleCount(1.09f), "1.1초 전 고리 없음");
        Assert.AreEqual(1, ClearBannerTimeline.ActiveRippleCount(1.1f));
        Assert.AreEqual(2, ClearBannerTimeline.ActiveRippleCount(1.6f), "고리 1 · 2 겹침");
        Assert.AreEqual(2, ClearBannerTimeline.ActiveRippleCount(2.1f), "고리 1 끝 · 2 · 3");
        Assert.IsFalse(ClearBannerTimeline.RippleAt(0, 2.1f).Visible, "2.1초에 고리 1 꺼짐");
        Assert.IsFalse(ClearBannerTimeline.RippleAt(1, 2.6f).Visible, "2.6초에 고리 2 꺼짐");
        Assert.AreEqual(1, ClearBannerTimeline.ActiveRippleCount(2.6f), "고리 3만");
        foreach (float t in new[] { ClearBannerTimeline.SettleSeconds, 3.2f, 3.6f })
            Assert.AreEqual(0, ClearBannerTimeline.ActiveRippleCount(t), $"판정 뒤 {t}초 고리 모두 꺼짐");

        // 두께 = 3 → 1 진행도에 비례 (반지름과 상관없음)
        for (float t = 1.1f; t < 3.1f; t += 0.05f)
        {
            for (int i = 0; i < ClearBannerTimeline.RippleCount; i++)
            {
                ClearRipple r = ClearBannerTimeline.RippleAt(i, t);
                if (!r.Visible) continue;
                Assert.AreEqual(Mathf.Lerp(3f, 1f, r.Progress), r.Thickness, 1e-4f, "두께 = 3 + (1 − 3) × 진행도");
            }
        }

        StringBuilder sb = new StringBuilder("[ClearBannerTest] 시간의 파문 (판정 뒤 시각 | 고리: 진행도 · 반지름 · 두께 · 알파) — 보이는 고리만\n");
        foreach (float t in RippleReportTimes)
        {
            sb.Append($"{t:0.0} | ");
            int shown = 0;
            for (int i = 0; i < ClearBannerTimeline.RippleCount; i++)
            {
                ClearRipple r = ClearBannerTimeline.RippleAt(i, t);
                if (!r.Visible) continue;
                shown++;
                sb.Append($"고리 {i + 1}: {r.Progress:0.00} · r {r.Radius:0.0} · {r.Thickness:0.00}px · {r.Alpha:0.000}; ");
            }
            if (shown == 0) sb.Append("고리 없음 (꺼짐), 점선 원만 회전");
            sb.AppendLine();
        }
        Debug.Log(sb.ToString());
    }

    [Test]
    public void Scene_ValuesWidthAlignmentCanvas()
    {
        SceneSetup[] setup = OpenScene();
        try
        {
            Canvas_InGame canvas = Object.FindFirstObjectByType<Canvas_InGame>();
            ClearBanner banner = canvas.Banner;
            Assert.IsNotNull(banner, "Canvas_InGame에 ClearBanner 연결");
            Assert.AreEqual(canvas.transform, banner.transform.parent);
            Assert.Greater(banner.transform.GetSiblingIndex(), canvas.transform.Find("Img_Judge").GetSiblingIndex(), "판정 글자·콤보·패널보다 앞");
            Assert.Less(banner.transform.GetSiblingIndex(), canvas.transform.Find("Popup_Pause").GetSiblingIndex(), "일시정지 팝업보다 뒤");
            Assert.AreEqual(0, canvas.transform.Find("LanePillars").GetSiblingIndex(), "라인 빛 기둥은 맨 뒤 (기어 위, HUD 아래)");
            Assert.IsNull(canvas.transform.Find("ClearEffect"), "옛 연출 지움");
            Assert.IsNull(canvas.transform.Find("Img_ScreenFlash"), "옛 반짝임 지움");
            AssertRippleHierarchy(banner, canvas);

            banner.Init();
            Assert.AreEqual(0f, banner.GetComponent<CanvasGroup>().alpha, "Init 뒤 숨김");
            Assert.IsFalse(banner.IsPlaying);
            foreach (Image p in banner.LanePillars) Assert.IsFalse(p.enabled, "기둥 숨김");

            StringBuilder sb = new StringBuilder();
            foreach (ClearType type in new[] { ClearType.AllPerfect, ClearType.FullCombo })
                ReportType(banner, canvas, type, sb);
            Debug.Log(sb.ToString());
        }
        finally
        {
            Restore(setup);
        }
    }

    /// <summary>고리 계층: Ripples가 Clock 다음 · 글자 · 캡슐 앞, 고리 3개 (선 하나, 안쪽 흰 선 없음), 위로 Mask · RectMask2D 없음</summary>
    private static void AssertRippleHierarchy(ClearBanner banner, Canvas_InGame canvas)
    {
        Transform ripples = banner.transform.Find("Ripples");
        Assert.IsNotNull(ripples, "Ripples (정렬용 빈 오브젝트)");
        int clock = banner.transform.Find("Clock").GetSiblingIndex();
        int logo = banner.transform.Find("Img_ClearLogo").GetSiblingIndex();
        int capsule = banner.transform.Find("Img_CountCapsule").GetSiblingIndex();
        int index = ripples.GetSiblingIndex();
        Assert.Greater(index, clock, "고리는 시계 위");
        Assert.Less(index, logo, "고리는 글자 아래");
        Assert.Less(index, capsule, "고리는 캡슐 아래");
        Assert.AreEqual(Vector2.zero, ((RectTransform)ripples).anchoredPosition, "가운데 = 시계 가운데 (960, 540)");
        Assert.AreEqual(((RectTransform)banner.transform.Find("Clock")).anchoredPosition, ((RectTransform)ripples).anchoredPosition);

        Assert.AreEqual(ClearBannerTimeline.RippleCount, ripples.childCount);
        Assert.AreEqual(ClearBannerTimeline.RippleCount, banner.Ripples.Length);
        for (int i = 0; i < ripples.childCount; i++)
        {
            Transform ring = ripples.GetChild(i);
            Assert.AreEqual("Img_Ripple", ring.name);
            Assert.IsNull(ring.GetComponent<Image>(), "이미지 방식(Image) 지움");
            Assert.AreSame(ring.GetComponent<UIRingGraphic>(), banner.Ripples[i], "같은 순서로 연결");
            Assert.AreEqual(0, ring.childCount, "안쪽 흰 선 없음 (자식 없음)");
            Assert.IsFalse(banner.Ripples[i].raycastTarget);
        }

        StringBuilder masks = new StringBuilder();
        for (Transform t = ripples; t != null; t = t.parent)
        {
            bool masked = t.GetComponent<Mask>() != null || t.GetComponent<RectMask2D>() != null;
            Assert.IsFalse(masked, $"{t.name}에 마스크가 있어 고리가 잘림");
            masks.Append(t.name).Append(masked ? "(마스크)" : "(마스크 없음)").Append(" ← ");
            if (t == canvas.transform) break;
        }
        StringBuilder order = new StringBuilder();
        for (int i = 0; i < banner.transform.childCount; i++) order.Append($"{i} {banner.transform.GetChild(i).name}, ");
        Debug.Log($"[ClearBannerTest] ClearBanner 형제 순서 (뒤 → 앞): {order}\n고리 부모 사슬: {masks}\n" +
                  $"Img_ClearLogo Mask는 글자 자식(밝기 · 빛 줄기)만 자른다 → 고리는 형제라 영향 없음");
    }

    private static void ReportType(ClearBanner banner, Canvas_InGame canvas, ClearType type, StringBuilder sb)
    {
        const int total = 329;
        banner.Init();
        banner.Play(type, total, total);
        Assert.IsTrue(banner.IsPlaying);
        UITheme theme = UITheme.Current;
        ClearColors colors = theme.ClearColorsOf(type);
        Assert.AreEqual(colors.clock, banner.MinuteHand.color, "바늘 색 = UITheme");
        Assert.AreEqual(type == ClearType.AllPerfect ? ClearBanner.AllPerfectLogoSize : ClearBanner.FullComboLogoSize, banner.LogoRect.sizeDelta);
        Assert.AreEqual(type == ClearType.AllPerfect ? "AllPerfect" : "FullCombo", banner.Logo.sprite.name);
        Assert.AreEqual(type == ClearType.AllPerfect ? "PERFECT" : "COMBO", banner.CountLabel.text);
        Assert.AreEqual("/ 329", banner.CountTotal.text);

        RectTransform root = (RectTransform)canvas.transform;
        sb.AppendLine($"[ClearBannerTest] {type} 씬 값: 시간 | 띠 scaleY | 글자 알파·크기 | 분침·시침 | 개수 | 캡슐 폭 | 고리 (켜진 수: 반지름 · 두께 · 알파)");
        foreach (float t in ReportTimes)
        {
            banner.SetTime(t);
            Rebuild(banner);
            ClearBannerFrame f = banner.Frame;
            sb.AppendLine($"{t:0.00} | {banner.BandRect.localScale.y:0.000} | {banner.Logo.color.a:0.000}·{banner.LogoRect.localScale.x:0.000} | " +
                          $"{-banner.MinuteHand.rectTransform.localEulerAngles.z:0.0}°·{-banner.HourHand.rectTransform.localEulerAngles.z:0.0}° | " +
                          $"{Shown(banner.CountText)} | {banner.CapsuleRect.rect.width:0.0} | {RippleSceneText(banner)}{(f.Visible ? "" : " (숨김)")}");
            AssertRippleScene(banner, colors.ripple, t);
            if (Mathf.Approximately(t, 1.0f))
            {
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, banner.MinuteHand.rectTransform.localEulerAngles.z), 1e-3f, "1.0초 분침 0°");
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, banner.HourHand.rectTransform.localEulerAngles.z), 1e-3f, "1.0초 시침 0°");
                Assert.AreEqual(total.ToString(), Shown(banner.CountText), "1.0초 개수 = 전체");
            }
        }
        Assert.AreEqual(0, banner.ActiveRippleCount, "연출 3.6초 고리 모두 꺼짐");

        // 같은 시각을 여러 번 넣으면 고리 메시를 다시 만들지 않음, 시각이 바뀌면 프레임마다 한 번
        banner.SetTime(1.6f);
        Canvas.ForceUpdateCanvases();
        int before = RippleRebuilds(banner);
        for (int i = 0; i < 5; i++)
        {
            banner.SetTime(1.6f);
            Canvas.ForceUpdateCanvases();
        }
        int same = RippleRebuilds(banner);
        Assert.AreEqual(before, same, "같은 시각 5번 → 메시 다시 만들지 않음");
        banner.SetTime(1.65f);
        Canvas.ForceUpdateCanvases();
        int moved = RippleRebuilds(banner);
        Assert.AreEqual(same + 2, moved, "켜진 고리 2개만 한 번씩");
        sb.AppendLine($"고리 메시 만든 횟수 (켜진 Graphic 합): 1.6초 {before} → 같은 시각 5번 {same} → 1.65초 {moved}");
        Assert.IsTrue(banner.IsPlaying, "연출 3.6초(판정 뒤 4.0초)에도 남아 있음");
        Assert.AreEqual(1f, banner.GetComponent<CanvasGroup>().alpha, "연출 3.6초 알파 1 (사라지지 않음)");
        banner.SetTime(-0.1f);
        Assert.AreEqual(0f, banner.GetComponent<CanvasGroup>().alpha, "배너 시간 0 미만이면 숨김");

        // 캡슐 폭: 0.3~1.0초 동안 그대로
        banner.Play(type, total, total);
        float min = float.MaxValue, max = float.MinValue;
        for (float t = 0.3f; t <= 1.0001f; t += 0.01f)
        {
            banner.SetTime(t);
            Rebuild(banner);
            float w = banner.CapsuleRect.rect.width;
            min = Mathf.Min(min, w);
            max = Mathf.Max(max, w);
        }
        Assert.AreEqual(0f, max - min, 1e-3f, "숫자가 올라가는 동안 캡슐 폭 그대로");
        Assert.AreEqual(ClearBannerRules.CountWidth(total), banner.CountText.rectTransform.rect.width, 1e-3f, "개수 칸 = 3자리 × 29");
        sb.AppendLine($"캡슐 폭 0.3~1.0초: 최소 {min:0.00} · 최대 {max:0.00} (차 {max - min:0.00})");

        // 글자 넘침 · 줄맞춤 (1.8초 = 다 나온 상태)
        banner.SetTime(1.8f);
        Rebuild(banner);
        TMP_Text[] texts = { banner.CountLabel, banner.CountText, banner.CountTotal };
        float[] mid = new float[3];
        float[] baseLine = new float[3];
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, text.name + " 넘침");
            Measure(text, root, out mid[i], out baseLine[i]);
        }
        sb.AppendLine($"줄맞춤 (위에서 y): 라벨 가운데 {mid[0]:0.0} · 아랫선 {baseLine[0]:0.0} / 숫자 가운데 {mid[1]:0.0} · 아랫선 {baseLine[1]:0.0} / 전체 가운데 {mid[2]:0.0} · 아랫선 {baseLine[2]:0.0} → " +
                      $"라벨−숫자 가운데 차 {mid[0] - mid[1]:+0.0;-0.0;0.0}px, 숫자−전체 아랫선 차 {baseLine[1] - baseLine[2]:+0.0;-0.0;0.0}px, isTextOverflowing 셋 다 false");
        Assert.AreEqual(mid[1], mid[0], 1.5f, "라벨과 숫자 대문자·숫자 높이 가운데가 같은 y");
        Assert.AreEqual(baseLine[1], baseLine[2], 1.5f, "전체와 큰 숫자 아랫선이 같은 y");

        // 라벨 가로 그라데이션 (글자 전체 폭: 맨 왼쪽 = 시작 색, 맨 오른쪽 = 끝 색)
        TMP_TextInfo info = banner.CountLabel.textInfo;
        TMP_CharacterInfo first = info.characterInfo[0];
        TMP_CharacterInfo lastChar = info.characterInfo[info.characterCount - 1];
        Color32 left = info.meshInfo[first.materialReferenceIndex].colors32[first.vertexIndex];
        Color32 right = info.meshInfo[lastChar.materialReferenceIndex].colors32[lastChar.vertexIndex + 2];
        Assert.AreEqual(colors.labelStart.r, left.r / 255f, 0.03f, "라벨 왼쪽 = 시작 색");
        Assert.AreEqual(colors.labelEnd.g, right.g / 255f, 0.03f, "라벨 오른쪽 = 끝 색");

        // Canvas 안 (1.8초 = 다 나온 상태, 1.175초 = 강조 최고 크기)
        foreach (float t in new[] { 1.175f, 1.8f })
        {
            banner.SetTime(t);
            Rebuild(banner);
            sb.Append($"Canvas 안 ({t:0.000}초): ");
            foreach (RectTransform r in new[] { banner.BandRect, banner.CapsuleRect, banner.LogoRect, banner.ClockRect })
            {
                Rect b = Bounds(r, root);
                bool inside = b.xMin >= -960.5f && b.xMax <= 960.5f && b.yMin >= -540.5f && b.yMax <= 540.5f;
                Assert.IsTrue(inside, $"{r.name} Canvas 밖: {b}");
                sb.Append($"{r.name} x {b.xMin + 960:0}~{b.xMax + 960:0} y {540 - b.yMax:0}~{540 - b.yMin:0} ✔, ");
            }
            sb.AppendLine();
        }
        sb.AppendLine();
    }

    /// <summary>씬 고리 Graphic이 시간표와 같은지 (켜짐, 반지름 · 두께 3 → 1, 메시 정점 = 반지름 ± 두께 ÷ 2, 색 = UITheme ripple)</summary>
    private static void AssertRippleScene(ClearBanner banner, Color rippleColor, float t)
    {
        Assert.AreEqual(ClearBannerTimeline.ActiveRippleCount(t), banner.ActiveRippleCount, $"{t}초 고리 수");
        for (int i = 0; i < banner.Ripples.Length; i++)
        {
            ClearRipple r = ClearBannerTimeline.RippleAt(i, t);
            UIRingGraphic ring = banner.Ripples[i];
            Assert.AreEqual(r.Visible, ring.enabled, $"{t}초 고리 {i + 1}");
            if (!r.Visible) continue;
            Assert.AreEqual(r.Radius, ring.Radius, 1e-3f);
            Assert.AreEqual(r.Thickness, ring.Thickness, 1e-4f, "두께 = 시간표 (3 → 1)");
            AssertMeshEdges(ring);
            Assert.AreEqual(rippleColor.r, ring.color.r, 1e-4f, "색 = UITheme ripple");
            Assert.AreEqual(rippleColor.g, ring.color.g, 1e-4f);
            Assert.AreEqual(rippleColor.b, ring.color.b, 1e-4f);
            Assert.AreEqual(r.Alpha, ring.color.a, 1e-4f);
        }
    }

    /// <summary>메시 정점(번짐 띠 뺀 안 · 밖) 반지름 = 반지름 ∓ 두께 ÷ 2</summary>
    private static void AssertMeshEdges(UIRingGraphic ring)
    {
        UnityEngine.UI.VertexHelper vh = new UnityEngine.UI.VertexHelper();
        typeof(UIRingGraphic).GetMethod("OnPopulateMesh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(UnityEngine.UI.VertexHelper) }, null)
            .Invoke(ring, new object[] { vh });
        UIVertex inner = new UIVertex(), outer = new UIVertex();
        vh.PopulateUIVertex(ref inner, 1);
        vh.PopulateUIVertex(ref outer, 2);
        vh.Dispose();
        Assert.AreEqual(ring.Radius - ring.Thickness * 0.5f, ((Vector2)inner.position).magnitude, 1e-3f, $"{ring.name} 안쪽 정점");
        Assert.AreEqual(ring.Radius + ring.Thickness * 0.5f, ((Vector2)outer.position).magnitude, 1e-3f, $"{ring.name} 바깥 정점");
    }

    /// <summary>고리 Graphic 3개의 메시 만든 횟수 합</summary>
    private static int RippleRebuilds(ClearBanner banner)
    {
        int n = 0;
        foreach (UIRingGraphic g in banner.Ripples) n += g.RebuildCount;
        return n;
    }

    private static string RippleSceneText(ClearBanner banner)
    {
        StringBuilder sb = new StringBuilder(banner.ActiveRippleCount.ToString());
        for (int i = 0; i < banner.Ripples.Length; i++)
        {
            UIRingGraphic ring = banner.Ripples[i];
            if (ring.enabled) sb.Append($" [{i + 1}: r {ring.Radius:0.0} · {ring.Thickness:0.00}px · {ring.color.a:0.00}]");
        }
        return sb.ToString();
    }

    /// <summary>대문자·숫자 높이 가운데와 아랫선 (Canvas 위에서 잰 y, px). '/'와 빈칸은 빼고 잰다</summary>
    private static void Measure(TMP_Text text, RectTransform root, out float middle, out float baseLine)
    {
        TMP_TextInfo info = text.textInfo;
        float top = float.MinValue, bottom = 0f;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible || !char.IsLetterOrDigit(c.character)) continue;
            top = Mathf.Max(top, c.topLeft.y);
            bottom = c.baseLine;
        }
        float topY = root.InverseTransformPoint(text.transform.TransformPoint(new Vector3(0f, top, 0f))).y;
        float baseY = root.InverseTransformPoint(text.transform.TransformPoint(new Vector3(0f, bottom, 0f))).y;
        middle = 540f - (topY + baseY) * 0.5f;
        baseLine = 540f - baseY;
    }

    /// <summary>태그를 뺀 보이는 글자</summary>
    private static string Shown(TMP_Text text)
    {
        text.ForceMeshUpdate();
        return text.GetParsedText();
    }

    private static Rect Bounds(RectTransform r, RectTransform root)
    {
        Vector3[] corners = new Vector3[4];
        r.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector3 c in corners)
        {
            Vector3 p = root.InverseTransformPoint(c);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void Rebuild(ClearBanner banner)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(banner.CapsuleRect);
        Canvas.ForceUpdateCanvases();
    }

    [Test]
    public void Scene_EscIgnoredWhilePlaying()
    {
        SceneSetup[] setup = OpenScene();
        try
        {
            Canvas_InGame canvas = Object.FindFirstObjectByType<Canvas_InGame>();
            InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
            Popup_Pause pause = canvas.GetComponentInChildren<Popup_Pause>(true);
            canvas.Banner.Init();
            canvas.Banner.Play(ClearType.FullCombo, 10, 10);
            canvas.Banner.SetTime(1.2f);
            Assert.IsTrue(canvas.IsClearPlaying);
            LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("곡 끝 연출 중 ESC 무시"));
            scene.OnBack();
            Assert.IsFalse(pause.gameObject.activeSelf, "연출 중 ESC → 일시정지 팝업 안 열림");

            canvas.Banner.SetTime(3.6f);
            Assert.IsTrue(canvas.IsClearPlaying, "사라지지 않음: 결과 씬으로 바뀔 때까지 연출 중");
            Debug.Log("[ClearBannerTest] 연출 중(1.2초) ESC → '곡 끝 연출 중 ESC 무시' 로그, Popup_Pause 닫힌 채");
        }
        finally
        {
            Restore(setup);
        }
    }

    private static SceneSetup[] OpenScene()
    {
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                Assert.Ignore("저장하지 않은 씬이 열려 있어 건너뜁니다 (씬을 저장한 뒤 다시 돌리세요).");
        }
        SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        return setup;
    }

    /// <summary>열려 있던 씬 구성으로 되돌린다 (저장된 씬만. 없으면 빈 씬)</summary>
    private static void Restore(SceneSetup[] setup)
    {
        System.Collections.Generic.List<SceneSetup> saved = new System.Collections.Generic.List<SceneSetup>();
        foreach (SceneSetup s in setup) if (!string.IsNullOrEmpty(s.path)) saved.Add(s);
        if (saved.Count > 0 && !saved.Exists(s => s.isActive)) saved[0].isActive = true;
        if (saved.Count > 0 && saved.Exists(s => s.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(saved.ToArray());
        else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }
}
