using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 인게임 리디자인 (12/3, 기획서 3-4) 계산 EditMode 확인.
/// 1. 진행 시계: 진행 0 · 0.37 · 1에서 호 fillAmount · 바늘 각도 · 퍼센트 숫자, 범위 밖 · NaN 자르기
/// 2. FAST/SLOW 게이지 비율 (ResultFormat.TryGetFastRatio): 0/0 · 1/0 · 31/24
/// 3. 기어 배치: 테두리 x ±2.009259 (라인 폭 1, 2px), 판정선 폭 = 라인 폭 × 4, 두께 18px, 양옆 틀 · 마름모 · 받침 x
/// 3-1. 라인 빛 기둥: 아래 끝 = 받침 위 끝 − 1px (판정선 아래 62px까지 이어짐), 위 끝 = 판정선 + 324px (예전 그대로)
/// 4. 정보 카드 3장 높이 + 간격 = 묶음 높이 702 (y 189 ~ 891, 화면 세로 가운데)
/// </summary>
public class InGameRedesignTests
{
    /// <summary>1080 화면 기준 1px의 월드 길이 (카메라 orthographicSize 5 → 높이 10)</summary>
    private const float UnitsPerPx = 10f / 1080f;

    // ───── 1. 진행 시계 ─────

    [TestCase(0f, 0f, 0f, 0)]
    [TestCase(0.37f, 0.37f, -133.2f, 37)]
    [TestCase(1f, 1f, -360f, 100)]
    public void Clock_FillAngleText(float ratio, float fill, float angle, int percent)
    {
        Assert.AreEqual(fill, InGameHudRules.ClockFill(ratio), 1e-6f, "fillAmount");
        Assert.AreEqual(angle, InGameHudRules.ClockHandAngle(ratio), 1e-3f, "바늘 rotation z");
        Assert.AreEqual(percent, InGameHudRules.ClockPercent(ratio), "퍼센트");
        Debug.Log($"[InGameRedesignTest] 진행 {ratio}: fillAmount {InGameHudRules.ClockFill(ratio):0.000}, 바늘 {InGameHudRules.ClockHandAngle(ratio):0.0}°, {InGameHudRules.ClockPercent(ratio)}%");
    }

    [Test]
    public void Clock_ClampsAndFloors()
    {
        Assert.AreEqual(0f, InGameHudRules.ClockFill(-0.2f), "시작 전 0");
        Assert.AreEqual(1f, InGameHudRules.ClockFill(1.3f), "끝 뒤 1");
        Assert.AreEqual(0f, InGameHudRules.ClockFill(float.NaN), "NaN은 0");
        Assert.AreEqual(-360f, InGameHudRules.ClockHandAngle(2f), 1e-4f);
        Assert.AreEqual(99, InGameHudRules.ClockPercent(0.999f), "끝나기 전에는 100이 되지 않는다 (내림)");
        Assert.AreEqual(25, InGameHudRules.ClockPercent(0.25f));
        Assert.AreEqual(-90f, InGameHudRules.ClockHandAngle(0.25f), 1e-4f, "0.25 = 3시");
        // 진행률 = 곡 시간 ÷ 마지막 노트 시각 (InGameHudRules.ProgressRatio)
        Assert.AreEqual(37, InGameHudRules.ClockPercent(InGameHudRules.ProgressRatio(37.0, 100.0, false)));
    }

    // ───── 2. FAST/SLOW 게이지 ─────

    [TestCase(0, 0, false, 0f)]
    [TestCase(1, 0, true, 1f)]
    [TestCase(31, 24, true, 31f / 55f)]
    public void FastSlowGauge_Ratio(int fast, int slow, bool hasData, float fastRatio)
    {
        Assert.AreEqual(hasData, ResultFormat.TryGetFastRatio(fast, slow, out float ratio));
        Assert.AreEqual(fastRatio, ratio, 1e-6f, "FAST 비율");
        float slowRatio = hasData ? 1f - ratio : 0f;
        Debug.Log($"[InGameRedesignTest] FAST/SLOW {fast}/{slow}: 막대 {(hasData ? "채움" : "빈 막대")}, FAST {ratio:0.0000} · SLOW {slowRatio:0.0000}");
    }

    // ───── 3. 기어 배치 ─────

    [Test]
    public void Gear_BorderJudgeLineFrames()
    {
        const int lanes = 4;
        float border = GameConstants.Play.GearBorderWidthPx * UnitsPerPx;
        Assert.AreEqual(2f, GearLayoutRules.LaneEdgeX(1f, lanes), 1e-6f, "라인 바깥 끝");
        Assert.AreEqual(2.009259f, GearLayoutRules.BorderCenterX(1f, lanes, border), 1e-6f, "테두리 가운데 x = 라인 폭 × 2 + 테두리 폭 ÷ 2");

        Vector2 judge = GearLayoutRules.JudgeLineSize(1f, lanes, GameConstants.Play.JudgeLineThicknessPx, UnitsPerPx);
        Assert.AreEqual(4f, judge.x, 1e-6f, "판정선 폭 = 라인 폭 × 4");
        Assert.AreEqual(18f, GameConstants.Play.JudgeLineThicknessPx, "판정선 두께 18px");
        Assert.AreEqual(18f * UnitsPerPx, judge.y, 1e-6f);
        Assert.AreEqual(GearLayoutRules.BorderCenterX(1f, lanes, border) - border * 0.5f, judge.x * 0.5f, 1e-6f, "판정선 끝 = 테두리 안쪽 끝 (빈 칸 없음)");

        float frame = GameConstants.Play.GearSideFrameWidthPx * UnitsPerPx;
        Assert.AreEqual(2f + border + frame * 0.5f, GearLayoutRules.SideFrameCenterX(1f, lanes, border, frame), 1e-6f, "틀은 테두리 바깥에 붙는다");
        Assert.AreEqual(2.009259f + 10f * UnitsPerPx, GearLayoutRules.JudgeDiamondCenterX(1f, lanes, border, GameConstants.Play.GearJudgeDiamondOffsetPx * UnitsPerPx), 1e-6f, "마름모 x = 테두리 + 10px");
        Assert.AreEqual((2.009259f + 18f * UnitsPerPx) * 2f, GearLayoutRules.KeyPlateWidth(1f, lanes, border, GameConstants.Play.KeyPlateOverhangPx * UnitsPerPx), 1e-5f, "받침 = 테두리 −18 ~ +18");

        Debug.Log($"[InGameRedesignTest] 테두리 x ±{GearLayoutRules.BorderCenterX(1f, lanes, border):0.000000}, 판정선 {judge.x:0.###} × {judge.y / UnitsPerPx:0.#}px, " +
                  $"틀 x ±{GearLayoutRules.SideFrameCenterX(1f, lanes, border, frame):0.000000}");
    }

    /// <summary>1080 화면 위에서 잰 y (px) = 540 − 월드 y ÷ unitsPerPx (카메라 가운데 y 0)</summary>
    private static float TopPx(float worldY, float unitsPerPx) => 540f - worldY / unitsPerPx;

    [Test]
    public void Gear_LaneGlowReachesKeyPlate()
    {
        // 카메라 높이 10(orthographicSize 5)이면 화면 해상도와 상관없이 같은 월드 값이다 (가로만 달라짐). 다른 높이에서도 px 값이 같은지 본다
        foreach (float cameraHeight in new[] { 10f, 7.2f })
        {
            float unitsPerPx = cameraHeight / GameConstants.Play.KeyCellReferenceHeightPx;
            float screenBottom = -cameraHeight * 0.5f;
            float judgeY = screenBottom + 180f * unitsPerPx; // 판정선 = 화면 아래에서 180px (씬 −3.3333 / 높이 10)
            float keyCellTop = screenBottom + GameConstants.Play.KeyCellHeightPx * unitsPerPx;
            float plateTop = GearLayoutRules.KeyPlateTopY(keyCellTop, GameConstants.Play.KeyCellVerticalPaddingPx * unitsPerPx, GameConstants.Play.KeyPlateTopAbovePx * unitsPerPx);
            GearLayoutRules.LaneGlowSpan(judgeY, plateTop, GameConstants.Play.LaneGlowAboveJudgePx * unitsPerPx, GameConstants.Play.LaneGlowPlateOverlapPx * unitsPerPx,
                out float bottom, out float height);

            Assert.AreEqual(962f, TopPx(plateTop, unitsPerPx), 1e-2f, "받침 위 끝 = 키 칸 영역 위 960px + 여백 8 − 6");
            Assert.AreEqual(963f, TopPx(bottom, unitsPerPx), 1e-2f, "빛 기둥 아래 끝 = 받침 위 끝 + 1px 겹침");
            Assert.LessOrEqual(bottom, plateTop, "아래 끝 ~ 받침 위 끝 틈 0 이하");
            Assert.AreEqual(576f, TopPx(bottom + height, unitsPerPx), 1e-2f, "위 끝 = 판정선 900 − 324 = 576px (예전 그대로)");
            Assert.AreEqual(387f, height / unitsPerPx, 1e-2f, "세로 324 → 387px");
            Debug.Log($"[InGameRedesignTest] 라인 빛 기둥 (카메라 높이 {cameraHeight}): 아래 끝 {TopPx(bottom, unitsPerPx):0.##}px · 위 끝 {TopPx(bottom + height, unitsPerPx):0.##}px · " +
                      $"판정선 {TopPx(judgeY, unitsPerPx):0.##}px · 받침 위 끝 {TopPx(plateTop, unitsPerPx):0.##}px · 길이 {height / unitsPerPx:0.##}px");
        }

        GearLayoutRules.LaneGlowSpan(0f, 1f, 0.5f, 0f, out _, out float clamped);
        Assert.AreEqual(0f, clamped, "위 끝이 아래 끝보다 낮으면 길이 0");
    }

    // ───── 4. 정보 카드 묶음 ─────

    [Test]
    public void InfoCards_HeightFitsCenter()
    {
        float sum = GameConstants.InGameInfoCard.SongInfoHeightPx + GameConstants.InGameInfoCard.ScoreJudgeHeightPx
                    + GameConstants.InGameInfoCard.SpeedBrightnessHeightPx + GameConstants.InGameInfoCard.SpacingPx * 2f;
        Assert.AreEqual(GameConstants.InGameInfoCard.GroupHeightPx, sum, 1e-4f, "150 + 444 + 72 + 18 × 2 = 702");
        float top = (1080f - sum) * 0.5f;
        Assert.AreEqual(189f, top, 1e-4f, "세로 가운데: 위 189");
        Assert.AreEqual(891f, top + sum, 1e-4f, "아래 891");
    }
}
