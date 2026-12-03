using UnityEngine;

/// <summary>
/// 기어 테두리 · 판정선 · 양옆 틀 · 키 칸 받침 배치 계산 (기획서 3-4 「인게임 리디자인 (12/3)」, 순수 함수 · EditMode 테스트용).
/// 길이는 Gear 로컬 단위(라인 폭 = laneWidth). px는 1080 화면 기준 px이고 unitsPerPx(카메라 높이 ÷ 1080)로 바꾼다.
/// - 양옆 테두리는 라인 바깥 끝에 딱 붙인다: 테두리 가운데 x = ±(라인 폭 × 라인 수 ÷ 2 + 테두리 폭 ÷ 2).
///   4라인 · 라인 폭 1 · 2px(= 2 ÷ 108)이면 ±2.009259 (씬의 ±2.03이면 테두리와 판정선 사이에 약 2px 빈 칸이 생겼다).
/// - 판정선 폭 = 라인 폭 × 라인 수 (테두리 안쪽 끝까지), 두께 = JudgeLineThicknessPx.
/// - 양옆 바깥 틀 가운데 x = ±(테두리 바깥 끝 + 틀 폭 ÷ 2), 판정선 높이 마름모 가운데 x = ±(테두리 가운데 + 10px).
/// - 키 칸 받침 위 끝 y = 키 칸 영역 위 끝 − 위아래 여백 8px + 6px. 라인 빛 기둥은 받침 위 끝(1px 겹침) ~ 판정선 + 324px.
/// </summary>
public static class GearLayoutRules
{
    /// <summary>라인 바깥 끝 x (양수, 오른쪽) = 라인 폭 × 라인 수 ÷ 2</summary>
    public static float LaneEdgeX(float laneWidth, int laneCount) => laneWidth * laneCount * 0.5f;

    /// <summary>오른쪽 테두리 가운데 x (왼쪽은 부호만 반대)</summary>
    public static float BorderCenterX(float laneWidth, int laneCount, float borderWidth) => LaneEdgeX(laneWidth, laneCount) + borderWidth * 0.5f;

    /// <summary>판정선 크기 (폭 = 라인 폭 × 라인 수, 두께 = px × unitsPerPx)</summary>
    public static Vector2 JudgeLineSize(float laneWidth, int laneCount, float thicknessPx, float unitsPerPx)
        => new Vector2(laneWidth * laneCount, thicknessPx * unitsPerPx);

    /// <summary>오른쪽 바깥 틀 가운데 x = 테두리 바깥 끝 + 틀 폭 ÷ 2</summary>
    public static float SideFrameCenterX(float laneWidth, int laneCount, float borderWidth, float frameWidth)
        => LaneEdgeX(laneWidth, laneCount) + borderWidth + frameWidth * 0.5f;

    /// <summary>오른쪽 판정선 높이 마름모 가운데 x = 테두리 가운데 + 바깥으로 offset</summary>
    public static float JudgeDiamondCenterX(float laneWidth, int laneCount, float borderWidth, float offset)
        => BorderCenterX(laneWidth, laneCount, borderWidth) + offset;

    /// <summary>키 칸 받침 위 끝 y = 키 칸 영역 위 끝(keyCellTopY) − 키 칸 위아래 여백 + 받침이 키 칸 위로 나오는 길이 (모두 월드 길이)</summary>
    public static float KeyPlateTopY(float keyCellTopY, float cellPadding, float plateAbove) => keyCellTopY - cellPadding + plateAbove;

    /// <summary>
    /// 라인 빛 기둥(pivot이 아래 끝인 세로 그라데이션)의 아래 끝 y와 세로 길이.
    /// 아래 끝 = 받침 위 끝 − overlap (받침이 덮는다), 위 끝 = 판정선 y + aboveJudge, 길이 = 위 끝 − 아래 끝 (0 아래로 내려가지 않음).
    /// </summary>
    public static void LaneGlowSpan(float judgeLineY, float plateTopY, float aboveJudge, float overlap, out float bottomY, out float height)
    {
        bottomY = plateTopY - overlap;
        height = Mathf.Max(0f, judgeLineY + aboveJudge - bottomY);
    }

    /// <summary>키 칸 받침 폭: 왼쪽 테두리 가운데 − overhang ~ 오른쪽 테두리 가운데 + overhang</summary>
    public static float KeyPlateWidth(float laneWidth, int laneCount, float borderWidth, float overhang)
        => (BorderCenterX(laneWidth, laneCount, borderWidth) + overhang) * 2f;
}
