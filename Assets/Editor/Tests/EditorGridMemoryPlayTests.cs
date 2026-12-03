using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 에디터 그리드 높이 · 박자 스냅을 마지막 값으로 기억 (12/3) 실제 씬 확인 (EnterPlayMode + Bootstrapper, Critical Velocity 새 채보).
/// G1. 저장 값 1.0 · 4로 시작 → Ctrl + 휠 · 스냅을 여러 번 바꾸는 동안 파일 저장 0번 → 곡 선택으로 나갈 때 1번 (PlayerData.json에 2.0 · 8)
///     → 다른 새 채보로 다시 들어오면 2.0 · 8 (드롭다운 · 글자 · 안내 · 선 간격) → 스냅을 바꾸고 게임 닫기(OnApplicationQuit)도 저장
/// G2. 2.0 · 8로 바꾸고 테스트 플레이 → 돌아오면 2.0 · 8 (테스트 플레이로 갈 때 저장)
/// PlayerData.json의 마지막 선택은 테스트 앞뒤로 되돌린다.
/// </summary>
[PlayerDataGuard]
public class EditorGridMemoryPlayTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private const int T = GameConstants.Editor.TicksPerBeat;
    private const float TargetHeight = 2f;
    private const int TargetSnap = 8;
    private const int OtherSnap = 16;

    private LastSelectionSaveData savedSelection;
    private EditorScene editorScene;
    private Canvas_Editor canvas;
    private ChartGridView grid;
    private ChartEditSession session;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (savedSelection != null && PlayerDataManager.HasInstance)
        {
            GameManager.PlayerData.LastSelection.CopyFrom(savedSelection);
            GameManager.PlayerData.Save();
        }
        savedSelection = null;
        yield return new ExitPlayMode();
    }

    private static TValue Get<TValue>(object target, string field)
    {
        FieldInfo info = target.GetType().GetField(field, Private);
        Assert.IsNotNull(info, $"필드 {field}가 없습니다");
        return (TValue)info.GetValue(target);
    }

    private static void Call(object target, string method, params object[] args)
    {
        MethodInfo info = target.GetType().GetMethod(method, Private);
        Assert.IsNotNull(info, $"함수 {method}가 없습니다");
        info.Invoke(target, args);
    }

    /// <summary>전역 매니저를 기다리고 사용자 마지막 선택을 보관한 뒤, 저장 값을 기본(1.0 · 4)으로 맞춘다</summary>
    private IEnumerator Prepare()
    {
        float deadline = TestSpeed.Deadline(20f);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저·씬 로딩 대기 시간 초과");
            yield return null;
        }
        savedSelection = GameManager.PlayerData.LastSelection.Clone();
        GameManager.PlayerData.SetLastEditorGrid(GameConstants.Editor.DefaultGridHeight, GameConstants.Editor.DefaultSnapDivision);
        GameManager.PlayerData.Save();
    }

    private IEnumerator OpenEditor(string chartName)
    {
        EditorScene before = Object.FindFirstObjectByType<EditorScene>();
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Editor, new EditorEntryData { songId = TestCharts.OfficialSongId, chartName = chartName, level = 1 }));
        yield return WaitEditor(before);
    }

    private IEnumerator WaitEditor(EditorScene before)
    {
        float deadline = TestSpeed.Deadline(20f);
        yield return null;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "에디터 시작 대기 시간 초과");
            editorScene = Object.FindFirstObjectByType<EditorScene>();
            if (editorScene != null && editorScene != before && !GameManager.Scene.IsLoading && Get<bool>(editorScene, "isReady")) break;
            yield return null;
        }
        canvas = Object.FindFirstObjectByType<Canvas_Editor>();
        grid = Object.FindFirstObjectByType<ChartGridView>();
        session = Object.FindFirstObjectByType<ChartEditSession>();
    }

    /// <summary>스냅 드롭다운에서 n을 고른다 (목록에서 찾은 인덱스, 사용자가 고른 것과 같은 경로)</summary>
    private void ChooseSnap(int division)
    {
        TMP_Dropdown dropdown = Get<TMP_Dropdown>(canvas, "beatSnapDropdown");
        int index = System.Array.FindIndex(GameConstants.Editor.SnapOptions, o => o.Division == division);
        Assert.GreaterOrEqual(index, 0, $"스냅 {division}이 목록에 있어야 한다");
        dropdown.value = index;
    }

    /// <summary>Ctrl + 휠 한 칸과 같은 경로 (direction +1 위 / −1 아래)</summary>
    private void Wheel(int direction) => Call(canvas, "StepGridHeight", direction);

    /// <summary>시작 값이 화면에 맞게 보이는지 (그리드 · 드롭다운 · 글자 · 좁은 간격 안내 · 선 간격)</summary>
    private string AssertShown(float height, int snap, string label)
    {
        Assert.AreEqual(height, grid.GridHeightScale, 1e-5f, $"{label}: 그리드 높이");
        Assert.AreEqual(snap, grid.SnapDivision, $"{label}: 박자 스냅");
        TMP_Dropdown dropdown = Get<TMP_Dropdown>(canvas, "beatSnapDropdown");
        GameConstants.Editor.SnapOption chosen = GameConstants.Editor.SnapOptions[dropdown.value];
        Assert.AreEqual(snap, chosen.Division, $"{label}: 드롭다운 선택");
        Assert.AreEqual(chosen.Label, dropdown.captionText.text, $"{label}: 드롭다운 글자");
        TMP_Text heightText = Get<TMP_Text>(canvas, "gridHeightText");
        string expectedText = string.Format(GameConstants.Editor.GridHeightFormat, height.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture));
        Assert.AreEqual(expectedText, heightText.text, $"{label}: 그리드 높이 글자");
        TMP_Text hint = Get<TMP_Text>(canvas, "gridHeightHintText");
        bool dense = BeatGridMath.IsSnapLineSpacingTooSmall(session.Timing.BpmAt(grid.CurrentBeat), grid.GridHeightScale, grid.SnapDivision);
        Assert.AreEqual(dense, hint.gameObject.activeSelf, $"{label}: 좁은 간격 안내");
        float beat = grid.CurrentBeat;
        float spacing = Mathf.Abs(grid.BeatToLocalY(beat + 1f / snap) - grid.BeatToLocalY(beat));
        float expectedSpacing = GameConstants.Editor.PixelsPerSecond * height * (float)(session.Timing.BeatToSeconds(beat + 1f / snap) - session.Timing.BeatToSeconds(beat));
        Assert.AreEqual(expectedSpacing, spacing, 0.05f, $"{label}: 스냅 선 간격 = 1초 {GameConstants.Editor.PixelsPerSecond}px × 높이 × 한 칸 시간");
        return $"{label}: 높이 x{grid.GridHeightScale:0.00} · 스냅 1/{grid.SnapDivision} · 드롭다운 [{dropdown.value}] \"{dropdown.captionText.text}\" · 글자 {heightText.text} · 안내 {(hint.gameObject.activeSelf ? "보임" : "숨김")} · 선 간격 {spacing:0.00}px";
    }

    /// <summary>PlayerData.json 파일에 적힌 두 값</summary>
    private static string FileValues(out float height, out int snap)
    {
        PlayerData file = JsonUtility.FromJson<PlayerData>(File.ReadAllText(GameManager.PlayerData.FilePath));
        height = file.lastSelection.editorGridHeight;
        snap = file.lastSelection.editorSnapDivision;
        return $"\"editorGridHeight\": {height}, \"editorSnapDivision\": {snap}";
    }

    private IEnumerator WaitSongSelect()
    {
        float deadline = TestSpeed.Deadline(20f);
        yield return null;
        while (Object.FindFirstObjectByType<SongSelectScene>() == null || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "곡 선택 대기 시간 초과");
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator G1_ChangeManyTimes_SaveOnceOnExit_RestoredOnReenter_QuitSaves()
    {
        yield return Prepare();
        yield return OpenEditor("그리드 기억 확인 A");
        System.Text.StringBuilder log = new System.Text.StringBuilder("[EditorGridMemoryPlayTest] G1\n");
        log.AppendLine(AssertShown(GameConstants.Editor.DefaultGridHeight, GameConstants.Editor.DefaultSnapDivision, "저장 값 1.0 · 4로 시작"));

        // 여러 번 바꾸는 동안: 메모리 값만 바뀌고 파일 저장 0번
        int savesBefore = GameManager.PlayerData.SaveCount;
        int wheelSteps = Mathf.RoundToInt((TargetHeight - GameConstants.Editor.DefaultGridHeight) / GameConstants.Editor.GridHeightStep);
        for (int i = 0; i < wheelSteps + 2; i++) Wheel(1);
        Wheel(-1);
        Wheel(-1);
        ChooseSnap(OtherSnap);
        ChooseSnap(TargetSnap);
        yield return null;
        int changes = wheelSteps + 4 + 2;
        Assert.AreEqual(savesBefore, GameManager.PlayerData.SaveCount, "휠 · 스냅을 바꾸는 동안 파일 저장 없음");
        Assert.AreEqual(TargetHeight, GameManager.PlayerData.LastEditorGridHeight, 1e-5f, "메모리 값 = 지금 높이");
        Assert.AreEqual(TargetSnap, GameManager.PlayerData.LastEditorSnapDivision, "메모리 값 = 지금 스냅");
        FileValues(out float fileHeightBefore, out int fileSnapBefore);
        Assert.AreEqual(GameConstants.Editor.DefaultGridHeight, fileHeightBefore, 1e-5f, "파일은 아직 1.0");
        Assert.AreEqual(GameConstants.Editor.DefaultSnapDivision, fileSnapBefore, "파일은 아직 4");
        log.AppendLine($"바꾼 횟수 {changes}번 (휠 {wheelSteps + 4} · 스냅 2) 동안 파일 저장 {GameManager.PlayerData.SaveCount - savesBefore}번");

        // 곡 선택으로 나갈 때 한 번 저장
        LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("마지막 에디터 그리드 높이 x2\\.00 · 박자 스냅 1/8 저장"));
        Call(editorScene, "ExitToSongSelect");
        yield return WaitSongSelect();
        int exitSaves = GameManager.PlayerData.SaveCount - savesBefore;
        Assert.GreaterOrEqual(exitSaves, 1, "나갈 때 저장");
        log.AppendLine($"곡 선택으로 나가기: 파일 저장 {exitSaves}번 (그리드 저장 로그 1번), 파일 {FileValues(out float fileHeight, out int fileSnap)}");
        Assert.AreEqual(TargetHeight, fileHeight, 1e-5f, "PlayerData.json 그리드 높이 2.0");
        Assert.AreEqual(TargetSnap, fileSnap, "PlayerData.json 박자 스냅 8");

        // 다른 새 채보로 다시 들어오면 마지막 값
        yield return OpenEditor("그리드 기억 확인 B");
        log.AppendLine(AssertShown(TargetHeight, TargetSnap, "다른 새 채보로 다시 들어옴"));

        // 바꾸지 않고 게임 닫기 → 저장 없음, 바꾸고 게임 닫기 → 저장
        int quitBefore = GameManager.PlayerData.SaveCount;
        Call(editorScene, "OnApplicationQuit");
        Assert.AreEqual(quitBefore, GameManager.PlayerData.SaveCount, "바뀐 것이 없으면 닫을 때 저장 안 함");
        ChooseSnap(OtherSnap);
        Call(editorScene, "OnApplicationQuit");
        Assert.AreEqual(quitBefore + 1, GameManager.PlayerData.SaveCount, "바꾸고 게임 닫기 → 한 번 저장");
        FileValues(out float quitHeight, out int quitSnap);
        Assert.AreEqual(OtherSnap, quitSnap, "닫을 때 저장한 스냅 16");
        Assert.AreEqual(TargetHeight, quitHeight, 1e-5f);
        int exitAgain = GameManager.PlayerData.SaveCount;
        Call(editorScene, "SaveGridSettings");
        Assert.AreEqual(exitAgain, GameManager.PlayerData.SaveCount, "닫을 때 저장한 뒤 같은 값이면 다시 쓰지 않음");
        log.AppendLine($"게임 닫기(OnApplicationQuit): 그대로면 저장 0번, 스냅 16으로 바꾸고 닫기 저장 1번 → 파일 {FileValues(out _, out _)}");
        Debug.Log(log.ToString());
    }

    [UnityTest]
    public IEnumerator G2_TestPlayRoundTrip_KeepsGrid()
    {
        yield return Prepare();
        yield return OpenEditor("그리드 기억 테스트 플레이");
        int wheelSteps = Mathf.RoundToInt((TargetHeight - GameConstants.Editor.DefaultGridHeight) / GameConstants.Editor.GridHeightStep);
        for (int i = 0; i < wheelSteps; i++) Wheel(1);
        ChooseSnap(TargetSnap);
        Assert.IsTrue(session.AddNote(0, 8 * T));
        int savesBefore = GameManager.PlayerData.SaveCount;

        Call(editorScene, "OnTestPlayRequested");
        float deadline = TestSpeed.Deadline(20f);
        InGameScene inGame;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            inGame = Object.FindFirstObjectByType<InGameScene>();
            if (inGame != null && !GameManager.Scene.IsLoading && Get<bool>(inGame, "isPlaying")) break;
            yield return null;
        }
        int toTestPlaySaves = GameManager.PlayerData.SaveCount - savesBefore;
        FileValues(out float fileHeight, out int fileSnap);
        Assert.AreEqual(TargetHeight, fileHeight, 1e-5f, "테스트 플레이로 갈 때 저장 (2.0)");
        Assert.AreEqual(TargetSnap, fileSnap, "테스트 플레이로 갈 때 저장 (8)");

        EditorScene before = editorScene;
        Call(inGame, "ExitToReturnTarget");
        yield return WaitEditor(before);
        string shown = AssertShown(TargetHeight, TargetSnap, "테스트 플레이에서 돌아옴");
        Debug.Log($"[EditorGridMemoryPlayTest] G2\n테스트 플레이로 갈 때 파일 저장 {toTestPlaySaves}번, 파일 {FileValues(out _, out _)}\n{shown}");
    }
}
