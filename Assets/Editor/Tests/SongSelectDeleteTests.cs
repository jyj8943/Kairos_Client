using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 곡 선택 채보 삭제 (12/1, 와이어프레임 24) EditMode 확인: 순수 규칙 · 파일 삭제 · 기록 정리.
/// - 채보 이름 말줄임 (TextEllipsisRules, 가짜 폭 · 확인 팝업 본문 TMP 폭)
/// - 지운 뒤 선택 (MyChartListNavigator.ChartAfterDelete): 다음 → 이전 → + 줄
/// - ChartRepository.TryDeleteCustom: 정상(임시 파일 포함) · 공식 거부 · 없는 파일 · 나만의 채보 폴더 밖 경로 거부 (임시 폴더만 쓴다, 실제 사용자 채보는 건드리지 않는다)
/// - 기록 삭제(PlayerRecordBook.Remove) · 마지막 선택 칸 고치기(PlayerDataRules.ForgetDeletedChart)
/// - 확인 팝업 문구 나누기(마지막 '|'), Delete 키 칩 이름 "Del"
/// </summary>
public class SongSelectDeleteTests
{
    private string tempRoot;

    [SetUp]
    public void SetUp()
    {
        tempRoot = Path.Combine(Path.GetTempPath(), "KairosDeleteTest_" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
    }

    // ───── 말줄임 ─────

    /// <summary>글자 하나 = 10px (서로게이트 쌍도 한 글자)</summary>
    private static float FakeWidth(string text) => new System.Globalization.StringInfo(text).LengthInTextElements * 10f;

    [Test]
    public void Ellipsis_ShortName_Unchanged()
    {
        Assert.AreEqual("「짧은 이름」", TextEllipsisRules.FitWrapped("짧은 이름", "「", "」", "…", 480f, FakeWidth));
    }

    [Test]
    public void Ellipsis_LongName_LongestPrefixThatFits()
    {
        string name = new string('가', 60); // 「」 포함 62글자 = 620px
        string fit = TextEllipsisRules.FitWrapped(name, "「", "」", "…", 480f, FakeWidth);
        Assert.AreEqual("「" + new string('가', 45) + "…」", fit, "「 + 45글자 + … + 」 = 48글자 = 480px");
        Assert.LessOrEqual(FakeWidth(fit), 480f);
    }

    [Test]
    public void Ellipsis_SurrogatePair_NotSplit()
    {
        string name = string.Concat(System.Linq.Enumerable.Repeat("😀", 10));
        string fit = TextEllipsisRules.FitWrapped(name, "「", "」", "…", 80f, FakeWidth);
        Assert.AreEqual("「😀😀😀😀😀…」", fit, "「 + 5글자 + … + 」 = 80px");
        Assert.AreEqual(-1, fit.IndexOf('�'));
    }

    [Test]
    public void Ellipsis_TooNarrow_OnlyEllipsis()
    {
        Assert.AreEqual("「…」", TextEllipsisRules.FitWrapped("이름", "「", "」", "…", 15f, FakeWidth));
    }

    /// <summary>확인 팝업 본문(21 굵게) TMP 폭으로 재면 긴 이름은 480 안에서 한 줄, 짧은 이름은 그대로</summary>
    [Test]
    public void Ellipsis_ConfirmMessageFont_FitsOneLine()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/UI/Popup_Confirm.prefab");
        GameObject go = Object.Instantiate(prefab);
        // 팝업은 꺼진 채 저장돼 있어 줄 정보를 못 만든다 → 같은 글꼴 · 크기의 켜진 TMP를 폭 480으로 만들어 줄 수를 본다
        GameObject canvasObject = new GameObject("TestCanvas", typeof(Canvas));
        try
        {
            Popup_Confirm popup = go.GetComponent<Popup_Confirm>();
            TMP_Text source = popup.MessageText;
            TextMeshProUGUI message = new GameObject("Txt_Message", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            message.transform.SetParent(canvasObject.transform, false);
            message.font = source.font;
            message.fontSize = source.fontSize;
            message.fontStyle = source.fontStyle;
            message.textWrappingMode = source.textWrappingMode;
            message.richText = true;
            message.rectTransform.sizeDelta = new Vector2(GameConstants.Confirm.ChartNameMaxWidth, 200f);
            string open = GameConstants.Confirm.ChartNameOpen + GameConstants.Confirm.NoParseOpen;
            string close = GameConstants.Confirm.NoParseClose + GameConstants.Confirm.ChartNameClose;

            string longName = "[채보 이름이 길면 줄임표로 줄인다 · 레벨과 랭크는 항상 보인다] 아주 긴 연습용 채보 이름";
            string fit = TextEllipsisRules.FitWrapped(longName, open, close, GameConstants.Confirm.Ellipsis, GameConstants.Confirm.ChartNameMaxWidth, popup.MeasureMessageWidth);
            StringAssert.EndsWith(GameConstants.Confirm.Ellipsis + close, fit, "긴 이름은 「…」 안에서 줄인다");
            Assert.LessOrEqual(popup.MeasureMessageWidth(fit), GameConstants.Confirm.ChartNameMaxWidth);

            message.text = fit;
            message.ForceMeshUpdate();
            Assert.AreEqual(1, message.textInfo.lineCount, "한 줄");
            Assert.IsFalse(message.isTextOverflowing);

            string cut = fit.Substring(open.Length, fit.Length - open.Length - close.Length - GameConstants.Confirm.Ellipsis.Length);
            StringAssert.StartsWith(cut, longName);
            Debug.Log($"[SongSelectDeleteTests] 말줄임: 폭 {popup.MeasureMessageWidth(fit):0.0}/480, 남은 글자 \"{cut}\", 잘린 글자 \"{longName.Substring(cut.Length)}\"");

            string shortName = "<b>태그 같은 이름</b>";
            string shortFit = TextEllipsisRules.FitWrapped(shortName, open, close, GameConstants.Confirm.Ellipsis, GameConstants.Confirm.ChartNameMaxWidth, popup.MeasureMessageWidth);
            message.text = shortFit;
            message.ForceMeshUpdate();
            Assert.AreEqual("「" + shortName + "」", message.GetParsedText(), "noparse: 서식 태그도 글자 그대로 보인다");
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(canvasObject);
        }
    }

    // ───── 지운 뒤 선택 ─────

    [TestCase(3, 0, 0, TestName = "AfterDelete_First_NextMovesUp")]
    [TestCase(3, 1, 1, TestName = "AfterDelete_Middle_Next")]
    [TestCase(3, 2, 1, TestName = "AfterDelete_Last_Previous")]
    [TestCase(2, 1, 0, TestName = "AfterDelete_LastOfTwo_Previous")]
    [TestCase(1, 0, -1, TestName = "AfterDelete_Only_AddRow")]
    [TestCase(0, 0, -1, TestName = "AfterDelete_Empty_AddRow")]
    public void ChartAfterDelete(int countBefore, int deleted, int expected)
    {
        Assert.AreEqual(expected, MyChartListNavigator.ChartAfterDelete(countBefore, deleted));
    }

    // ───── + 줄 위치 (12/1 고침: 지운 직후 + 줄이 마지막 채보 줄 위에 끼던 문제) ─────

    [TestCase(3, 9, 4, TestName = "AddRowIndex_AfterAnchor_WhenAddRowBelow")]
    [TestCase(3, 4, 4, TestName = "AddRowIndex_AlreadyRightAfter_Stays")]
    [TestCase(3, 0, 3, TestName = "AddRowIndex_AddRowAbove_OneLess")]
    [TestCase(0, 5, 1, TestName = "AddRowIndex_HeaderOnly_RightAfterHeader")]
    public void AddRowSiblingIndex(int anchor, int addRow, int expected)
    {
        Assert.AreEqual(expected, MyChartListNavigator.AddRowSiblingIndex(anchor, addRow));
    }

    /// <summary>
    /// 실제 Transform으로: 꺼진 채 부모에 남은 줄(프레임 끝에 지워질 줄)이 있어도 + 줄이 기준 줄 바로 다음에 놓인다.
    /// 예전 셈(머리 줄 + 채보 수 + 1)이면 + 줄이 마지막 채보 줄 위에 끼는 배치.
    /// </summary>
    [Test]
    public void AddRowSiblingIndex_WithLeftoverInactiveRow_PlacesAfterLastRow()
    {
        GameObject parent = new GameObject("Content");
        try
        {
            Transform header = new GameObject("Header").transform; header.SetParent(parent.transform);
            Transform deleted = new GameObject("Deleted").transform; deleted.SetParent(parent.transform);
            Transform rowA = new GameObject("RowA").transform; rowA.SetParent(parent.transform);
            Transform rowB = new GameObject("RowB").transform; rowB.SetParent(parent.transform);
            Transform nextHeader = new GameObject("NextHeader").transform; nextHeader.SetParent(parent.transform);
            Transform addRow = new GameObject("AddRow").transform; addRow.SetParent(parent.transform);
            deleted.gameObject.SetActive(false);

            // 예전 셈: 머리 줄 0 + 남은 채보 2 + 1 = 3 (+ 줄이 뒤에 있으니 그대로) → RowB 앞
            Assert.AreEqual(3, header.GetSiblingIndex() + 2 + 1, "예전 셈은 RowB(3) 자리");

            addRow.SetSiblingIndex(MyChartListNavigator.AddRowSiblingIndex(rowB.GetSiblingIndex(), addRow.GetSiblingIndex()));
            Assert.AreEqual(rowB.GetSiblingIndex() + 1, addRow.GetSiblingIndex(), "+ 줄 = 마지막 채보 줄 바로 다음");
            Assert.AreEqual(nextHeader.GetSiblingIndex() - 1, addRow.GetSiblingIndex(), "다음 곡 머리 줄 바로 앞");

            // + 줄이 앞(다른 곡 묶음)에서 내려오는 경우
            addRow.SetSiblingIndex(0);
            addRow.SetSiblingIndex(MyChartListNavigator.AddRowSiblingIndex(rowB.GetSiblingIndex(), addRow.GetSiblingIndex()));
            Assert.AreEqual(rowB.GetSiblingIndex() + 1, addRow.GetSiblingIndex(), "위에서 내려와도 마지막 채보 줄 바로 다음");

            // 채보가 없으면 머리 줄 바로 다음
            addRow.SetSiblingIndex(MyChartListNavigator.AddRowSiblingIndex(nextHeader.GetSiblingIndex(), addRow.GetSiblingIndex()));
            Assert.AreEqual(nextHeader.GetSiblingIndex() + 1, addRow.GetSiblingIndex(), "머리 줄 바로 다음");
        }
        finally
        {
            Object.DestroyImmediate(parent);
        }
    }

    // ───── 파일 삭제 ─────

    private string WriteChart(string songId, string chartId)
    {
        string folder = Path.Combine(tempRoot, songId);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, chartId + GameConstants.Chart.FileExtension);
        File.WriteAllText(path, "{}");
        return path;
    }

    [Test]
    public void TryDeleteCustom_DeletesJsonAndTemp()
    {
        string path = WriteChart("song_a", "my_test_delete");
        File.WriteAllText(path + GameConstants.Chart.TempExtension, "{}");
        string other = WriteChart("song_a", "my_test_keep");

        Assert.IsTrue(ChartRepository.TryDeleteCustom(tempRoot, "song_a", "my_test_delete", out string error), error);
        Assert.IsFalse(File.Exists(path), "채보 파일 삭제");
        Assert.IsFalse(File.Exists(path + GameConstants.Chart.TempExtension), "남은 임시 파일도 삭제");
        Assert.IsTrue(File.Exists(other), "다른 채보는 그대로");
        Assert.IsEmpty(error);
    }

    [Test]
    public void TryDeleteCustom_MissingFile_False()
    {
        Directory.CreateDirectory(Path.Combine(tempRoot, "song_a"));
        Assert.IsFalse(ChartRepository.TryDeleteCustom(tempRoot, "song_a", "my_none", out string error));
        Assert.IsNotEmpty(error);
    }

    [TestCase("..", "my_outside", TestName = "TryDeleteCustom_ParentSongId_Rejected")]
    [TestCase("song_a", "../../my_outside", TestName = "TryDeleteCustom_PathInChartId_Rejected")]
    [TestCase("song_a", "..", TestName = "TryDeleteCustom_DotDotChartId_Rejected")]
    [TestCase("", "my_outside", TestName = "TryDeleteCustom_EmptySongId_Rejected")]
    public void TryDeleteCustom_OutsideRoot_Rejected(string songId, string chartId)
    {
        // tempRoot/MyCharts를 루트로 쓰고, 그 밖(tempRoot)에 같은 이름 파일을 둔다
        string root = Path.Combine(tempRoot, "MyCharts");
        Directory.CreateDirectory(Path.Combine(root, "song_a"));
        string outside = Path.Combine(tempRoot, "my_outside" + GameConstants.Chart.FileExtension);
        File.WriteAllText(outside, "{}");

        Assert.IsFalse(ChartRepository.TryDeleteCustom(root, songId, chartId, out string error));
        Assert.IsNotEmpty(error);
        Assert.IsTrue(File.Exists(outside), "나만의 채보 폴더 밖 파일은 그대로");
    }

    [Test]
    public void TryDeleteCustom_OfficialChartId_Rejected()
    {
        string officialPath = ChartRepository.GetOfficialChartPath(TestCharts.OfficialSongId, "NORMAL");
        Assert.IsTrue(File.Exists(officialPath), "공식 채보 파일: " + officialPath);

        Assert.IsFalse(ChartRepository.TryDeleteCustom(TestCharts.OfficialSongId, TestCharts.OfficialChartId, out string error));
        StringAssert.Contains("공식 채보", error);
        Assert.IsTrue(File.Exists(officialPath), "공식 채보 파일은 그대로");
    }

    // ───── 기록 · 마지막 선택 ─────

    [Test]
    public void RecordBook_Remove_OnlyThatChart()
    {
        PlayerRecordBook book = new PlayerRecordBook(new List<ChartRecordData>
        {
            new ChartRecordData { chartId = "my_a", bestScore = 900000 },
            new ChartRecordData { chartId = "my_b", bestScore = 800000 }
        });
        Assert.IsTrue(book.Remove("my_a"));
        Assert.IsNull(book.Find("my_a"));
        Assert.IsNotNull(book.Find("my_b"));
        Assert.IsFalse(book.Remove("my_a"), "두 번째는 지울 것이 없다");
    }

    [Test]
    public void ForgetDeletedChart_CustomSlotPointsDeleted_MovesToReplacement()
    {
        LastSelectionSaveData s = new LastSelectionSaveData();
        s.official = new TabSelectionSaveData { songId = "song_o", chartId = "song_o_normal" };
        s.custom = new TabSelectionSaveData { songId = "song_a", chartId = "my_b" };

        Assert.IsTrue(PlayerDataRules.ForgetDeletedChart(s, "song_a", "my_b", "my_a"));
        Assert.AreEqual("song_a", s.custom.songId);
        Assert.AreEqual("my_a", s.custom.chartId, "같은 곡의 다음 · 이전 채보");
        Assert.AreEqual("song_o_normal", s.official.chartId, "공식 칸은 그대로");

        Assert.IsTrue(PlayerDataRules.ForgetDeletedChart(s, "song_a", "my_a", null));
        Assert.AreEqual("song_a", s.custom.songId);
        Assert.AreEqual(string.Empty, s.custom.chartId, "남은 채보가 없으면 그 곡의 + 줄");
    }

    [Test]
    public void ForgetDeletedChart_OtherChart_Unchanged()
    {
        LastSelectionSaveData s = new LastSelectionSaveData();
        s.custom = new TabSelectionSaveData { songId = "song_a", chartId = "my_keep" };
        Assert.IsFalse(PlayerDataRules.ForgetDeletedChart(s, "song_a", "my_b", "my_a"));
        Assert.AreEqual("my_keep", s.custom.chartId);
    }

    // ───── 문구 · 키 이름 ─────

    [Test]
    public void SplitMessage_UsesLastSeparator()
    {
        Popup_Confirm.SplitMessage("이 채보를 삭제하시겠습니까?\n「A|B」|곡 · Lv. 3", out string body, out string sub);
        Assert.AreEqual("이 채보를 삭제하시겠습니까?\n「A|B」", body, "채보 이름의 '|'는 본문에 남는다");
        Assert.AreEqual("곡 · Lv. 3", sub);
    }

    [Test]
    public void DeleteKey_ShortName_Del()
    {
        Assert.AreEqual("Del", KeyGuideBar.ShortKeyName("Delete"));
        Assert.AreEqual("F1", KeyGuideBar.ShortKeyName("F1"));
    }
}
