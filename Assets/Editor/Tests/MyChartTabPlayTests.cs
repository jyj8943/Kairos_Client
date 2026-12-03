using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 에디터 진입을 곡 선택 나만의 채보 탭으로 합침 (기획서 3-3 · 3-7 ④ · 3-1, 11/18) PlayMode 확인 (EnterPlayMode 방식, 짧게). 같은 진입을 반복하던 8개를 3개로 합쳤다.
/// <para>MyChart_TitleMenusAndTabSwitch_OpenLastSelection</para>
/// - 타이틀 에디터 메뉴 → 곡 선택 나만의 채보 탭 (나만의 채보 칸이 비었으면 첫 정지점), 배속은 저장된 마지막 배속 (옛 M1)
/// - (기획서 2-4 마지막 선택 11/18) 공식 A 플레이 · 나만의 채보 B 편집 → 타이틀 "플레이" = 공식 탭 A, "에디터" = 나만의 채보 탭 B (옛 M6)
/// - 곡 선택에서 Tab → 반대 탭의 마지막 선택 칸 (같은 화면 안에서 옮긴 위치는 다시 Tab해도 그대로) (옛 M7)
/// <para>MyChart_EditAndNewChart_EditorRoundTrip</para>
/// - 채보 줄에서 E → 에디터 (그 채보) → 나가기 → 같은 채보가 골라진 곡 선택 (옛 M2)
/// - + 줄 Enter → 새 채보 팝업 (빈 이름 오류 → 이름 고치면 사라짐) → 만들기 → 에디터 → 저장하지 않고 나가기 → 그 곡의 + 줄이 골라짐 (옛 M3)
/// <para>MyChart_NewChartPopup_SoundBlockEnter</para>
/// - 효과음: 진입 0 · ↑↓ 정지점 1 · 채보 줄 클릭 1 · + 줄 마우스 클릭(팝업 열기) 클릭 1 · 이동 0 · 팝업 첫 칸 0 · ↓ → 이동 1씩 · 입력칸 클릭 1 ·
///   빈 이름 만들기 0 · 취소 버튼 클릭 1(선택 복원 0) · Enter 열기 1 · ESC 취소 1 (옛 SongSelectSound S2)
/// - 팝업이 열려 있으면 E · Tab · 1 · 2가 동작하지 않음 (옛 M4)
/// - (실제 키 상태) + 줄에서 Enter 누름 → 팝업, 같은 Enter의 결정은 무시(에디터로 안 감) → 뗌 → 이름을 지우고 Enter → 오류 → 이름 넣고 Enter → 에디터 (옛 M5)
///   TMP 입력칸은 Enter를 IMGUI 키 이벤트로 받아 키 상태 시뮬레이션으로는 onSubmit이 생기지 않으므로, TMP가 부르는 onSubmit을 직접 불러 대신한다.
/// 테스트용 나만의 채보는 공식 곡(Critical Velocity)에 my_test_mytab_edit 이름으로 만들고 끝나면 TearDown이 지운다.
/// 마지막 선택은 메모리에서 바꾸고, 저장된 PlayerData.json은 [PlayerDataGuard]가 되돌린다.
/// 마우스 포인터가 Game 뷰의 목록 위에 있으면 hover로 선택이 바뀌므로 테스트 동안 마우스를 끈다.
/// </summary>
[PlayerDataGuard]
public class MyChartTabPlayTests
{
    private const string TestChartId = "my_test_mytab_edit";
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;

    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    private SoundManager sound;
    private int move0;
    private int click0;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
        yield return new EnterPlayMode();
        PrepareInput();
        if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
        yield return WaitManagers();
        sound = GameManager.Sound;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ReleaseAll();
        foreach (InputDevice device in InputSystem.devices)
            if (device is Mouse && !device.enabled) InputSystem.EnableDevice(device);
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
        // 테스트 채보를 지운다 (실패해도 지워지게 TearDown에서)
        string path = ChartRepository.GetChartPath(TestCharts.OfficialSongId, TestChartId, ChartType.Custom);
        if (File.Exists(path)) File.Delete(path);
    }

    // ═════ 1. 타이틀 메뉴 · Tab → 탭마다 마지막 선택 ═════

    /// <summary>1단계 시간: M1 3.9 + M6 5.1 + M7 3.6초</summary>
    [UnityTest]
    public IEnumerator MyChart_TitleMenusAndTabSwitch_OpenLastSelection()
    {
        yield return TitleEditorOpensMyChartTab();
        SaveTestChart();
        yield return TitlePlayAndEditorOpenEachTab();
        yield return TabSwitchGoesToOtherTab();
    }

    /// <summary>옛 M1: 타이틀 에디터 메뉴 → 나만의 채보 탭 첫 정지점, 배속은 저장된 마지막 배속</summary>
    private IEnumerator TitleEditorOpensMyChartTab()
    {
        const string S = "[1 타이틀 에디터 메뉴] ";
        yield return LoadAndWait(GameConstants.Scenes.Title);
        float saved = GameManager.PlayerData.LastScrollMultiplier;
        // 나만의 채보 칸이 비어 있으면 첫 정지점 (메모리에서만 비우고 들어간 뒤 되돌린다)
        LastSelectionSaveData savedLast = GameManager.PlayerData.LastSelection.Clone();
        GameManager.PlayerData.LastSelection.custom = new TabSelectionSaveData();

        Call(Object.FindFirstObjectByType<Canvas_Title>(), "OnClickEditor");
        yield return WaitScene(GameConstants.Scenes.SongSelect);
        GameManager.PlayerData.LastSelection.CopyFrom(savedLast);

        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(ChartType.Custom, songSelect.CurrentTab, S + "에디터 메뉴 → 나만의 채보 탭");
        Assert.AreEqual(0, StopIndex(songSelect), S + "첫 정지점");
        Assert.AreEqual(saved, songSelect.ScrollMultiplier, 1e-4f, S + "진입 데이터가 저장된 배속을 덮어쓰지 않음");
        Assert.AreEqual(songSelect.SongItems.Count, songSelect.SongGroupHeaders.Count, S + "모든 곡이 묶음으로 나온다");
        StringAssert.StartsWith("곡 01 / ", songSelect.MyChartCountText.text, S + "위쪽 숫자 곡 01");
        foreach (SongGroupHeader header in songSelect.SongGroupHeaders)
            Assert.AreEqual((Color32)UITheme.Current.textPrimary, (Color32)header.TitleText.color, S + "곡 머리 줄 제목은 고른 곡도 기본 글자색 (11/25)");
        Assert.IsTrue(songSelect.NewChartRow.gameObject.activeSelf, S + "고른 곡 묶음에 + 줄");
    }

    /// <summary>옛 M6: 공식 A 플레이 · 나만의 채보 B 편집 → 타이틀 "플레이" = 공식 탭 A, "에디터" = 나만의 채보 탭 B</summary>
    private IEnumerator TitlePlayAndEditorOpenEachTab()
    {
        const string S = "[2 타이틀 플레이 · 에디터] ";
        // 공식 A 플레이 (일반 플레이로 들어갈 때 저장) · 나만의 채보 B 편집 (에디터로 들어갈 때 저장)
        GameManager.PlayerData.SetLastPlayed(GameManager.PlayerData.LastScrollMultiplier, TestCharts.OfficialSongId, TestCharts.OfficialChartId, ChartType.Official);
        GameManager.PlayerData.SetLastCustom(TestCharts.OfficialSongId, TestChartId);
        Assert.AreEqual(TestCharts.OfficialChartId, GameManager.PlayerData.LastSelection.official.chartId, S + "공식 칸");
        Assert.AreEqual(TestChartId, GameManager.PlayerData.LastSelection.custom.chartId, S + "탭마다 따로");

        yield return LoadAndWait(GameConstants.Scenes.Title);
        Call(Object.FindFirstObjectByType<Canvas_Title>(), "OnClickPlay");
        yield return WaitScene(GameConstants.Scenes.SongSelect);
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(ChartType.Official, songSelect.CurrentTab, S + "플레이 → 공식 탭");
        Assert.AreEqual(TestCharts.OfficialChartId, songSelect.ChosenChart.chartId, S + "공식 칸의 곡·난이도");

        songSelect.ExitToTitle();
        yield return WaitScene(GameConstants.Scenes.Title);
        Call(Object.FindFirstObjectByType<Canvas_Title>(), "OnClickEditor");
        yield return WaitScene(GameConstants.Scenes.SongSelect);
        songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(ChartType.Custom, songSelect.CurrentTab, S + "에디터 → 나만의 채보 탭");
        Assert.AreEqual(TestChartId, songSelect.ChosenChart != null ? songSelect.ChosenChart.chartId : null, S + "나만의 채보 칸의 채보");
    }

    /// <summary>옛 M7: Tab → 반대 탭의 마지막 선택 칸, 같은 화면 안에서 옮긴 위치는 다시 Tab해도 그대로</summary>
    private IEnumerator TabSwitchGoesToOtherTab()
    {
        const string S = "[3 Tab 마지막 선택] ";
        // 메모리에서만 바꾼다
        LastSelectionSaveData last = GameManager.PlayerData.LastSelection;
        last.official.songId = TestCharts.OfficialSongId;
        last.official.chartId = TestCharts.OfficialChartId;
        last.custom.songId = TestCharts.OfficialSongId;
        last.custom.chartId = TestChartId;

        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { chartType = ChartType.Custom });
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(TestChartId, songSelect.ChosenChart.chartId, S + "나만의 채보 칸");

        CallKey(songSelect, "OnSwitchTab");
        yield return null;
        Assert.AreEqual(ChartType.Official, songSelect.CurrentTab, S + "Tab → 공식 탭");
        Assert.AreEqual(TestCharts.OfficialChartId, songSelect.ChosenChart.chartId, S + "Tab → 공식 칸의 곡·난이도");

        // 나만의 채보 탭에서 + 줄로 옮겨 두면, 다시 Tab해 돌아와도 그 위치 (같은 화면 안에서 옮긴 위치가 우선)
        CallKey(songSelect, "OnSwitchTab");
        yield return null;
        Assert.AreEqual(TestChartId, songSelect.ChosenChart.chartId, S + "Tab → 나만의 채보 칸");
        int addRow = songSelect.MyChartNavigator.AddRowOfGroup(songSelect.ChosenStop.Group);
        Call(songSelect, "ChooseStop", addRow, "테스트");
        CallKey(songSelect, "OnSwitchTab");
        yield return null;
        CallKey(songSelect, "OnSwitchTab");
        yield return null;
        Assert.IsTrue(songSelect.IsNewChartRowChosen, S + "같은 화면 안에서 옮긴 위치는 그대로");
    }

    // ═════ 2. 에디터 오가기 (E 편집 · 새 채보 만들기) ═════

    /// <summary>1단계 시간: M2 3.5 + M3 3.8초</summary>
    [UnityTest]
    public IEnumerator MyChart_EditAndNewChart_EditorRoundTrip()
    {
        SaveTestChart();
        yield return EditKeyRoundTrip();
        yield return AddRowCreateRoundTrip();
    }

    /// <summary>옛 M2: 채보 줄에서 E → 에디터 → 나가기 → 같은 채보</summary>
    private IEnumerator EditKeyRoundTrip()
    {
        const string S = "[1 E 편집] ";
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData
        {
            songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = TestChartId
        });

        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(TestChartId, songSelect.ChosenChart.chartId, S + "진입 데이터의 채보가 골라짐");
        Assert.IsTrue(songSelect.EditButton.gameObject.activeSelf, S + "채보 줄이면 편집 버튼(Btn_Edit)이 보인다 (12/1, 키 안내 줄의 E 편집 대신)");

        int starts = InGameLauncher.EditorStartCount;
        Assert.IsTrue(songSelect.EditChosenChart(), S + "E → 에디터");
        Assert.AreEqual(starts + 1, InGameLauncher.EditorStartCount, S + "인게임과 같은 진입 함수");
        Assert.AreEqual(TestChartId, InGameLauncher.LastEditorEntry.chartId, S + "에디터 진입 채보");
        yield return WaitScene(GameConstants.Scenes.Editor);

        yield return ExitEditor();
        songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(ChartType.Custom, songSelect.CurrentTab, S + "나만의 채보 탭으로 돌아옴");
        Assert.AreEqual(TestChartId, songSelect.ChosenChart != null ? songSelect.ChosenChart.chartId : null, S + "나가면 편집하던 채보가 골라짐");
    }

    /// <summary>옛 M3: + 줄 Enter → 새 채보 팝업 → 만들기 → 에디터 → 저장하지 않고 나가기 → + 줄</summary>
    private IEnumerator AddRowCreateRoundTrip()
    {
        const string S = "[2 새 채보 만들기] ";
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData
        {
            songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = TestChartId
        });
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();

        // ↓로 그 곡의 + 줄까지 (채보 줄 → … → + 줄)
        int group = songSelect.ChosenStop.Group;
        int addRow = songSelect.MyChartNavigator.AddRowOfGroup(group);
        for (int guard = 0; StopIndex(songSelect) != addRow && guard < 20; guard++)
        {
            Call(songSelect, "MoveMyChartVertical", 1);
            yield return null;
        }
        Assert.IsTrue(songSelect.IsNewChartRowChosen, S + "+ 줄을 고름");
        Assert.IsTrue(songSelect.NewChartRow.IsChosen && songSelect.NewChartRow.Hint.activeSelf, S + "고른 + 줄: Enter 키");
        Assert.AreEqual(Btn_NewChart.Height, ((RectTransform)songSelect.NewChartRow.transform).rect.height, 0.5f, S + "+ 줄 높이 64");
        Assert.IsTrue(songSelect.IsVisibleInList((RectTransform)songSelect.NewChartRow.transform), S + "+ 줄이 보이게 스크롤");
        Assert.IsTrue(songSelect.IsNewChartCardShown, S + "왼쪽 점선 새 채보 카드");
        Assert.IsFalse(songSelect.IsRecordPanelShown, S + "기록 패널은 숨김");
        Assert.AreEqual("MY CHART · 새 채보 생성", songSelect.DifficultyHeader, S + "새 채보 머리");
        Assert.IsFalse(songSelect.IsDifficultyKeysShown, S + "←→ 숨김");
        StringAssert.EndsWith("· 새 채보 생성", songSelect.MyChartCountText.text, S + "위쪽 숫자");
        Assert.AreEqual(GameConstants.SongSelect.NewChartStartLabel, songSelect.StartLabel, S + "시작 버튼 글자");
        Assert.IsFalse(songSelect.EditButton.gameObject.activeSelf, S + "+ 줄에서는 편집 버튼(Btn_Edit)이 숨는다");

        // Enter → 새 채보 팝업
        CallKey(songSelect, "OnStartKey");
        yield return null;
        Popup_NewChart popup = songSelect.NewChartPopup;
        Assert.AreEqual(popup, GameManager.UI.TopPopup, S + "+ 줄 Enter → 새 채보 팝업");
        Assert.AreEqual(TestCharts.OfficialSongId, popup.Song.SongId, S + "팝업 곡");
        Assert.AreEqual(GameConstants.SongSelect.NewChartDefaultLevel, popup.Level, S + "기본 레벨");

        popup.ChartNameInput.text = "   ";
        popup.Create();
        Assert.IsTrue(popup.HasError, S + "공백만 → 오류");
        Assert.AreEqual(GameConstants.SongSelect.NewChartNameEmpty, popup.ErrorText.text, S + "빈 이름 오류 문구");
        popup.ChartNameInput.text = "팝업 테스트 채보";
        Assert.IsFalse(popup.HasError, S + "이름을 고치면 오류가 사라짐");

        int starts = InGameLauncher.EditorStartCount;
        popup.Create();
        Assert.AreEqual(starts + 1, InGameLauncher.EditorStartCount, S + "만들기 → 인게임과 같은 진입 함수로 에디터");
        Assert.IsNull(InGameLauncher.LastEditorEntry.chartId, S + "새 채보");
        Assert.AreEqual("팝업 테스트 채보", InGameLauncher.LastEditorEntry.chartName, S + "새 채보 이름");
        yield return WaitScene(GameConstants.Scenes.Editor);

        yield return ExitEditor();
        songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.IsTrue(songSelect.IsNewChartRowChosen, S + "저장하지 않고 나가면 그 곡의 + 줄");
        Assert.AreEqual(TestCharts.OfficialSongId, songSelect.ChosenSongId, S + "그 곡");
    }

    // ═════ 3. 새 채보 팝업 (효과음 · 뒤 화면 키 막힘 · 연 Enter) ═════

    /// <summary>1단계 시간: SongSelectSound S2 3.7 + M4 2.1 + M5 3.2초</summary>
    [UnityTest]
    public IEnumerator MyChart_NewChartPopup_SoundBlockEnter()
    {
        SaveTestChart();
        Mark();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom });
        yield return WaitRealtime(0.2f);
        Canvas_SongSelect s = Object.FindFirstObjectByType<Canvas_SongSelect>();
        yield return PopupSound(s);
        yield return PopupBlocksKeys(s);
        yield return EnterThatOpenedPopup(s);
    }

    /// <summary>옛 SongSelectSound S2: 나만의 채보 탭 + 새 채보 팝업 이동 · 클릭 소리 횟수</summary>
    private IEnumerator PopupSound(Canvas_SongSelect s)
    {
        const string S = "[1 팝업 효과음] ";
        EventSystem es = EventSystem.current;
        Assert.IsTrue(s.IsNewChartRowChosen, S + "chartId 없음 → 그 곡의 + 줄");
        AssertSounds(0, 0, S + "나만의 채보 탭 진입");

        // ↑ (+ 줄 → 그 곡의 마지막 채보 줄, 사용자 채보가 있으면 그것) 1, ↓ (+ 줄) 1
        Mark();
        Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
        Assert.IsFalse(s.IsNewChartRowChosen, S + "↑ → 채보 줄");
        Assert.IsNotNull(s.ChosenChart, S + "↑ → 채보 고름");
        AssertSounds(1, 0, S + "↑ 채보 줄");
        Mark();
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        Assert.IsTrue(s.IsNewChartRowChosen, S + "↓ → + 줄");
        AssertSounds(1, 0, S + "↓ + 줄");

        // 채보 줄 마우스 클릭: 1 (누름 = 선택, 뗌 클릭은 이미 고른 줄이라 0)
        Btn_MyChartItem row = FindRow(s, TestChartId);
        Mark();
        PointerDown(es, row.gameObject);
        ExecuteEvents.Execute(row.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(TestChartId, s.ChosenChart.chartId, S + "채보 줄 클릭 → 그 채보");
        AssertSounds(1, 0, S + "채보 줄 클릭");

        // + 줄 마우스 클릭 (채보 줄을 고른 상태에서): + 줄로 옮기며 팝업 열기 = 클릭 1 · 이동 0
        Mark();
        PointerDown(es, s.NewChartRow.gameObject); yield return WaitRealtime(Gap);
        ExecuteEvents.Execute(s.NewChartRow.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return null;
        Popup_NewChart popup = s.NewChartPopup;
        Assert.AreEqual(popup, GameManager.UI.TopPopup, S + "+ 줄 클릭 → 새 채보 팝업");
        AssertSounds(0, 1, S + "+ 줄 마우스 클릭 = 클릭 하나 (첫 칸 자동 선택 소리 없음)");
        Assert.AreEqual(popup.ChartNameInput.gameObject, es.currentSelectedGameObject, S + "첫 칸 = 이름");
        // 열기 페이드가 끝나야 팝업 안 버튼이 interactable이라 내비게이션이 된다
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertSounds(0, 1, S + "열기 페이드 동안 소리 없음");
        // 입력 중에는 TMP가 내비게이션을 막으므로 입력을 끝낸다 (ESC가 입력만 끝내는 것과 같다)
        popup.ChartNameInput.DeactivateInputField();
        yield return null;

        // 팝업 안 이동: ↓ 레벨 1, ↓ 만들기 1, ← 취소 1, 끝에서 ← 0
        Mark();
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        Assert.AreEqual(popup.CreateButton.gameObject, es.currentSelectedGameObject, S + "↓↓ → 만들기");
        Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
        Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
        AssertSounds(3, 0, S + "팝업 ↓ ↓ ← (끝에서 ← 0)");

        // 팝업이 열린 동안 뒤 화면 키 0
        Mark();
        CallKey(s, "OnSwitchTab"); CallKey(s, "OnNextChart"); CallKey(s, "OnPrevChart");
        yield return WaitRealtime(Gap);
        Assert.AreEqual(ChartType.Custom, s.CurrentTab, S + "팝업 열림 중 Tab 무시");
        AssertSounds(0, 0, S + "팝업 열림 중 Tab · ←→");

        // 입력칸 마우스 클릭 1, 글자 입력 0
        Mark();
        PointerDown(es, popup.ChartNameInput.gameObject); yield return WaitRealtime(Gap);
        Assert.AreEqual(popup.ChartNameInput.gameObject, es.currentSelectedGameObject, S + "입력칸 클릭 → 선택");
        popup.ChartNameInput.text = "";
        yield return WaitRealtime(Gap);
        AssertSounds(1, 0, S + "입력칸 클릭 · 글자 지우기");

        // 빈 이름 만들기: 클릭 0 (오류 표시, 이름 칸으로 되돌리는 선택도 0)
        Mark();
        popup.CreateButton.onClick.Invoke(); yield return WaitRealtime(Gap);
        Assert.IsTrue(popup.HasError, S + "빈 이름 → 오류");
        Assert.IsTrue(popup.IsOpen, S + "오류면 팝업 그대로");
        AssertSounds(0, 0, S + "빈 이름 만들기");

        // 취소 버튼: 클릭 1, 닫힘 선택 복원 0
        Mark();
        es.SetSelectedGameObject(Get<UnityEngine.UI.Button>(popup, "cancelButton").gameObject);
        yield return null;
        ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "취소 → 닫힘");
        Assert.IsTrue(s.IsNewChartRowChosen, S + "닫으면 + 줄");
        AssertSounds(0, 1, S + "취소 버튼 (Enter)");

        // Enter로 다시 열기 1, ESC 취소 1
        Mark();
        CallKey(s, "OnStartKey"); yield return WaitRealtime(Gap);
        Assert.AreEqual(popup, GameManager.UI.TopPopup, S + "Enter → 다시 열림");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "ESC → 닫힘");
        AssertSounds(0, 2, S + "Enter 열기 1 + ESC 취소 1");
    }

    /// <summary>옛 M4: 팝업이 열려 있으면 E · Tab · 1 · 2가 동작하지 않음</summary>
    private IEnumerator PopupBlocksKeys(Canvas_SongSelect songSelect)
    {
        const string S = "[2 팝업 중 키 막힘] ";
        Assert.IsTrue(songSelect.IsNewChartRowChosen, S + "+ 줄");

        CallKey(songSelect, "OnStartKey");
        yield return null;
        Assert.IsTrue(GameManager.UI.HasOpenPopup, S + "+ 줄 Enter → 팝업");

        float speed = songSelect.ScrollMultiplier;
        CallKey(songSelect, "OnSwitchTab");
        CallKey(songSelect, "OnSpeedUpStarted");
        CallKey(songSelect, "OnSpeedUpCanceled");
        CallKey(songSelect, "OnSpeedDownStarted");
        CallKey(songSelect, "OnSpeedDownCanceled");
        int starts = InGameLauncher.EditorStartCount;
        CallKey(songSelect, "OnEditKey");
        yield return null;

        Assert.AreEqual(ChartType.Custom, songSelect.CurrentTab, S + "Tab 무시");
        Assert.AreEqual(speed, songSelect.ScrollMultiplier, 1e-4f, S + "1 · 2 무시");
        Assert.AreEqual(starts, InGameLauncher.EditorStartCount, S + "E 무시");
        Assert.AreEqual(songSelect.NewChartPopup, GameManager.UI.TopPopup, S + "팝업 그대로");

        // ESC → 닫고 + 줄을 다시 고른다
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return null;
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "ESC → 닫힘");
        Assert.IsTrue(songSelect.IsNewChartRowChosen, S + "닫으면 + 줄");
        // 다음 단계가 실제 Enter로 다시 열므로 닫는 연출이 끝날 때까지 기다린다
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
    }

    /// <summary>옛 M5: (실제 키 상태) 팝업을 연 Enter로는 만들지 않음 → 뗌 → 빈 이름 Enter 오류 → 이름 넣고 Enter → 에디터</summary>
    private IEnumerator EnterThatOpenedPopup(Canvas_SongSelect songSelect)
    {
        const string S = "[3 연 Enter] ";
        Assert.IsTrue(songSelect.IsNewChartRowChosen, S + "+ 줄");
        int starts = InGameLauncher.EditorStartCount;

        // Enter 누름 (SongSelect/Start) → 팝업. 같은 Enter로 TMP가 onSubmit을 불러도 만들지 않는다
        Press(Key.Enter);
        yield return null;
        Popup_NewChart popup = songSelect.NewChartPopup;
        Assert.AreEqual(popup, GameManager.UI.TopPopup, S + "Enter → 새 채보 팝업");
        Assert.IsTrue(popup.IsWaitingOpenKeyRelease, S + "연 Enter를 아직 떼지 않음");
        popup.ChartNameInput.onSubmit.Invoke(popup.ChartNameInput.text);
        yield return null;
        yield return null;
        Assert.AreEqual(starts, InGameLauncher.EditorStartCount, S + "팝업을 연 Enter로는 만들지 않는다");
        Assert.IsTrue(popup.IsOpen, S + "팝업이 떠 있다");
        Assert.AreEqual(popup.ChartNameInput.gameObject, EventSystem.current.currentSelectedGameObject, S + "입력칸 선택 유지");

        // 뗌 → 이제 Enter로 결정
        ReleaseAll();
        yield return null;
        Assert.IsFalse(popup.IsWaitingOpenKeyRelease, S + "Enter를 떼면 결정 가능");

        popup.ChartNameInput.text = "";
        popup.ChartNameInput.onSubmit.Invoke("");
        yield return null;
        Assert.IsTrue(popup.HasError, S + "이름을 지우고 Enter → 오류");
        Assert.AreEqual(starts, InGameLauncher.EditorStartCount, S + "오류면 넘어가지 않는다");

        popup.ChartNameInput.text = "Enter 테스트";
        Press(Key.Enter);
        popup.ChartNameInput.onSubmit.Invoke(popup.ChartNameInput.text);
        ReleaseAll();
        Assert.AreEqual(starts + 1, InGameLauncher.EditorStartCount, S + "이름을 넣고 Enter → 에디터");
        yield return WaitScene(GameConstants.Scenes.Editor);
    }

    // ───── 도우미 ─────

    private void Mark()
    {
        move0 = sound.UiMovePlayCount;
        click0 = sound.UiClickPlayCount;
    }

    /// <param name="what">단계 이름이 붙은 설명</param>
    private void AssertSounds(int move, int click, string what)
    {
        Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
        Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
    }

    /// <summary>Canvas_SongSelect의 입력 액션 콜백을 빈 CallbackContext로 직접 부른다</summary>
    private static void CallKey(Canvas_SongSelect s, string method)
    {
        Call(s, method, default(InputAction.CallbackContext));
    }

    private static PointerEventData Pointer(EventSystem es) => new PointerEventData(es) { button = PointerEventData.InputButton.Left };

    /// <summary>마우스 누름 · 뗌 (Selectable.OnPointerDown이 포인터 이벤트로 선택한다)</summary>
    private static void PointerDown(EventSystem es, GameObject target)
    {
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerUpHandler);
    }

    private static Btn_MyChartItem FindRow(Canvas_SongSelect s, string chartId)
    {
        foreach (Btn_MyChartItem row in s.MyChartRows)
            if (row.Chart.chartId == chartId) return row;
        Assert.Fail($"{chartId} 줄 없음");
        return null;
    }

    private static int StopIndex(Canvas_SongSelect songSelect)
    {
        return Get<int>(songSelect, "chosenStop");
    }

    /// <summary>테스트용 나만의 채보 (공식 곡, 노트 하나)를 저장한다. 끝나면 TearDown이 지운다</summary>
    private static void SaveTestChart()
    {
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            chartId = TestChartId,
            songId = TestCharts.OfficialSongId,
            type = ChartData.TypeCustom,
            chartName = "탭 합치기 테스트",
            keyCount = GameConstants.Editor.LaneCount,
            level = 3,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData> { new NoteData { beat = 8f, lane = 1, type = NoteData.TypeShort } }
        };
        Assert.IsTrue(ChartRepository.TrySave(chart, out string error), error);
    }

    /// <summary>에디터에서 나가기 (저장하지 않은 변경이 있으면 확인 팝업의 나가기)</summary>
    private static IEnumerator ExitEditor()
    {
        EditorScene editor = Object.FindFirstObjectByType<EditorScene>();
        Assert.IsNotNull(editor, "에디터 씬");
        Call(editor, "OnExitRequested");
        yield return null;
        if (GameManager.UI.TopPopup is Popup_Confirm confirm) confirm.ConfirmButton.onClick.Invoke();
        yield return WaitScene(GameConstants.Scenes.SongSelect);
    }
}
