using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static PlayTestUtil;

/// <summary>
/// 곡 선택 Del 채보 삭제 · 휴지통 (12/1, 와이어프레임 24) PlayMode 확인 (EnterPlayMode, 곡을 재생하지 않는다).
/// <para>Delete_TrashTargetThenConfirmAlertSelection (테스트 채보 3개로 휴지통 대상을 본 뒤 차례로 지운다)</para>
/// - 휴지통 대상 (12/1 수정): 고른 채보 줄 옆에만 나온다. 다른 줄에 마우스를 올려도 그대로, 클릭 · ↓로 고르면 바로 옮겨지고, + 줄 · 보이는 칸 밖이면 숨김,
///   휴지통 클릭의 확인 대상 = 고른 줄 (Del과 같음). 지우지 않고 취소한다 (옛 D3)
/// - 삭제: Del → 확인(위험 · 처음 선택 취소) → ESC 취소 → 그대로 / Del → 삭제 → 파일 · 기록 · 마지막 선택 정리, 다음 채보 선택 → 완료 알림(체크 · [확인] 하나) → Enter 닫힘
///   → 휴지통 클릭(줄 옆 위치) → 삭제 → 이전 채보 → 알림 ESC 닫힘 → Del로 마지막 테스트 채보 삭제 → 규칙대로(다른 채보가 없으면 + 줄) → 알림 클릭 닫힘
///   → 기존 확인 팝업(종료 확인) 모양 그대로 → 공식 탭 · + 줄에서 Del은 아무 일도 없음(소리 없음) (옛 D1)
/// <para>D4_AddRowStaysAtGroupEnd_AfterDelete</para>
/// - + 줄 위치 (12/1 고침): 지운 직후 + 새 채보 생성 줄이 곡 묶음 맨 끝인지 (첫 · 가운데 · 마지막 · 하나 남은 채보 삭제, 새 채보를 만든 직후 그 채보 삭제).
///   삭제 확인과 같은 프레임(ForceRebuildLayoutImmediate 직후)과 다음 프레임 모두 자식 순서 · 화면 위치로 본다.
///   실제 사용자 채보가 섞이지 않게 나만의 채보 폴더를 임시 폴더로 바꿔(ChartRepository.CustomRootOverride) 테스트 채보만 둔다.
/// 키 안내 줄 3상태 · F1 설정 · 편집 버튼(옛 D2)은 공식 채보 진입과 합쳐 SongSelectOfficialPlayTests.SongSelect_Official_SoundSpeedKeyGuideSettingsEdit로 옮겼다.
/// 테스트용 나만의 채보는 테스트 곡(Critical Velocity)에 my_0000_testdel_* 이름(목록 맨 아래)으로 만들고 끝나면 TearDown이 지운다. 실제 사용자 채보 · 공식 채보는 건드리지 않는다.
/// 마지막 선택 · 기록이 저장된 PlayerData.json은 [PlayerDataGuard]가 테스트 전 내용으로 되돌린다.
/// </summary>
[PlayerDataGuard]
public class SongSelectDeletePlayTests
{
    private const string ChartIdPrefix = "my_0000_testdel_";
    private static readonly string[] TestChartIds = { ChartIdPrefix + "1", ChartIdPrefix + "2", ChartIdPrefix + "3" };

    /// <summary>D4 전용 나만의 채보 폴더 (임시 캐시 안, 테스트 채보만 들어간다. 끝나면 폴더째 지운다)</summary>
    private static string IsolatedRoot => Path.Combine(Application.temporaryCachePath, "SongSelectDeletePlayTests_MyCharts");

    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
        yield return new EnterPlayMode();
        PrepareInput();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ReleaseAll();
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
        // D4 임시 폴더: 연결점을 되돌리고 폴더째 지운다 (테스트 채보만 있다)
        ChartRepository.CustomRootOverride = null;
        if (Directory.Exists(IsolatedRoot)) Directory.Delete(IsolatedRoot, true);
        // 테스트 채보만 지운다 (이름으로 골라서, 실패해도 지워지게 TearDown에서)
        foreach (string chartId in TestChartIds)
        {
            string path = ChartRepository.GetChartPath(TestCharts.OfficialSongId, chartId, ChartType.Custom);
            if (File.Exists(path)) File.Delete(path);
        }
    }

    // ───── 휴지통 대상 (옛 D3) → 삭제 (옛 D1) ─────

    /// <summary>1단계 시간: D3 2.7 + D1 3.8초. 테스트 채보 3개로 휴지통 대상을 본 뒤(지우지 않음) 같은 채보를 차례로 지운다</summary>
    [UnityTest]
    public IEnumerator Delete_TrashTargetThenConfirmAlertSelection()
    {
        yield return WaitManagers();
        foreach (string chartId in TestChartIds) SaveChart(chartId);
        yield return TrashFollowsChosenRow();
        yield return DeleteConfirmAlertSelection();
    }

    /// <summary>옛 D3: 휴지통은 고른 채보 줄 옆에만. 올림은 그대로, 클릭 · ↓는 바로 옮김, + 줄 · 칸 밖이면 숨김, 확인 대상 = 고른 줄. 지우지 않고 취소한다</summary>
    private IEnumerator TrashFollowsChosenRow()
    {
        const string S = "[1 휴지통 대상] ";
        // 목록은 채보 ID 내림차순이라 테스트 채보는 곡 묶음 맨 아래에 testdel_3 · 2 · 1 순서, 그다음이 + 줄
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = TestChartIds[2] });

        Canvas_SongSelect view = Object.FindFirstObjectByType<Canvas_SongSelect>();
        EventSystem es = EventSystem.current;
        Popup_Confirm popup = GameManager.UI.Get<Popup_Confirm>();
        StringBuilder log = new StringBuilder("[SongSelectDeletePlayTests] 휴지통 대상\n| 동작 | 고른 줄 | 휴지통 대상 줄 · 보임 |\n|---|---|---|\n");
        Btn_MyChartItem row3 = view.MyChartRows[RowIndex(view, TestChartIds[2])];
        Btn_MyChartItem row2 = view.MyChartRows[RowIndex(view, TestChartIds[1])];
        Btn_MyChartItem row1 = view.MyChartRows[RowIndex(view, TestChartIds[0])];
        Canvas.ForceUpdateCanvases();
        yield return null;

        // 탭 들어감: 진입 데이터의 채보(테스트 채보 중 첫 줄 testdel_3)
        TrashRow(view, "탭 들어감 (testdel_3 선택)", log);
        AssertTrashOn(view, row3, S + "들어오면 고른 줄");

        // 다른 줄에 마우스 올림: 고른 줄도 휴지통도 그대로
        PointerEventData hover = new PointerEventData(es);
        ExecuteEvents.Execute(row1.gameObject, hover, ExecuteEvents.pointerEnterHandler);
        yield return null;
        yield return null;
        TrashRow(view, "다른 줄(testdel_1)에 마우스 올림", log);
        Assert.AreEqual(TestChartIds[2], view.ChosenChart.chartId, S + "마우스 올림은 고르기가 아님");
        AssertTrashOn(view, row3, S + "마우스 올림으로 따라가지 않음");
        ExecuteEvents.Execute(row1.gameObject, hover, ExecuteEvents.pointerExitHandler);

        // 다른 줄 클릭: 고른 줄이 바뀌고 휴지통이 바로(다음 LateUpdate) 그 줄로
        PointerEventData click = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(row2.gameObject, click, ExecuteEvents.pointerClickHandler);
        yield return null;
        TrashRow(view, "다른 줄(testdel_2) 클릭", log);
        Assert.AreEqual(TestChartIds[1], view.ChosenChart.chartId, S + "클릭 = 고르기");
        AssertTrashOn(view, row2, S + "클릭한 줄");

        // ↓ 이동
        Move(es, MoveDirection.Down);
        yield return null;
        TrashRow(view, "↓ 이동", log);
        Assert.AreEqual(TestChartIds[0], view.ChosenChart.chartId, S + "↓ = 다음 채보");
        AssertTrashOn(view, row1, S + "↓로 고른 줄");

        // + 줄로 이동: 숨김
        Move(es, MoveDirection.Down);
        yield return null;
        TrashRow(view, "+ 줄로 이동", log);
        Assert.IsTrue(view.IsNewChartRowChosen, S + "↓ = + 줄");
        Assert.IsFalse(view.DeleteChartButton.gameObject.activeSelf, S + "+ 줄이면 휴지통 숨김");
        Assert.IsNull(view.DeleteTargetRow, S + "+ 줄이면 대상 줄 없음");

        // 다시 testdel_1로 와서, 고른 줄을 스크롤로 보이는 칸 밖에 둔다: 숨김
        Move(es, MoveDirection.Up);
        yield return null;
        AssertTrashOn(view, row1, S + "↑로 돌아온 줄");
        ScrollRect scroll = row1.GetComponentInParent<ScrollRect>();
        Assert.IsNotNull(scroll, S + "나만의 채보 목록 ScrollRect");
        ScrollRect.MovementType savedMovement = scroll.movementType;
        Vector2 savedPosition = scroll.content.anchoredPosition;
        scroll.StopMovement();
        scroll.movementType = ScrollRect.MovementType.Unrestricted;
        // 내용을 보이는 칸 높이의 두 배만큼 위로 올려 고른 줄을 칸 위쪽 밖으로 보낸다
        scroll.content.anchoredPosition = savedPosition + new Vector2(0f, scroll.viewport.rect.height * 2f);
        yield return null;
        yield return null;
        TrashRow(view, "고른 줄을 스크롤로 밖에 둠", log);
        Assert.AreEqual(TestChartIds[0], view.ChosenChart.chartId, S + "스크롤은 고르기를 바꾸지 않음");
        Assert.IsFalse(view.DeleteChartButton.gameObject.activeSelf, S + "줄 가운데가 보이는 칸 밖이면 숨김");
        scroll.content.anchoredPosition = savedPosition;
        scroll.movementType = savedMovement;
        yield return null;
        yield return null;
        AssertTrashOn(view, row1, S + "스크롤을 되돌리면 다시 보임");

        // 휴지통 클릭 → 확인 팝업 대상 = 고른 줄 (다른 줄에 마우스를 올려 둔 채로 눌러도)
        ExecuteEvents.Execute(row3.gameObject, hover, ExecuteEvents.pointerEnterHandler);
        yield return null;
        AssertTrashOn(view, row1, S + "누르기 전 다른 줄 마우스 올림에도 고른 줄");
        ExecuteEvents.Execute(view.DeleteChartButton.gameObject, click, ExecuteEvents.pointerEnterHandler);
        ExecuteEvents.Execute(view.DeleteChartButton.gameObject, click, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.AreSame(popup, GameManager.UI.TopPopup, S + "휴지통 클릭 → 삭제 확인");
        string confirmName = popup.MessageText.GetParsedText();
        StringAssert.Contains("삭제 테스트 1", confirmName, S + "확인 대상 = 고른 줄 (testdel_1)");
        log.Append($"| 휴지통 클릭 → 확인 팝업 | {view.ChosenChart.chartId} | 대상 \"{confirmName.Replace("\n", " / ")}\" |\n");
        popup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "취소 → 닫힘");
        foreach (string chartId in TestChartIds) Assert.IsTrue(ChartFileExists(chartId), S + "취소했으므로 그대로: " + chartId);

        // Del도 같은 대상
        yield return Tap(Key.Delete);
        Assert.AreSame(popup, GameManager.UI.TopPopup, S + "Del → 삭제 확인");
        Assert.AreEqual(confirmName, popup.MessageText.GetParsedText(), S + "Del과 휴지통 클릭의 대상이 같음");
        popup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "Del 확인 취소 → 닫힘");
        Debug.Log(log.ToString());
    }

    /// <summary>
    /// 옛 D1: Del → 확인(위험 · 처음 선택 취소) → ESC 취소 / Del → 삭제 → 파일 · 기록 · 마지막 선택 정리 → 완료 알림 → Enter 닫힘 → 휴지통 클릭 삭제 →
    /// 알림 ESC → Del로 마지막 테스트 채보 삭제 → 알림 클릭 → 기존 확인 팝업 모양 그대로 → + 줄 · 공식 탭 Del 무시
    /// </summary>
    private IEnumerator DeleteConfirmAlertSelection()
    {
        const string S = "[2 삭제] ";
        SubmitRecord(TestChartIds[1]);
        Assert.IsTrue(GameManager.PlayerData.SetLastCustom(TestCharts.OfficialSongId, TestChartIds[1]), S + "마지막 선택 칸 = testdel_2");
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = TestChartIds[1] });

        Canvas_SongSelect view = Object.FindFirstObjectByType<Canvas_SongSelect>();
        EventSystem es = EventSystem.current;
        Popup_Confirm popup = GameManager.UI.Get<Popup_Confirm>();
        SoundManager sound = GameManager.Sound;
        StringBuilder log = new StringBuilder("[SongSelectDeletePlayTests] 삭제\n");
        Assert.AreEqual(TestChartIds[1], view.ChosenChart.chartId, S + "testdel_2로 들어옴");
        Assert.AreEqual("CustomChart", view.KeyGuideStateName, S + "채보 줄 키 안내 상태");
        StringAssert.EndsWith(GameConstants.KeyGuide.Delete, view.KeyGuide.Describe()[view.KeyGuide.Describe().Count - 1], S + "채보 줄이면 Del 삭제");
        int group = view.ChosenStop.Group;
        int countBefore = GroupChartIds(view, group).Count;
        string headerBefore = view.SongGroupHeaders[group].CountText.text;
        AudioClip previewClip = sound.PreviewClip;

        // Del → 확인 (위험, 처음 선택 = 취소) → ESC 취소 → 그대로
        yield return Tap(Key.Delete);
        Assert.AreSame(popup, GameManager.UI.TopPopup, S + "Del → 삭제 확인");
        Assert.IsTrue(popup.IsDanger && !popup.IsAlert, S + "위험 확인 (알림 아님)");
        Assert.AreEqual(popup.CancelButton.gameObject, es.currentSelectedGameObject, S + "처음 선택 = 취소");
        Assert.AreEqual((Color32)UITheme.Current.danger, (Color32)popup.ConfirmButton.targetGraphic.color, S + "확인 버튼 빨강");
        Assert.AreEqual(GameConstants.Confirm.DeleteChartLabel, popup.ConfirmButton.GetComponentInChildren<TMP_Text>().text, S + "확인 버튼 글자");
        StringAssert.Contains("「" + "<noparse>삭제 테스트 2</noparse>" + "」", popup.MessageText.text, S + "확인 문구에 채보 이름");
        StringAssert.Contains(ColorUtility.ToHtmlStringRGB(UITheme.Current.danger), popup.SubMessageText.text, S + "경고 줄 빨강 (UITheme.danger)");
        log.Append($"확인 문구: {popup.MessageText.GetParsedText().Replace("\n", " / ")} | {popup.SubMessageText.GetParsedText().Replace("\n", " / ")}\n");
        yield return Tap(Key.Delete);
        Assert.AreSame(popup, GameManager.UI.TopPopup, S + "확인 팝업이 열린 동안 Del 무시 (팝업 그대로)");
        yield return Tap(Key.Escape);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "ESC = 취소");
        Assert.IsTrue(ChartFileExists(TestChartIds[1]), S + "취소하면 파일 그대로");
        Assert.AreEqual(TestChartIds[1], view.ChosenChart.chartId, S + "취소하면 선택 그대로");
        log.Append("Del → 확인 → ESC 취소: 파일 · 선택 그대로\n");

        // Del → 삭제 → 다음 채보 (같은 곡 다음 = testdel_1) → 완료 알림 → Enter 닫힘
        yield return Tap(Key.Delete);
        popup.ConfirmButton.onClick.Invoke();
        yield return null;
        Assert.IsFalse(ChartFileExists(TestChartIds[1]), S + "JSON 삭제");
        Assert.IsNull(GameManager.PlayerData.FindRecord(TestChartIds[1]), S + "기록 삭제");
        Assert.AreEqual(TestChartIds[0], GameManager.PlayerData.LastSelection.custom.chartId, S + "마지막 선택 칸 → 새로 고른 채보");
        Assert.AreEqual(TestChartIds[0], view.ChosenChart.chartId, S + "같은 곡의 다음 채보");
        Assert.AreEqual(countBefore - 1, GroupChartIds(view, group).Count, S + "그 곡 채보 수 하나 줄어듦");
        Assert.AreEqual(SongGroupHeader.FormatCount(countBefore - 1), view.SongGroupHeaders[group].CountText.text, S + "곡 머리 줄 채보 수");
        Assert.AreSame(previewClip, sound.PreviewClip, S + "같은 곡이라 미리 듣기 이어짐");
        Assert.IsTrue(sound.IsPreviewPlaying, S + "미리 듣기 계속");
        Assert.AreSame(popup, GameManager.UI.TopPopup, S + "완료 알림");
        Assert.IsTrue(popup.IsAlert && !popup.CancelButton.gameObject.activeSelf, S + "[확인] 하나");
        Assert.AreEqual(popup.ConfirmButton.gameObject, es.currentSelectedGameObject, S + "알림 처음 선택 = 확인");
        Assert.IsTrue(popup.IconCheckImage.gameObject.activeSelf && !popup.IconText.gameObject.activeSelf, S + "체크 아이콘");
        Assert.AreEqual(GameConstants.Confirm.AlertWidth, popup.Panel.rect.width, 0.5f, S + "알림 폭");
        Assert.AreEqual((Color32)UITheme.Current.accent, (Color32)popup.ConfirmButton.targetGraphic.color, S + "확인 = 강조 하늘색");
        log.Append($"삭제 1 (Del): {TestChartIds[1]} → 선택 {view.ChosenChart.chartId}, 머리 줄 {headerBefore} → {view.SongGroupHeaders[group].CountText.text}, 위쪽 숫자 {view.MyChartCountText.text}, " +
                   $"알림 \"{popup.MessageText.GetParsedText().Replace("\n", " / ")}\" 패널 {popup.Panel.rect.width:0}×{popup.Panel.rect.height:0}\n");
        int editorStarts = InGameLauncher.EditorStartCount;
        // UI Submit은 EventSystem이 "이번 프레임에 눌림"으로 읽으므로 직접 InputSystem.Update()하지 않고 프레임 업데이트에 맡긴다
        yield return TapInFrame(Key.Enter);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "Enter = 알림 닫힘");
        Assert.AreEqual(GameConstants.Scenes.SongSelect, SceneManager.GetActiveScene().name, S + "알림을 닫은 Enter로 시작하지 않음");
        Assert.AreEqual(editorStarts, InGameLauncher.EditorStartCount, S + "알림을 닫은 Enter로 에디터에 가지 않음");
        Assert.AreEqual(view.MyChartRows[view.ChosenStop.ChartIndex].gameObject, es.currentSelectedGameObject, S + "알림을 닫으면 새 선택 줄");

        // 휴지통 클릭 (고른 줄 testdel_1 옆) → 삭제 → 이전 채보 (testdel_1은 마지막이라 testdel_3) → ESC로 알림 닫힘
        yield return null;
        Btn_MyChartItem target = view.DeleteTargetRow;
        Assert.IsNotNull(target, S + "고른 채보 줄 옆 휴지통");
        Assert.AreEqual(TestChartIds[0], target.Chart.chartId, S + "휴지통 대상 = testdel_1");
        Assert.IsTrue(view.DeleteChartButton.gameObject.activeSelf, S + "휴지통 보임");
        Vector2 trash = CanvasCenter(view, (RectTransform)view.DeleteChartButton.transform);
        Vector2 rowCenter = CanvasCenter(view, (RectTransform)target.transform);
        Assert.AreEqual(1876f, trash.x, 0.5f, S + "휴지통 중심 x 1876");
        Assert.AreEqual(rowCenter.y, trash.y, 0.5f, S + "휴지통 y = 줄 가운데");
        log.Append($"휴지통 위치: ({trash.x:0.0}, {trash.y:0.0}), 줄 가운데 y {rowCenter.y:0.0}, 색 {Hex(view.DeleteChartButton.IconColor)}\n");
        PointerEventData pointer = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(view.DeleteChartButton.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        Assert.AreEqual((Color32)UITheme.Current.danger, (Color32)view.DeleteChartButton.IconColor, S + "마우스 올림 = 빨강 휴지통");
        ExecuteEvents.Execute(view.DeleteChartButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.AreSame(popup, GameManager.UI.TopPopup, S + "휴지통 클릭 → 삭제 확인");
        Assert.AreEqual(popup.CancelButton.gameObject, es.currentSelectedGameObject, S + "휴지통 확인 처음 선택 = 취소");
        popup.ConfirmButton.onClick.Invoke();
        yield return null;
        Assert.IsFalse(ChartFileExists(TestChartIds[0]), S + "testdel_1 JSON 삭제");
        Assert.AreEqual(TestChartIds[2], view.ChosenChart.chartId, S + "마지막 채보를 지우면 같은 곡의 이전 채보");
        log.Append($"삭제 2 (휴지통): {TestChartIds[0]} → 선택 {view.ChosenChart.chartId}\n");
        popup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "ESC = 알림 닫힘");

        // Del로 마지막 테스트 채보 → 규칙대로 (그 곡에 다른 채보가 없으면 + 줄, 있으면 이전 채보)
        List<string> ids = GroupChartIds(view, group);
        int index = ids.IndexOf(TestChartIds[2]);
        int expectedIndex = MyChartListNavigator.ChartAfterDelete(ids.Count, index);
        ids.RemoveAt(index);
        yield return Tap(Key.Delete);
        popup.ConfirmButton.onClick.Invoke();
        yield return null;
        Assert.IsFalse(ChartFileExists(TestChartIds[2]), S + "testdel_3 JSON 삭제");
        if (expectedIndex < 0)
        {
            Assert.IsTrue(view.IsNewChartRowChosen, S + "그 곡의 마지막 채보를 지우면 + 줄");
            Assert.AreEqual(GameConstants.SongSelect.NewChartStartLabel, view.StartLabel, S + "+ 줄 시작 버튼 글자");
        }
        else Assert.AreEqual(ids[expectedIndex], view.ChosenChart.chartId, S + "다른 채보가 있으면 규칙대로 이전 채보");
        log.Append($"삭제 3 (Del): {TestChartIds[2]} → {(expectedIndex < 0 ? "+ 줄" : "이전 채보 " + ids[expectedIndex])} (그 곡 남은 채보 {ids.Count}개)\n");
        popup.ConfirmButton.onClick.Invoke();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "클릭 = 알림 닫힘");

        // 기존 확인 팝업 모양 그대로 (알림 모드를 쓴 뒤 종료 확인)
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, GameConstants.Confirm.QuitIsDanger), S + "종료 확인 열기");
        yield return null;
        HorizontalLayoutGroup buttons = popup.ConfirmButton.transform.parent.GetComponent<HorizontalLayoutGroup>();
        Assert.IsTrue(popup.CancelButton.gameObject.activeSelf && !popup.IsAlert, S + "버튼 두 개");
        Assert.AreEqual(GameConstants.Confirm.Width, popup.Panel.rect.width, 0.5f, S + "폭 560");
        Assert.AreEqual(0, buttons.padding.left + buttons.padding.right, S + "버튼 줄 여백 0");
        Assert.IsTrue(popup.IconText.gameObject.activeSelf && !popup.IconCheckImage.gameObject.activeSelf, S + "\"!\" 아이콘");
        Assert.AreEqual((Color32)UITheme.Current.danger, (Color32)popup.ConfirmButton.targetGraphic.color, S + "종료 = 위험 빨강");
        Assert.AreEqual(popup.CancelButton.gameObject, es.currentSelectedGameObject, S + "종료 확인 처음 선택 = 취소");
        KeyGuideBar popupGuide = popup.GetComponentInChildren<KeyGuideBar>(true);
        CollectionAssert.AreEqual(new[] { "←→ 선택", "Enter 결정", "ESC 취소" }, popupGuide.Describe(), S + "확인 팝업 키 안내");
        log.Append($"종료 확인: 버튼 {(popup.CancelButton.gameObject.activeSelf ? 2 : 1)}개, 폭 {popup.Panel.rect.width:0}, 확인 색 {Hex(popup.ConfirmButton.targetGraphic.color)}, 키 안내 {string.Join(" · ", popupGuide.Describe())}\n");
        popup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);

        // + 줄 · 공식 탭에서 Del: 아무 일도 없음 (소리 없음)
        if (!view.IsNewChartRowChosen)
        {
            Call(view, "ChooseStop", view.MyChartNavigator.AddRowOfGroup(group), "테스트");
            yield return null;
        }
        Assert.AreEqual("CustomOther", view.KeyGuideStateName, S + "+ 줄 키 안내 상태");
        int clicks = sound.UiClickPlayCount;
        yield return Tap(Key.Delete);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "+ 줄에서 Del 무시");
        yield return Tap(Key.Tab);
        Assert.AreEqual(ChartType.Official, view.CurrentTab, S + "Tab → 공식");
        yield return Tap(Key.Delete);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "공식 탭에서 Del 무시");
        Assert.AreEqual(clicks, sound.UiClickPlayCount, S + "Del 무시 = 클릭 소리 없음");
        log.Append("+ 줄 · 공식 탭 Del: 팝업 없음, 클릭 소리 없음\n");
        Debug.Log(log.ToString());
    }

    /// <summary>↑↓: EventSystem이 키보드 선택 오브젝트(고른 줄)에 보내는 이동 이벤트를 그대로 보낸다</summary>
    private static void Move(EventSystem es, MoveDirection direction)
    {
        Assert.IsNotNull(es.currentSelectedGameObject, "키보드 선택 없음");
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = direction }, ExecuteEvents.moveHandler);
    }

    /// <summary>표 한 줄: 동작 · 고른 줄 · 휴지통 대상 줄과 보임</summary>
    private static void TrashRow(Canvas_SongSelect view, string action, StringBuilder log)
    {
        string chosen = view.IsNewChartRowChosen ? "+ 줄" : view.ChosenChart != null ? view.ChosenChart.chartId : "-";
        Btn_MyChartItem target = view.DeleteTargetRow;
        bool shown = view.DeleteChartButton.gameObject.activeSelf;
        string where = target != null && shown
            ? $"{target.Chart.chartId} · 보임 (y {CanvasCenter(view, (RectTransform)view.DeleteChartButton.transform).y:0.0} / 줄 {CanvasCenter(view, (RectTransform)target.transform).y:0.0})"
            : "숨김";
        log.Append($"| {action} | {chosen} | {where} |\n");
    }

    /// <summary>휴지통이 그 줄 옆에 보이는지 (중심 x 1876, y = 줄 가운데)</summary>
    private static void AssertTrashOn(Canvas_SongSelect view, Btn_MyChartItem row, string message)
    {
        Assert.IsTrue(view.DeleteChartButton.gameObject.activeSelf, message + ": 보임");
        Assert.AreSame(row, view.DeleteTargetRow, message + ": 대상 줄");
        Vector2 trash = CanvasCenter(view, (RectTransform)view.DeleteChartButton.transform);
        Assert.AreEqual(1876f, trash.x, 0.5f, message + ": 중심 x");
        Assert.AreEqual(CanvasCenter(view, (RectTransform)row.transform).y, trash.y, 0.5f, message + ": y = 줄 가운데");
    }

    // ───── D4 지운 직후 + 줄 위치 ─────

    [UnityTest]
    public IEnumerator D4_AddRowStaysAtGroupEnd_AfterDelete()
    {
        yield return WaitManagers();
        // 도메인 리로드로 정적 값이 지워질 수 있어 플레이 모드에 들어온 뒤에 바꾼다
        if (Directory.Exists(IsolatedRoot)) Directory.Delete(IsolatedRoot, true);
        ChartRepository.CustomRootOverride = IsolatedRoot;
        string[] ids = { ChartIdPrefix + "1", ChartIdPrefix + "2", ChartIdPrefix + "3", ChartIdPrefix + "4" };
        foreach (string chartId in ids) SaveChart(chartId);
        // 목록은 채보 ID 내림차순: testdel_4 · 3 · 2 · 1 · + 줄
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = ids[3] });

        Canvas_SongSelect view = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Popup_Confirm popup = GameManager.UI.Get<Popup_Confirm>();
        StringBuilder log = new StringBuilder("[SongSelectDeletePlayTests] D4\n| 경우 | 지운 뒤 고른 줄 | 묶음 순서 (같은 프레임) | + 줄 맨 끝 |\n|---|---|---|---|\n");
        int group = view.ChosenStop.Group;
        Assert.AreEqual(ids.Length, GroupChartIds(view, group).Count, "임시 폴더의 테스트 채보 4개만");
        log.Append($"| 시작 | {view.ChosenChart.chartId} | {GroupOrder(view, group)} | {IsAddRowLast(view, group)} |\n");

        // 1. 첫 채보 삭제 → 다음(testdel_3)
        yield return DeleteChosenAndCheck(view, popup, group, "첫 채보(testdel_4) 삭제", ids[2], log);
        // 2. 가운데 채보 삭제 (testdel_2를 클릭으로 고름) → 다음(testdel_1)
        ExecuteEvents.Execute(view.MyChartRows[RowIndex(view, ids[1])].gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.AreEqual(ids[1], view.ChosenChart.chartId);
        yield return DeleteChosenAndCheck(view, popup, group, "가운데 채보(testdel_2) 삭제", ids[0], log);
        // 3. 마지막 채보 삭제 (testdel_1) → 이전(testdel_3)
        yield return DeleteChosenAndCheck(view, popup, group, "마지막 채보(testdel_1) 삭제", ids[2], log);
        // 4. 하나 남은 채보 삭제 → + 줄만
        yield return DeleteChosenAndCheck(view, popup, group, "하나 남은 채보(testdel_3) 삭제", null, log);
        Assert.AreEqual(0, GroupChartIds(view, group).Count, "채보 없음");

        // 5. 사용자 재현 순서: 채보가 있는 곡에 새 채보를 만들고(새 ID = 맨 위) 곡 선택으로 돌아와 그 채보를 바로 삭제
        SaveChart(ids[0]);
        SaveChart(ids[1]);
        string newId = ChartRepository.CreateNewCustomChartId(TestCharts.OfficialSongId);
        Assert.IsNotNull(newId);
        SaveChart(newId, "새 채보");
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = newId });
        view = Object.FindFirstObjectByType<Canvas_SongSelect>();
        popup = GameManager.UI.Get<Popup_Confirm>();
        group = view.ChosenStop.Group;
        Assert.AreEqual(newId, view.ChosenChart.chartId, "새 채보가 맨 위에서 골라짐");
        log.Append($"| 새 채보를 만든 뒤 들어옴 | {view.ChosenChart.chartId} | {GroupOrder(view, group)} | {IsAddRowLast(view, group)} |\n");
        yield return DeleteChosenAndCheck(view, popup, group, "새 채보를 만든 직후 그 채보 삭제", ids[1], log);

        Debug.Log(log.ToString());
        ChartRepository.CustomRootOverride = null;
    }

    /// <summary>
    /// 고른 채보를 Del → [삭제]로 지우고, 같은 프레임(ForceRebuildLayoutImmediate 직후)과 다음 프레임에 + 줄이 묶음 맨 끝 · 화면에서도 마지막 줄 아래인지 본다. 완료 알림은 닫는다.
    /// </summary>
    /// <param name="expectedChartId">지운 뒤 고를 채보. null이면 + 줄</param>
    private static IEnumerator DeleteChosenAndCheck(Canvas_SongSelect view, Popup_Confirm popup, int group, string label, string expectedChartId, StringBuilder log)
    {
        yield return Tap(Key.Delete);
        Assert.AreSame(popup, GameManager.UI.TopPopup, label + ": 삭제 확인");
        popup.ConfirmButton.onClick.Invoke();

        // 같은 프레임: 지운 줄의 Destroy가 아직 끝나지 않은 때
        RectTransform content = (RectTransform)view.SongGroupHeaders[group].transform.parent;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        string order = GroupOrder(view, group);
        string chosen = view.IsNewChartRowChosen ? "+ 줄" : view.ChosenChart.chartId;
        log.Append($"| {label} | {chosen} | {order} | {IsAddRowLast(view, group)} |\n");
        if (expectedChartId == null) Assert.IsTrue(view.IsNewChartRowChosen, label + ": + 줄 선택");
        else Assert.AreEqual(expectedChartId, view.ChosenChart.chartId, label + ": 고른 줄");
        AssertAddRowLast(view, group, label + " (같은 프레임)");

        yield return null;
        AssertAddRowLast(view, group, label + " (다음 프레임)");
        Assert.AreSame(popup, GameManager.UI.TopPopup, label + ": 완료 알림");
        popup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
    }

    /// <summary>곡 묶음 자식 (머리 줄 다음 ~ 다음 곡 머리 줄 앞)</summary>
    private static List<Transform> GroupChildren(Canvas_SongSelect view, int group)
    {
        Transform header = view.SongGroupHeaders[group].transform;
        Transform content = header.parent;
        List<Transform> children = new List<Transform>();
        for (int i = header.GetSiblingIndex() + 1; i < content.childCount; i++)
        {
            Transform child = content.GetChild(i);
            if (child.GetComponent<SongGroupHeader>() != null) break;
            children.Add(child);
        }
        return children;
    }

    /// <summary>묶음 순서 문자열: 오브젝트 이름(채보 이름), 꺼진 자식은 [꺼짐]</summary>
    private static string GroupOrder(Canvas_SongSelect view, int group)
    {
        List<string> names = new List<string>();
        foreach (Transform child in GroupChildren(view, group))
        {
            Btn_MyChartItem row = child.GetComponent<Btn_MyChartItem>();
            string name = row != null && row.Chart != null ? $"{child.name}({row.Chart.chartName})" : child.name;
            names.Add(child.gameObject.activeSelf ? name : name + "[꺼짐]");
        }
        return string.Join(" · ", names);
    }

    private static bool IsAddRowLast(Canvas_SongSelect view, int group)
    {
        List<Transform> children = GroupChildren(view, group);
        return children.Count > 0 && children[children.Count - 1] == view.NewChartRow.transform;
    }

    /// <summary>+ 줄이 묶음 자식 맨 끝이고, 꺼진 자식이 묶음 안에 없고, 화면에서도 마지막 채보 줄(없으면 머리 줄)보다 아래</summary>
    private static void AssertAddRowLast(Canvas_SongSelect view, int group, string message)
    {
        List<Transform> children = GroupChildren(view, group);
        Assert.IsTrue(IsAddRowLast(view, group), message + ": + 줄이 묶음 맨 끝 — " + GroupOrder(view, group));
        Assert.IsTrue(view.NewChartRow.gameObject.activeSelf, message + ": + 줄 보임");
        foreach (Transform child in children) Assert.IsTrue(child.gameObject.activeSelf, message + ": 묶음 안에 꺼진 줄이 남아 있음 — " + child.name);
        Transform above = children.Count >= 2 ? children[children.Count - 2] : view.SongGroupHeaders[group].transform;
        Assert.Less(CanvasCenter(view, (RectTransform)above).y, CanvasCenter(view, (RectTransform)view.NewChartRow.transform).y, message + ": 화면에서도 + 줄이 아래");
    }

    // ───── 도우미 ─────

    /// <summary>Canvas 기준 사각형 (왼쪽 위 0,0, y는 아래로)</summary>
    private static Rect InCanvas(Canvas_SongSelect view, RectTransform rect)
    {
        RectTransform canvas = (RectTransform)view.transform;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = canvas.InverseTransformPoint(corners[0]);
        Vector2 max = canvas.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x - canvas.rect.xMin, canvas.rect.yMax - max.y, max.x - canvas.rect.xMin, canvas.rect.yMax - min.y);
    }

    private static Vector2 CanvasCenter(Canvas_SongSelect view, RectTransform rect) => InCanvas(view, rect).center;

    private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

    private static int RowIndex(Canvas_SongSelect view, string chartId)
    {
        for (int i = 0; i < view.MyChartRows.Count; i++)
            if (view.MyChartRows[i].Chart.chartId == chartId) return i;
        Assert.Fail("채보 줄 없음: " + chartId);
        return -1;
    }

    /// <summary>곡 묶음의 채보 ID (목록 순서)</summary>
    private static List<string> GroupChartIds(Canvas_SongSelect view, int group)
    {
        List<string> ids = new List<string>();
        int first = view.MyChartNavigator.FirstStopOfGroup(group);
        int addRow = view.MyChartNavigator.AddRowOfGroup(group);
        for (int stop = first; stop < addRow; stop++) ids.Add(view.MyChartRows[view.MyChartNavigator.Get(stop).ChartIndex].Chart.chartId);
        return ids;
    }

    private static bool ChartFileExists(string chartId) => File.Exists(ChartRepository.GetChartPath(TestCharts.OfficialSongId, chartId, ChartType.Custom));

    /// <summary>테스트 채보 (테스트 곡, 노트 하나). 이름 "삭제 테스트 n"</summary>
    private static void SaveChart(string chartId) => SaveChart(chartId, "삭제 테스트 " + chartId.Substring(ChartIdPrefix.Length));

    /// <summary>테스트 채보 (테스트 곡, 노트 하나), 이름을 정해서</summary>
    private static void SaveChart(string chartId, string chartName)
    {
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            chartId = chartId,
            songId = TestCharts.OfficialSongId,
            type = ChartData.TypeCustom,
            chartName = chartName,
            keyCount = GameConstants.Editor.LaneCount,
            level = 3,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData> { new NoteData { beat = 8f, lane = 1, type = NoteData.TypeShort } }
        };
        Assert.IsTrue(ChartRepository.TrySave(chart, out string error), error);
    }

    /// <summary>테스트 채보에 기록 하나 (일반 플레이 결과). 삭제하면 지워지는지 본다</summary>
    private static void SubmitRecord(string chartId)
    {
        ScoreCalculator score = new ScoreCalculator(1);
        score.Add(JudgeType.Perfect);
        RecordUpdateResult update = GameManager.PlayerData.SubmitResult(
            new InGameEntryData { songId = TestCharts.OfficialSongId, chartId = chartId, chartType = ChartType.Custom, mode = InGameMode.Normal },
            ResultData.FromScore(score));
        Assert.IsTrue(update.isRecorded, update.skipReason);
        Assert.IsNotNull(GameManager.PlayerData.FindRecord(chartId));
    }

    /// <summary>키 상태를 큐에만 넣고 그 프레임의 입력 업데이트에서 처리되게 한다 (EventSystem의 Submit 확인용)</summary>
    private static IEnumerator TapInFrame(Key key)
    {
        InputSystem.QueueStateEvent(Board, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Board, new KeyboardState());
        yield return null;
    }
}
