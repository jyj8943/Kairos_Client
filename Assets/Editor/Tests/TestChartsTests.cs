using NUnit.Framework;

/// <summary>
/// 테스트용 공식 채보(TestCharts)가 실제로 불러와지는지 확인한다. 공식 채보가 바뀌거나 지워지면 다른 PlayTests보다 여기서 먼저 실패한다.
/// 공식 채보가 추가 · 삭제되면 OfficialChartList_MatchesResources가 TestCharts.OfficialCharts와 달라 실패한다.
/// </summary>
public class TestChartsTests
{
    [Test]
    public void OfficialChart_LoadsFromChartRepository()
    {
        bool loaded = ChartRepository.TryLoad(TestCharts.OfficialSongId, TestCharts.OfficialChartId, ChartType.Official, out ChartData chart, out string error);

        Assert.IsTrue(loaded, $"테스트용 공식 채보를 불러오지 못했습니다 ({error}). 공식 채보가 바뀌었으면 TestCharts와 CLAUDE.md를 같이 고친다.");
        Assert.AreEqual(TestCharts.OfficialSongId, chart.songId);
        Assert.AreEqual(TestCharts.OfficialChartId, chart.chartId);
        Assert.IsNotEmpty(chart.notes, "노트가 있어야 한다");
        Assert.IsTrue(chart.notes.Exists(n => n.type == NoteData.TypeShort), "숏노트가 있어야 한다 (P12가 숏노트만 남겨 쓴다)");
        Assert.IsTrue(chart.notes.Exists(n => n.type == NoteData.TypeLong), "롱노트가 있어야 한다");
    }

    /// <summary>
    /// 실제로 불러지는 공식 채보 목록(OfficialCharts 아래 곡 폴더마다 ChartRepository.GetCharts)이 TestCharts.OfficialCharts와 같은지.
    /// 공식 채보가 추가 · 삭제되면 여기서 먼저 실패해 TestCharts · 주석 · CLAUDE.md를 같이 고치게 한다.
    /// </summary>
    [Test]
    public void OfficialChartList_MatchesResources()
    {
        string root = "Assets/Resources/" + GameConstants.Chart.OfficialResourcesFolder;
        Assert.IsTrue(UnityEditor.AssetDatabase.IsValidFolder(root), "공식 채보 폴더: " + root);

        System.Collections.Generic.List<string> actual = new System.Collections.Generic.List<string>();
        foreach (string folder in UnityEditor.AssetDatabase.GetSubFolders(root))
        {
            string songId = System.IO.Path.GetFileName(folder);
            foreach (ChartData chart in ChartRepository.GetCharts(songId, ChartType.Official))
                actual.Add(songId + "/" + chart.difficulty);
        }

        System.Collections.Generic.List<string> expected = new System.Collections.Generic.List<string>(TestCharts.OfficialCharts);
        System.Collections.Generic.List<string> added = actual.FindAll(id => !expected.Contains(id));
        System.Collections.Generic.List<string> removed = expected.FindAll(id => !actual.Contains(id));
        Assert.IsTrue(added.Count == 0 && removed.Count == 0 && actual.Count == expected.Count,
            $"공식 채보 목록이 바뀌었습니다: 추가 [{string.Join(", ", added)}] / 없어짐 [{string.Join(", ", removed)}]. " +
            "TestCharts.OfficialCharts, TestCharts.cs 주석, CLAUDE.md 작업 확인 규칙 줄을 같이 고친다.");
    }

    [Test]
    public void OfficialChart_IsInOfficialList()
    {
        Assert.IsTrue(ChartRepository.GetCharts(TestCharts.OfficialSongId, ChartType.Official).Exists(c => c.chartId == TestCharts.OfficialChartId),
            "곡 선택 공식 탭 목록에도 있어야 한다");
    }
}
