using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 긴 제목 전광판(UIMarqueeText)의 화면 연결 확인 (EnterPlayMode). 시간표 · 판단은 MarqueeTests(EditMode), 결과 화면은 ResultIntroPlayTests I6.
/// 곡 선택(옛 M1)은 공식 채보 진입과 합쳐 SongSelectOfficialPlayTests.SongSelect_Official_MarqueeCrossfadeMaxComboEnter로 옮겼다.
/// - M2 인게임 · 일시정지 · 곡 로딩 · 에디터: 긴 제목은 흐르고 짧은 제목은 그대로
/// </summary>
[PlayerDataGuard]
public class MarqueePlayTests
{
    private const string LongTitle = "Send My Love Tonight";
    private const string VeryLongTitle = "Send My Love Tonight (Extended Hyper Midnight Drive Remix for the Endless Night in the City)";
    private const string ShortTitle = "Critical Velocity";
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        if (UnityEngine.InputSystem.Mouse.current != null) UnityEngine.InputSystem.InputSystem.DisableDevice(UnityEngine.InputSystem.Mouse.current);
        yield return WaitManagers();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (UnityEngine.InputSystem.InputDevice device in UnityEngine.InputSystem.InputSystem.devices)
        {
            if (device is UnityEngine.InputSystem.Mouse && !device.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(device);
        }
        yield return new ExitPlayMode();
    }

    private static IEnumerator Wait(float seconds)
    {
        float until = Time.unscaledTime + seconds;
        while (Time.unscaledTime < until) yield return null;
    }

    private static UIMarqueeText MarqueeOf(TMP_Text text)
    {
        UIMarqueeText marquee = text.GetComponentInParent<UIMarqueeText>(true);
        Assert.IsNotNull(marquee, text.name + "에 UIMarqueeText가 없습니다");
        Assert.AreSame(text, marquee.Text);
        Assert.AreEqual("TitleViewport", marquee.name);
        return marquee;
    }

    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

    private static void Row(StringBuilder log, UIMarqueeText m)
    {
        log.Append($"| {PathOf(m.transform).Replace("Managers_DontDestroy/UIManager/", "")} | {m.CellWidth:0.0} | {m.Text.text} | {m.TextWidth:0.0} | {m.IsScrolling} | {m.OverflowWidth:0.0} |\n");
    }

    /// <summary>글자를 넣고 두 프레임 뒤(레이아웃이 끝난 뒤) 상태를 확인한다.</summary>
    private static IEnumerator Check(StringBuilder log, UIMarqueeText m, string title, bool? expectScroll = null, bool fixedCell = true)
    {
        TextAlignmentOptions alignment = m.Text.alignment;
        float cell = m.CellWidth;
        m.SetText(title);
        yield return null;
        yield return null;
        Row(log, m);
        Assert.AreEqual(m.TextWidth - m.CellWidth > 0.5f, m.IsScrolling, PathOf(m.transform) + ": 넘칠 때만 흐른다");
        if (expectScroll.HasValue) Assert.AreEqual(expectScroll.Value, m.IsScrolling, $"{PathOf(m.transform)} '{title}'");
        Assert.AreEqual(alignment, m.Text.alignment, "정렬 그대로");
        Assert.AreEqual(0f, m.CurrentOffset, "처음 멈춤 중");
        if (fixedCell && cell > 0f) Assert.AreEqual(cell, m.CellWidth, 0.5f, "칸 폭 그대로");
        if (!m.IsScrolling) Assert.AreEqual(m.CellWidth, m.Text.rectTransform.rect.width, 0.5f, "넘치지 않으면 글자 칸 = 칸");
    }

    [UnityTest]
    public IEnumerator M2_InGame_Pause_SongLoading_Editor()
    {
        StringBuilder log = new StringBuilder("[MarqueePlayTest] M2\n| 칸 | 칸 폭 | 글자 | 글자 폭 | IsScrolling | 이동 거리 |\n|---|---|---|---|---|---|\n");
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion, songId = TestCharts.OfficialSongId, type = ChartData.TypeCustom, chartName = "제목 흐름 확인",
            keyCount = GameConstants.Editor.LaneCount, level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150f } },
            notes = new List<NoteData> { new NoteData { beat = 40f, lane = 0, type = NoteData.TypeShort } }
        };
        yield return LoadAndWait(GameConstants.Scenes.InGame, new InGameEntryData
        {
            songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, mode = InGameMode.TestPlay, scrollMultiplier = 1f,
            testPlay = new TestPlayData { songId = TestCharts.OfficialSongId, chart = chart, startBeat = 0f }
        });
        Canvas_InGame inGame = Object.FindFirstObjectByType<Canvas_InGame>();
        UIMarqueeText title = MarqueeOf(Get<TMP_Text>(inGame, "songTitleText"));
        Assert.AreEqual(ShortTitle, title.Text.text);

        // 테스트 플레이 뱃지가 있으면 제목 칸만 줄어들고, 뱃지 · 제목이 줄 안에 들어온다
        RectTransform rowRect = (RectTransform)title.transform.parent;
        yield return Check(log, title, ShortTitle, null, false);
        yield return Check(log, title, VeryLongTitle, true, false);
        RectTransform badge = Get<GameObject>(inGame, "testPlayBadge").GetComponent<RectTransform>();
        Assert.LessOrEqual(((RectTransform)title.transform).rect.width + badge.rect.width, rowRect.rect.width + 0.5f, "제목 칸 + 뱃지 ≤ 줄");
        Assert.AreEqual(44f, ((RectTransform)title.transform).rect.height, 0.5f, "제목 칸 높이 그대로 (인게임 곡 정보 카드 제목 줄 44)");
        badge.gameObject.SetActive(false);
        yield return null;
        yield return null;
        Assert.AreEqual(rowRect.rect.width, title.CellWidth, 0.5f, "뱃지가 없으면 줄 전체 (곡 정보 카드 글자 칸 449)");
        yield return Check(log, title, LongTitle);

        // 일시정지 (unscaled라 멈춘 동안에도 흐른다)
        Popup_Pause pause = Object.FindFirstObjectByType<Popup_Pause>(FindObjectsInactive.Include);
        UIMarqueeText pauseTitle = MarqueeOf(pause.SongTitleText);
        InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
        typeof(InGameScene).GetMethod("OnBack", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(scene, null);
        yield return null;
        yield return null;
        Assert.IsTrue(pause.gameObject.activeInHierarchy, "일시정지");
        yield return Check(log, pauseTitle, ShortTitle, false);
        yield return Check(log, pauseTitle, LongTitle);
        yield return Check(log, pauseTitle, VeryLongTitle, true);
        yield return Wait(1.8f);
        Assert.Greater(pauseTitle.CurrentOffset, 0f, "일시정지 중에도 흐른다");

        // 곡 로딩: 열 때마다 처음 상태부터
        Canvas_SongLoading loading = Object.FindFirstObjectByType<Canvas_SongLoading>(FindObjectsInactive.Include);
        InGameEntryData entry = InGameLauncher.CreateNormalEntry(TestCharts.OfficialSongId, TestCharts.OfficialChartId, ChartType.Official, 1f);
        loading.Open(entry);
        yield return null;
        yield return Check(log, loading.TitleMarquee, ShortTitle, false);
        yield return Check(log, loading.TitleMarquee, LongTitle);
        yield return Check(log, loading.TitleMarquee, VeryLongTitle, true);
        loading.ChartMarquee.gameObject.SetActive(true);
        yield return Check(log, loading.ChartMarquee, "연습", false);
        yield return Check(log, loading.ChartMarquee, VeryLongTitle + VeryLongTitle, true);
        yield return Wait(1.8f);
        Assert.Greater(loading.ChartMarquee.CurrentOffset, 0f);
        loading.Open(entry);
        Assert.AreEqual(0f, loading.TitleMarquee.CurrentOffset, "다시 열면 처음 상태");
        Assert.AreEqual(0f, loading.ChartMarquee.CurrentOffset);
        yield return loading.CloseRoutine();

        yield return LoadAndWait(GameConstants.Scenes.Editor, new EditorEntryData { songId = TestCharts.OfficialSongId, chartName = "제목 흐름 확인", level = 1 });
        Canvas_Editor editor = Object.FindFirstObjectByType<Canvas_Editor>();
        UIMarqueeText editorTitle = MarqueeOf(Get<TMP_Text>(editor, "songTitleText"));
        yield return Check(log, editorTitle, ShortTitle, false);
        yield return Check(log, editorTitle, LongTitle);
        yield return Check(log, editorTitle, VeryLongTitle);
        Debug.Log(log.ToString());
    }
}
