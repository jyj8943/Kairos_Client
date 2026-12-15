using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>BPM 표기 방식 (기획서 2-2 「BPM 표기」)</summary>
public enum SongBpmDisplay
{
    /// <summary>대표: 사람이 정한 대표 BPM(SongData.DisplayBpm) 하나. 변동이 작은 곡</summary>
    Main,

    /// <summary>범위: 고른 채보의 BPM 구간 최소 ~ 최대 (정수 반올림). 변동이 큰 곡</summary>
    Range
}

/// <summary>
/// BPM 표기 (기획서 2-2, 11/25). 상태가 없는 순수 함수라 EditMode 테스트로 검사할 수 있다.
/// - 화면 BPM은 곡마다 사람이 정한다. 대표 BPM = Suno에 요청한 BPM이고, BPM 구간(변속 실측치)에서 대표값을 골라 오지 않는다
/// - Main: 곡의 displayBpm 하나 (구간 수 · 구간 값과 상관없이 우선, 나만의 채보도 같다). displayBpm이 0 이하면 첫 구간 값, 구간도 없으면 "―"
/// - Range: 고른 채보(없으면 곡)의 구간 최소 · 최대를 각각 정수로 반올림해 "최소 ~ 최대" (~는 연한 색 UITheme.textMuted 리치 텍스트).
///   반올림한 두 숫자가 같으면 하나만, 구간이 없으면 "―". 나만의 채보는 그 채보의 구간이라 공식 채보와 다르게 나올 수 있다
/// - 표시 전용이다. 판정 · 노트 시각 · 시작 메트로놈 같은 타이밍 계산에는 쓰지 않는다
/// </summary>
public static class BpmDisplayRules
{
    /// <summary>곡의 표기 방식대로 표기한다. 구간이 필요하면 채보(없으면 곡)의 구간을 쓴다</summary>
    public static string Format(SongData song, ChartData chart)
    {
        if (song == null) return GameConstants.SongSelect.EmptyValue;

        IReadOnlyList<TimingPointData> points = chart != null && chart.timingPoints != null && chart.timingPoints.Count > 0
            ? chart.timingPoints
            : song.TimingPoints;
        return Format(points, song.BpmDisplay, song.DisplayBpm);
    }

    /// <summary>구간 목록 · 방식 · 대표 BPM으로 표기한다</summary>
    public static string Format(IReadOnlyList<TimingPointData> points, SongBpmDisplay display, float displayBpm)
    {
        if (display == SongBpmDisplay.Main)
        {
            float main = displayBpm > 0f ? displayBpm : GetFirst(points);
            return main > 0f ? SongData.FormatBpm(main) : GameConstants.SongSelect.EmptyValue;
        }

        if (!TryGetRange(points, out float min, out float max)) return GameConstants.SongSelect.EmptyValue;

        string minText = FormatRounded(min);
        string maxText = FormatRounded(max);
        return minText == maxText
            ? minText
            : string.Format(GameConstants.SongSelect.BpmRangeFormat, minText, maxText, ColorUtility.ToHtmlStringRGB(UITheme.Current.textMuted));
    }

    /// <summary>쓸 수 있는 첫 구간의 BPM. 없으면 0</summary>
    private static float GetFirst(IReadOnlyList<TimingPointData> points)
    {
        if (points == null) return 0f;

        for (int i = 0; i < points.Count; i++)
            if (IsUsable(points[i])) return points[i].bpm;
        return 0f;
    }

    /// <summary>정수로 반올림한 표기. .5는 올린다 (Mathf.RoundToInt는 .5를 짝수로 보내서 쓰지 않는다)</summary>
    private static string FormatRounded(float bpm)
    {
        return Math.Round((decimal)bpm, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
    }

    /// <summary>구간의 최소 · 최대. 쓸 구간이 없으면 false</summary>
    private static bool TryGetRange(IReadOnlyList<TimingPointData> points, out float min, out float max)
    {
        min = float.MaxValue;
        max = 0f;
        if (points == null) return false;

        for (int i = 0; i < points.Count; i++)
        {
            if (!IsUsable(points[i])) continue;
            min = Mathf.Min(min, points[i].bpm);
            max = Mathf.Max(max, points[i].bpm);
        }
        return max > 0f;
    }

    private static bool IsUsable(TimingPointData point)
    {
        return point != null && point.bpm > 0f;
    }
}
