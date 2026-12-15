using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 곡 선택 개편 (11/25) 규칙 EditMode 확인.
/// 1. BPM 표기(BpmDisplayRules): Main(사람이 정한 displayBpm 우선, 0 이하면 첫 구간) / Range(구간 최소 ~ 최대 정수 반올림) / 나만의 채보 / 끝자리 0 제거 / 곡 데이터 검사
/// 2. 최대 콤보(ChartData.maxCombo): 숏노트만 / 롱노트 유지 틱 포함 / 인게임(NoteJudge + ScoreCalculator)과 같은 값 (BPM 변속 포함)
/// 3. 마지막 수정 시각: 저장하면 updatedAt 기록 / 없으면 파일 시각 / 표시 형식
/// 4. 글자 형식: MAX COMBO 칸, + 줄 위쪽 숫자
/// 파일은 테스트용 곡 폴더(MyCharts/__test_redesign__)에만 쓰고 지운다.
/// </summary>
public class SongSelectRedesignTests
{
    private const string TestSongId = "__test_redesign__";

    [SetUp]
    public void SetUp()
    {
        DeleteFolder();
    }

    [TearDown]
    public void TearDown()
    {
        DeleteFolder();
    }

    private static void DeleteFolder()
    {
        string folder = ChartRepository.GetSongFolder(TestSongId, ChartType.Custom);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    private static List<TimingPointData> Points(params float[] bpms)
    {
        List<TimingPointData> list = new List<TimingPointData>();
        for (int i = 0; i < bpms.Length; i++) list.Add(new TimingPointData { beat = i * 4f, bpm = bpms[i] });
        return list;
    }

    private static NoteData Short(float beat, int lane) => new NoteData { beat = beat, lane = lane, type = NoteData.TypeShort };

    private static NoteData Long(float beat, float endBeat, int lane) => new NoteData { beat = beat, endBeat = endBeat, lane = lane, type = NoteData.TypeLong };

    private static ChartData Chart(string chartId, List<TimingPointData> points, params NoteData[] notes)
    {
        return new ChartData
        {
            chartId = chartId, songId = TestSongId, type = ChartData.TypeCustom, chartName = "개편 테스트", level = 5,
            timingPoints = points, notes = new List<NoteData>(notes)
        };
    }

    private static ChartData SaveAndLoad(ChartData chart)
    {
        Assert.IsTrue(ChartRepository.TrySave(chart, out string saveError), saveError);
        Assert.IsTrue(ChartRepository.TryLoad(TestSongId, chart.chartId, ChartType.Custom, out ChartData loaded, out string loadError), loadError);
        return loaded;
    }

    // ───── 1. BPM 표기 ─────

    /// <summary>Range 표기 기대값 (~는 연한 색)</summary>
    private static string RangeText(string min, string max)
    {
        return string.Format(GameConstants.SongSelect.BpmRangeFormat, min, max, ColorUtility.ToHtmlStringRGB(UITheme.Current.textMuted));
    }

    /// <summary>표기 방식 · 대표 BPM을 정한 테스트용 곡</summary>
    private static SongData CreateSong(SongBpmDisplay display, float displayBpm)
    {
        SongData song = ScriptableObject.CreateInstance<SongData>();
        SerializedObject serialized = new SerializedObject(song);
        serialized.FindProperty("bpm").floatValue = 146.77f;
        serialized.FindProperty("bpmDisplay").enumValueIndex = (int)display;
        serialized.FindProperty("displayBpm").floatValue = displayBpm;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return song;
    }

    [Test]
    public void Bpm_Main_UsesDisplayBpm_RegardlessOfSections()
    {
        Assert.AreEqual("150", BpmDisplayRules.Format(Points(150.61f), SongBpmDisplay.Main, 150f), "구간 1개여도 대표 BPM 우선");
        Assert.AreEqual("150", BpmDisplayRules.Format(Points(150.07f, 150.68f, 151.2f), SongBpmDisplay.Main, 150f), "구간 여러 개");
        Assert.AreEqual("216", BpmDisplayRules.Format(Points(120f, 180f), SongBpmDisplay.Main, 216f), "구간 값과 크게 달라도 그대로");
        Assert.AreEqual("150", BpmDisplayRules.Format(new List<TimingPointData>(), SongBpmDisplay.Main, 150f), "구간이 없어도 대표 BPM");
    }

    [Test]
    public void Bpm_Main_NoDisplayBpm_FirstSectionOrEmpty()
    {
        Assert.AreEqual("120", BpmDisplayRules.Format(Points(120f, 180f), SongBpmDisplay.Main, 0f), "0 → 첫 구간");
        Assert.AreEqual("180", BpmDisplayRules.Format(Points(180f, 120f), SongBpmDisplay.Main, -1f), "음수 → 첫 구간");
        Assert.AreEqual(GameConstants.SongSelect.EmptyValue, BpmDisplayRules.Format(new List<TimingPointData>(), SongBpmDisplay.Main, 0f), "구간 없음");
        Assert.AreEqual(GameConstants.SongSelect.EmptyValue, BpmDisplayRules.Format(null, SongBpmDisplay.Main, 0f), "구간 목록 null");
    }

    [Test]
    public void Bpm_Range_RoundedMinToMax_MutedTilde()
    {
        Assert.AreEqual(RangeText("147", "150"), BpmDisplayRules.Format(Points(148f, 150.38f, 146.77f), SongBpmDisplay.Range, 145f), "정수 반올림, 대표 BPM은 쓰지 않음");
        Assert.AreEqual("150", BpmDisplayRules.Format(Points(149.6f, 150.4f), SongBpmDisplay.Range, 145f), "반올림한 숫자가 같으면 하나만");
        Assert.AreEqual("151", BpmDisplayRules.Format(Points(150.61f), SongBpmDisplay.Range, 145f), "구간 1개");
        Assert.AreEqual(GameConstants.SongSelect.EmptyValue, BpmDisplayRules.Format(new List<TimingPointData>(), SongBpmDisplay.Range, 145f), "구간 없음");
    }

    [Test]
    public void Bpm_Range_HalfRoundsUp()
    {
        Assert.AreEqual(RangeText("147", "149"), BpmDisplayRules.Format(Points(146.5f, 148.5f), SongBpmDisplay.Range, 0f), ".5는 짝수 쪽이 아니라 올림");
        Assert.AreEqual(RangeText("146", "148"), BpmDisplayRules.Format(Points(146.49f, 148.49f), SongBpmDisplay.Range, 0f), ".49는 내림");
    }

    [Test]
    public void Bpm_CustomChart_MainUsesSong_RangeUsesChart()
    {
        ChartData custom = Chart("my_bpm", Points(180.2f, 199.7f));
        SongData main = CreateSong(SongBpmDisplay.Main, 145f);
        SongData range = CreateSong(SongBpmDisplay.Range, 145f);
        try
        {
            Assert.AreEqual("145", BpmDisplayRules.Format(main, custom), "Main은 채보 구간과 상관없이 곡의 대표 BPM");
            Assert.AreEqual(RangeText("180", "200"), BpmDisplayRules.Format(range, custom), "Range는 그 채보의 구간");
            Assert.AreEqual("147", BpmDisplayRules.Format(range, null), "채보가 없으면 곡의 구간");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(main);
            UnityEngine.Object.DestroyImmediate(range);
        }
    }

    [Test]
    public void Bpm_TrailingZerosRemoved_MaxTwoDecimals()
    {
        Assert.AreEqual("156", BpmDisplayRules.Format(Points(150f), SongBpmDisplay.Main, 156.00f));
        Assert.AreEqual("148.2", BpmDisplayRules.Format(Points(148.20f), SongBpmDisplay.Main, 0f));
        Assert.AreEqual("150.07", BpmDisplayRules.Format(Points(150.068f), SongBpmDisplay.Main, 0f));
    }

    [Test]
    public void SongDatabase_AllSongsHaveDisplayBpm()
    {
        SongDatabase database = AssetDatabase.LoadAssetAtPath<SongDatabase>("Assets/Data/Songs/SongDatabase.asset");
        Assert.IsNotNull(database, "곡 목록");
        Assert.Greater(database.Songs.Count, 0, "곡 목록이 비어 있지 않음");
        foreach (SongData song in database.Songs)
            Assert.IsTrue(SongManager.HasDisplayBpm(song), $"{song.name}: 대표 BPM이 비어 있음");

        SongData empty = CreateSong(SongBpmDisplay.Main, 0f);
        try
        {
            Assert.IsFalse(SongManager.HasDisplayBpm(empty), "0이면 경고 대상");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(empty);
        }
    }

    // ───── 2. 최대 콤보 ─────

    /// <summary>인게임(InGameScene)과 같은 순서로 만든 점수 계산기의 MaxPossibleCombo</summary>
    private static int InGameMaxCombo(ChartData chart)
    {
        TimingMap timing = TimingMap.FromChart(chart, 137);
        NoteJudge judge = new NoteJudge(PlayNoteBuilder.Build(chart.notes, timing, out _), GameConstants.Editor.LaneCount, new JudgeWindows());
        return new ScoreCalculator(judge.TotalCount, judge.TotalTicks).MaxPossibleCombo;
    }

    [Test]
    public void MaxCombo_ShortOnly_EqualsNoteCount()
    {
        ChartData loaded = SaveAndLoad(Chart("my_short", Points(150f), Short(0f, 0), Short(1f, 1), Short(1f, 2)));
        Assert.AreEqual(3, loaded.maxCombo);
        Assert.AreEqual(InGameMaxCombo(loaded), loaded.maxCombo);
    }

    [Test]
    public void MaxCombo_LongNote_IncludesHoldTicks()
    {
        // 0 → 2박: 0.25 ~ 1.75박 7틱, 4 → 4.25박: 0틱
        ChartData loaded = SaveAndLoad(Chart("my_long", Points(150f, 75f), Long(0f, 2f, 0), Long(4f, 4.25f, 1), Short(5f, 2)));
        Assert.AreEqual(3 + 7, loaded.maxCombo);
        Assert.AreEqual(InGameMaxCombo(loaded), loaded.maxCombo, "BPM 변속이 있어도 인게임과 같음");
        StringAssert.DoesNotContain("maxCombo", JsonUtility.ToJson(loaded), "파일에는 저장하지 않는다");
    }

    [Test]
    public void MaxCombo_OfficialNormal_EqualsInGame()
    {
        ChartData chart = ChartRepository.GetCharts(TestCharts.OfficialSongId, ChartType.Official).Find(c => c.chartId == TestCharts.OfficialChartId);
        Assert.IsNotNull(chart);
        Assert.Greater(chart.maxCombo, chart.notes.Count - 1);
        Assert.AreEqual(InGameMaxCombo(chart), chart.maxCombo);
        Debug.Log($"[SongSelectRedesignTest] {chart.chartId}: 노트 {chart.notes.Count}, 최대 콤보 {chart.maxCombo}, 인게임 {InGameMaxCombo(chart)}");
    }

    // ───── 3. 마지막 수정 시각 ─────

    [Test]
    public void UpdatedAt_WrittenOnSave()
    {
        DateTime before = DateTime.UtcNow.AddSeconds(-2);
        ChartData loaded = SaveAndLoad(Chart("my_time", Points(150f), Short(0f, 0)));
        Assert.IsTrue(ChartTimeRules.TryParse(loaded.updatedAt, out DateTime utc), loaded.updatedAt);
        Assert.AreEqual(DateTimeKind.Utc, utc.Kind);
        StringAssert.EndsWith("Z", loaded.updatedAt);
        Assert.That(utc, Is.InRange(before, DateTime.UtcNow.AddSeconds(2)));

        // 파일 시각이 달라져도 저장한 값이 기준
        File.SetLastWriteTimeUtc(ChartRepository.GetChartPath(TestSongId, loaded.chartId, ChartType.Custom), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.AreEqual(utc, ChartRepository.GetUpdatedAtUtc(loaded));
    }

    [Test]
    public void UpdatedAt_Missing_UsesFileTime()
    {
        ChartData loaded = SaveAndLoad(Chart("my_old", Points(150f), Short(0f, 0)));
        string path = ChartRepository.GetChartPath(TestSongId, loaded.chartId, ChartType.Custom);

        // 예전 채보: updatedAt 줄이 없는 파일
        List<string> lines = new List<string>(File.ReadAllLines(path));
        int index = lines.FindIndex(line => line.Contains("\"updatedAt\""));
        Assert.GreaterOrEqual(index, 0, "저장한 파일에 updatedAt이 있다");
        string before = lines[index - 1];
        if (!lines[index].TrimEnd().EndsWith(",")) lines[index - 1] = before.TrimEnd().TrimEnd(',');
        lines.RemoveAt(index);
        File.WriteAllText(path, string.Join("\n", lines));
        DateTime fileTime = new DateTime(2026, 11, 15, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, fileTime);

        Assert.IsTrue(ChartRepository.TryLoad(TestSongId, loaded.chartId, ChartType.Custom, out ChartData old, out string error), error);
        Assert.IsTrue(string.IsNullOrEmpty(old.updatedAt));
        Assert.AreEqual(fileTime, ChartRepository.GetUpdatedAtUtc(old));
        Assert.AreEqual(fileTime.ToLocalTime().ToString("MM/dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), ChartTimeRules.ToDisplay(ChartRepository.GetUpdatedAtUtc(old)));
        Assert.AreEqual(fileTime, ChartTimeRules.Resolve("이상한 값", fileTime), "읽을 수 없는 값도 파일 시각");
        Assert.AreEqual(GameConstants.SongSelect.EmptyValue, ChartTimeRules.ToDisplay(null));
    }

    // ───── 4. 글자 형식 ─────

    [Test]
    public void ComboAndCountFormats()
    {
        Assert.AreEqual("812 <size=16><color=#7A7390>/ 1320</color></size>", SongSelectRecordFormat.FormatComboOfMax("812", 1320, "7A7390"));
        Assert.AreEqual("곡 01 / 08 · 새 채보 생성", Canvas_SongSelect.FormatNewChartCount(0, 8));
        Assert.AreEqual("MY CHART · 새 채보 생성", GameConstants.SongSelect.NewChartHeader);
        foreach (string text in new[] { GameConstants.SongSelect.NewChartRowLabel, GameConstants.SongSelect.NewChartCardTitle, GameConstants.SongSelect.NewChartStartLabel, GameConstants.SongSelect.NewChartTitle })
            Assert.AreEqual("새 채보 생성", text);
    }
}
