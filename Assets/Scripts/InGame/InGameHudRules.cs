using System;

/// <summary>
/// 인게임 곡 정보 패널에 무엇을 보일지 (기획서 3-4 "왼쪽 곡 정보 패널: 공식 채보 / 나만의 채보" 표).
/// </summary>
public struct SongInfoDisplay
{
    /// <summary>뱃지 문구 (공식: 난이도 이름, 나만의 채보: CUSTOM)</summary>
    public string BadgeText;

    /// <summary>뱃지 색을 고를 난이도 순번 (GameConstants.Chart.Difficulties 안의 위치). 나만의 채보·모르는 난이도는 -1</summary>
    public int DifficultyIndex;

    /// <summary>나만의 채보면 true (CUSTOM 색)</summary>
    public bool IsCustom;

    /// <summary>채보 이름을 보일지 (나만의 채보이고 이름이 있을 때만)</summary>
    public bool ShowChartName;

    /// <summary>채보 이름 (ShowChartName일 때만 쓴다)</summary>
    public string ChartName;

    /// <summary>"Lv.3" (항상 보인다)</summary>
    public string LevelText;

    /// <summary>패널 오른쪽 위 테스트 플레이 표시를 켤지</summary>
    public bool ShowTestPlay;

    /// <summary>테스트 플레이 표시 문구 (자동 플레이면 "자동 플레이"를 함께 쓴다)</summary>
    public string TestPlayText;
}

/// <summary>
/// 인게임 화면 표시 규칙 (MonoBehaviour와 떨어진 계산만, EditMode 테스트용).
/// - 곡 정보 패널: 공식 채보 → 난이도 뱃지 + Lv. (채보 이름 숨김), 나만의 채보 → CUSTOM 뱃지 + 채보 이름 + Lv.
///   테스트 플레이·자동 플레이도 같은 규칙이고, 테스트 플레이일 때만 테스트 플레이 표시를 켠다.
/// - 곡 진행 바 비율 = 곡 시간 ÷ 곡 길이 (0~1로 자른다).
/// </summary>
public static class InGameHudRules
{
    /// <summary>
    /// 곡 정보 패널 표시를 정한다.
    /// </summary>
    /// <param name="chartType">채보 종류 (ChartData.type)</param>
    /// <param name="difficulty">난이도 이름 (ChartData.difficulty, 공식 채보만 쓴다)</param>
    /// <param name="chartName">채보 이름 (나만의 채보만 보인다)</param>
    /// <param name="level">레벨</param>
    /// <param name="isTestPlay">테스트 플레이면 true</param>
    /// <param name="isAutoPlay">자동 플레이면 true (테스트 플레이 표시에 "자동 플레이"를 함께 쓴다)</param>
    public static SongInfoDisplay BuildSongInfo(ChartType chartType, string difficulty, string chartName, int level, bool isTestPlay, bool isAutoPlay)
    {
        SongInfoDisplay display = new SongInfoDisplay
        {
            LevelText = string.Format(GameConstants.Play.InGameLevelFormat, level),
            ShowTestPlay = isTestPlay || isAutoPlay,
            TestPlayText = isAutoPlay ? GameConstants.Play.AutoTestPlayLabel : GameConstants.Play.TestPlayLabel
        };

        if (chartType == ChartType.Official)
        {
            string name = string.IsNullOrEmpty(difficulty) ? string.Empty : difficulty.ToUpperInvariant();
            display.BadgeText = name;
            display.DifficultyIndex = Array.IndexOf(GameConstants.Chart.Difficulties, name);
            display.IsCustom = false;
            display.ShowChartName = false;
            display.ChartName = string.Empty;
        }
        else
        {
            display.BadgeText = GameConstants.Play.ChartBadgeCustomText;
            display.DifficultyIndex = -1;
            display.IsCustom = true;
            display.ShowChartName = !string.IsNullOrEmpty(chartName);
            display.ChartName = chartName ?? string.Empty;
        }

        return display;
    }

    /// <summary>
    /// 곡 진행률 (진행 시계 · 일시정지 메뉴 진행 바, 12/3) = 곡 시간 ÷ 마지막 노트 시각 (LastNoteTime). 0 ~ 1로 자른다.
    /// 마지막 노트를 판정한 순간(allJudged, NoteJudge.AllJudged)부터는 1로 고정한다 (일찍 쳐도 그 순간 1, 그 뒤 계속 1).
    /// 마지막 노트 시각이 0 이하(노트 없음)면 판정 완료 전에는 0.
    /// </summary>
    public static float ProgressRatio(double songTime, double lastNoteTime, bool allJudged)
    {
        if (allJudged) return 1f;
        if (lastNoteTime <= 0 || double.IsNaN(songTime)) return 0f;
        double ratio = songTime / lastNoteTime;
        if (ratio < 0) return 0f;
        if (ratio > 1) return 1f;
        return (float)ratio;
    }

    /// <summary>
    /// 마지막 노트 시각 (초, 곡 시간) = 판정할 노트의 끝 시각(롱노트는 EndTime) 중 가장 늦은 값. 판정 시스템(NoteJudge)이 쓰는 노트 시각 그대로라
    /// 곡 offset · 사용자 판정 오프셋이 들어 있고, 테스트 플레이 중간 시작이면 시작 박 앞을 뺀 노트만 본다. 채보를 불러올 때 한 번 계산한다. 노트가 없으면 0.
    /// </summary>
    public static double LastNoteTime(System.Collections.Generic.IReadOnlyList<PlayNote> notes)
    {
        double last = 0;
        if (notes == null) return last;
        for (int i = 0; i < notes.Count; i++)
        {
            double end = Math.Max(notes[i].Time, notes[i].EndTime);
            if (i == 0 || end > last) last = end;
        }
        return last;
    }

    /// <summary>진행 시계 호 Progress_Arc의 fillAmount (Radial360 · 위에서 시계 방향) = 진행률 (0 ~ 1로 자름)</summary>
    public static float ClockFill(float ratio) => Clamp01(ratio);

    /// <summary>진행 시계 바늘 Progress_Hand의 rotation z (도) = −360 × 진행률. 0이면 12시, 0.25면 3시 (−90)</summary>
    public static float ClockHandAngle(float ratio) => -360f * Clamp01(ratio);

    /// <summary>
    /// 진행 시계 퍼센트 숫자 (0 ~ 100 정수, 내림). 곡이 끝나기 전에는 100이 되지 않는다 (0.999 → 99).
    /// 0.37처럼 float로 딱 떨어지지 않는 값이 36으로 내려가지 않게 아주 작은 값을 더해 내린다.
    /// </summary>
    public static int ClockPercent(float ratio) => (int)System.Math.Floor(Clamp01(ratio) * 100.0 + 1e-4);

    private static float Clamp01(float v) => float.IsNaN(v) ? 0f : v < 0f ? 0f : v > 1f ? 1f : v;
}
