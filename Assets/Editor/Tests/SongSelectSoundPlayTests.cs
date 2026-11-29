using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// 곡 선택 · 새 채보 팝업 UI 효과음 PlayMode 확인 (11/29, EnterPlayMode 방식, 짧게). 소리 횟수는 SoundManager.UiMovePlayCount · UiClickPlayCount 증가량.
/// - S1 공식 탭: 진입 0 · ←→ 난이도 1 (끝 0 · 채보 없는 난이도 0) · Tab 1회에 정확히 1 · ↑↓ 곡 1 (끝 0) · 곡 클릭 1 (같은 곡 0) ·
///   1 · 2 배속 1 (끝값 0) · 팝업 열림 중 ↑↓ · Tab · ←→ · 1 0 · ESC 타이틀 클릭 1
/// - S2 나만의 채보 탭 + 새 채보 팝업: 진입 0 · ↑↓ 정지점 1 · 채보 줄 클릭 1 · + 줄 마우스 클릭(팝업 열기) 클릭 1 · 이동 0 ·
///   팝업 첫 칸 0 · ↓ → 이동 1씩 · 입력칸 클릭 1 · 빈 이름 만들기 0 · 취소 버튼 클릭 1(선택 복원 0) · Enter 열기 1 · ESC 취소 1
/// 키 처리는 Canvas_SongSelect의 액션 콜백을 직접 부르고, ↑↓는 EventSystem처럼 지금 선택에 moveHandler를 보낸다.
/// 테스트용 나만의 채보는 공식 곡(Critical Velocity)에 my_test_sound_* 이름으로 만들고 끝나면 지운다. 시작(인게임) · 에디터 진입은 하지 않는다.
/// </summary>
public class SongSelectSoundPlayTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private const string TestChartId = "my_test_sound_row";
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;

    private string chartPath;
    private SoundManager sound;
    private int move0;
    private int click0;

    [SetUp]
    public void SetUp()
    {
        chartPath = null;
    }

    [TearDown]
    public void TearDown()
    {
        if (!string.IsNullOrEmpty(chartPath) && File.Exists(chartPath)) File.Delete(chartPath);
    }

    [UnityTest]
    public IEnumerator S1_Official_MoveClickCounts()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return WaitManagers();
        sound = GameManager.Sound;
        Mark();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect,
            new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartId = TestCharts.OfficialChartId, chartType = ChartType.Official });
        Canvas_SongSelect s = Object.FindFirstObjectByType<Canvas_SongSelect>();
        EventSystem es = EventSystem.current;
        AssertSounds(0, 0, "곡 선택 진입 (로딩이 걷힌 뒤)");

        // ←→ 난이도: NORMAL → HARD 1, 끝에서 → 0, ← NORMAL 1
        Mark();
        Call(s, "OnNextChart"); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, "→ 난이도");
        Mark();
        Call(s, "OnNextChart"); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "끝에서 → (안 바뀜)");
        Mark();
        Call(s, "OnPrevChart"); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, "← 난이도");

        // 난이도 탭 클릭: 다른 탭 1, 지금 탭 0
        Mark();
        s.DifficultyButtons[0].Button.onClick.Invoke(); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, "난이도 탭 클릭 (EASY)");
        Mark();
        s.DifficultyButtons[0].Button.onClick.Invoke(); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "고른 난이도 다시 클릭");

        // 채보가 없는 난이도: HARD 채보를 비운 뒤 그쪽으로 가지 않음 · 그 탭 클릭 0 (화면 안에서만, 다음 곡 고르면 다시 채운다)
        Btn_Difficulty hard = s.DifficultyButtons[s.DifficultyButtons.Count - 1];
        Call(s, "OnNextChart"); yield return WaitRealtime(Gap); // NORMAL
        hard.SetChart(null, null);
        Mark();
        Call(s, "OnNextChart"); yield return WaitRealtime(Gap);
        typeof(Canvas_SongSelect).GetMethod("ChooseDifficulty", Private).Invoke(s, new object[] { hard });
        yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "채보가 없는 난이도");

        // Tab: 한 번에 정확히 1 (목록 · 선택 재구성 소리 없음), 탭 버튼 클릭도 1
        Mark();
        Call(s, "OnSwitchTab"); yield return WaitRealtime(Gap);
        Assert.AreEqual(ChartType.Custom, s.CurrentTab);
        AssertSounds(1, 0, "Tab → 나만의 채보");
        Mark();
        GetButton(s, "officialTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
        Assert.AreEqual(ChartType.Official, s.CurrentTab);
        AssertSounds(1, 0, "공식 탭 버튼 클릭");
        Mark();
        GetButton(s, "officialTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "지금 탭 다시 클릭");

        // ↑↓ 곡 목록: 맨 위까지 올라가며 바뀐 만큼, 맨 위에서 ↑ 0, ↓ 1
        int changes = 0;
        for (int i = 0; i < s.SongItems.Count + 1; i++)
        {
            SongData before = s.CurrentSong;
            Mark();
            Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
            bool changed = s.CurrentSong != before;
            AssertSounds(changed ? 1 : 0, 0, $"↑ {(changed ? "곡 바뀜" : "맨 위")}");
            if (!changed) break;
            changes++;
        }
        Assert.AreEqual(s.SongItems[0].Song, s.CurrentSong, "맨 위 곡");
        Mark();
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, "↓ 곡");

        // 곡 줄 마우스 클릭: 다른 곡 1, 같은 곡 0
        Mark();
        PointerDown(es, s.SongItems[0].gameObject); yield return WaitRealtime(Gap);
        Assert.AreEqual(s.SongItems[0].Song, s.CurrentSong);
        AssertSounds(1, 0, "곡 줄 클릭");
        Mark();
        PointerDown(es, s.SongItems[0].gameObject); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "같은 곡 줄 클릭");

        // 1 · 2 배속: 바뀌면 1, 끝값에서 0
        Mark();
        Call(s, "OnSpeedUpStarted"); Call(s, "OnSpeedUpCanceled"); yield return WaitRealtime(Gap);
        Call(s, "OnSpeedDownStarted"); Call(s, "OnSpeedDownCanceled"); yield return WaitRealtime(Gap);
        AssertSounds(2, 0, "2 · 1 배속 (각 1)");
        FieldInfo stepsField = typeof(Canvas_SongSelect).GetField("speedSteps", Private);
        int savedSteps = (int)stepsField.GetValue(s);
        stepsField.SetValue(s, ScrollSpeedRules.MaxSteps);
        Mark();
        Call(s, "OnSpeedUpStarted"); Call(s, "OnSpeedUpCanceled"); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "최대 배속에서 2");
        stepsField.SetValue(s, ScrollSpeedRules.MinSteps);
        Call(s, "OnSpeedDownStarted"); Call(s, "OnSpeedDownCanceled"); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "최소 배속에서 1");
        stepsField.SetValue(s, savedSteps);

        // 팝업이 열린 동안 뒤 화면 키: 0
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, false));
        yield return null;
        Mark();
        Move(es, MoveDirection.Down);
        Call(s, "OnSwitchTab"); Call(s, "OnNextChart"); Call(s, "OnPrevChart");
        Call(s, "OnSpeedUpStarted"); Call(s, "OnSpeedUpCanceled");
        yield return WaitRealtime(Gap);
        AssertSounds(0, 0, "팝업 열림 중 ↑↓ · Tab · ←→ · 2");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        AssertSounds(0, 0, "팝업 닫힘 선택 복원 (확인 팝업 버튼에는 아직 소리 없음)");

        // ESC → 타이틀: 클릭 1 (로딩 중에도 재생)
        Mark();
        Object.FindFirstObjectByType<SongSelectScene>().OnBack();
        Assert.IsTrue(GameManager.Scene.IsLoading, "타이틀로 로딩 시작");
        AssertSounds(0, 1, "ESC 타이틀");
        Assert.Greater(sound.ActiveSfxSourceCount, 0, "클릭 소리 재생 중");
        Debug.Log($"[SongSelectSoundPlayTests] S1 ↑ 곡 바뀜 {changes}회");
        yield return WaitScene(GameConstants.Scenes.Title);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator S2_MyChart_NewChartPopup_MoveClickCounts()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return WaitManagers();
        sound = GameManager.Sound;
        SaveTestChart();
        Mark();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom });
        Canvas_SongSelect s = Object.FindFirstObjectByType<Canvas_SongSelect>();
        EventSystem es = EventSystem.current;
        Assert.IsTrue(s.IsNewChartRowChosen, "chartId 없음 → 그 곡의 + 줄");
        AssertSounds(0, 0, "나만의 채보 탭 진입");

        // ↑ (+ 줄 → 그 곡의 마지막 채보 줄, 사용자 채보가 있으면 그것) 1, ↓ (+ 줄) 1
        Mark();
        Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
        Assert.IsFalse(s.IsNewChartRowChosen);
        Assert.IsNotNull(s.ChosenChart);
        AssertSounds(1, 0, "↑ 채보 줄");
        Mark();
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        Assert.IsTrue(s.IsNewChartRowChosen);
        AssertSounds(1, 0, "↓ + 줄");

        // 채보 줄 마우스 클릭: 1 (누름 = 선택, 뗌 클릭은 이미 고른 줄이라 0)
        Btn_MyChartItem row = FindRow(s, TestChartId);
        Mark();
        PointerDown(es, row.gameObject);
        ExecuteEvents.Execute(row.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(TestChartId, s.ChosenChart.chartId);
        AssertSounds(1, 0, "채보 줄 클릭");

        // + 줄 마우스 클릭 (채보 줄을 고른 상태에서): + 줄로 옮기며 팝업 열기 = 클릭 1 · 이동 0
        Mark();
        PointerDown(es, s.NewChartRow.gameObject); yield return WaitRealtime(Gap);
        ExecuteEvents.Execute(s.NewChartRow.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return null;
        Popup_NewChart popup = s.NewChartPopup;
        Assert.AreEqual(popup, GameManager.UI.TopPopup, "+ 줄 클릭 → 새 채보 팝업");
        AssertSounds(0, 1, "+ 줄 마우스 클릭 = 클릭 하나 (첫 칸 자동 선택 소리 없음)");
        Assert.AreEqual(popup.ChartNameInput.gameObject, es.currentSelectedGameObject, "첫 칸 = 이름");
        // 열기 페이드가 끝나야 팝업 안 버튼이 interactable이라 내비게이션이 된다
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertSounds(0, 1, "열기 페이드 동안 소리 없음");
        // 입력 중에는 TMP가 내비게이션을 막으므로 입력을 끝낸다 (ESC가 입력만 끝내는 것과 같다)
        popup.ChartNameInput.DeactivateInputField();
        yield return null;

        // 팝업 안 이동: ↓ 레벨 1, ↓ 만들기 1, ← 취소 1, 끝에서 ← 0
        Mark();
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        Assert.AreEqual(popup.CreateButton.gameObject, es.currentSelectedGameObject, "↓↓ → 만들기");
        Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
        Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
        AssertSounds(3, 0, "팝업 ↓ ↓ ← (끝에서 ← 0)");

        // 팝업이 열린 동안 뒤 화면 키 0
        Mark();
        Call(s, "OnSwitchTab"); Call(s, "OnNextChart"); Call(s, "OnPrevChart");
        yield return WaitRealtime(Gap);
        Assert.AreEqual(ChartType.Custom, s.CurrentTab);
        AssertSounds(0, 0, "팝업 열림 중 Tab · ←→");

        // 입력칸 마우스 클릭 1, 글자 입력 0
        Mark();
        PointerDown(es, popup.ChartNameInput.gameObject); yield return WaitRealtime(Gap);
        Assert.AreEqual(popup.ChartNameInput.gameObject, es.currentSelectedGameObject);
        popup.ChartNameInput.text = "";
        yield return WaitRealtime(Gap);
        AssertSounds(1, 0, "입력칸 클릭 · 글자 지우기");

        // 빈 이름 만들기: 클릭 0 (오류 표시, 이름 칸으로 되돌리는 선택도 0)
        Mark();
        popup.CreateButton.onClick.Invoke(); yield return WaitRealtime(Gap);
        Assert.IsTrue(popup.HasError);
        Assert.IsTrue(popup.IsOpen);
        AssertSounds(0, 0, "빈 이름 만들기");

        // 취소 버튼: 클릭 1, 닫힘 선택 복원 0
        Mark();
        es.SetSelectedGameObject(GetPopupButton(popup, "cancelButton").gameObject);
        yield return null;
        ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        Assert.IsTrue(s.IsNewChartRowChosen);
        AssertSounds(0, 1, "취소 버튼 (Enter)");

        // Enter로 다시 열기 1, ESC 취소 1
        Mark();
        Call(s, "OnStartKey"); yield return WaitRealtime(Gap);
        Assert.AreEqual(popup, GameManager.UI.TopPopup);
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        AssertSounds(0, 2, "Enter 열기 1 + ESC 취소 1");
        yield return new ExitPlayMode();
    }

    // ───── 도우미 ─────

    private void Mark()
    {
        move0 = sound.UiMovePlayCount;
        click0 = sound.UiClickPlayCount;
    }

    private void AssertSounds(int move, int click, string what)
    {
        Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
        Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
    }

    private static void Call(Canvas_SongSelect s, string method)
    {
        typeof(Canvas_SongSelect).GetMethod(method, Private).Invoke(s, new object[] { default(InputAction.CallbackContext) });
    }

    private static UnityEngine.UI.Button GetButton(Canvas_SongSelect s, string field)
    {
        return (UnityEngine.UI.Button)typeof(Canvas_SongSelect).GetField(field, Private).GetValue(s);
    }

    private static UnityEngine.UI.Button GetPopupButton(Popup_NewChart popup, string field)
    {
        return (UnityEngine.UI.Button)typeof(Popup_NewChart).GetField(field, Private).GetValue(popup);
    }

    private static Btn_MyChartItem FindRow(Canvas_SongSelect s, string chartId)
    {
        foreach (Btn_MyChartItem row in s.MyChartRows)
            if (row.Chart.chartId == chartId) return row;
        Assert.Fail($"{chartId} 줄 없음");
        return null;
    }

    /// <summary>↑↓←→: 입력 모듈처럼 지금 선택에 moveHandler(AxisEventData)를 보낸다</summary>
    private static void Move(EventSystem es, MoveDirection dir)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = dir }, ExecuteEvents.moveHandler);
    }

    private static PointerEventData Pointer(EventSystem es) => new PointerEventData(es) { button = PointerEventData.InputButton.Left };

    /// <summary>마우스 누름 (Selectable.OnPointerDown이 포인터 이벤트로 선택한다)</summary>
    private static void PointerDown(EventSystem es, GameObject target)
    {
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerUpHandler);
    }

    /// <summary>테스트용 나만의 채보 (공식 곡, 노트 하나)를 저장한다. 끝나면 TearDown이 지운다</summary>
    private void SaveTestChart()
    {
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            chartId = TestChartId,
            songId = TestCharts.OfficialSongId,
            type = ChartData.TypeCustom,
            chartName = "효과음 테스트",
            keyCount = GameConstants.Editor.LaneCount,
            level = 3,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData> { new NoteData { beat = 8f, lane = 1, type = NoteData.TypeShort } }
        };
        Assert.IsTrue(ChartRepository.TrySave(chart, out string error), error);
        chartPath = ChartRepository.GetChartPath(chart.songId, chart.chartId, ChartType.Custom);
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    private static IEnumerator WaitManagers()
    {
        float deadline = TestSpeed.Deadline(20f);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저 대기 시간 초과");
            yield return null;
        }
    }

    private static IEnumerator LoadAndWait(string sceneName, object data)
    {
        Assert.IsTrue(GameManager.Scene.Load(sceneName, data), $"{sceneName} 불러오기 시작");
        yield return WaitScene(sceneName);
    }

    private static IEnumerator WaitScene(string sceneName)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{sceneName} 대기 시간 초과");
            yield return null;
        }
        yield return WaitRealtime(0.2f);
    }
}
