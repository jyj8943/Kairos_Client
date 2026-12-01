using System.Collections;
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

/// <summary>
/// 크레딧 팝업 PlayMode 확인 (와이어프레임 23_Popup_Credits, EnterPlayMode, 타이틀에서 설정 창을 연다 · 씬 이동 없음). 테스트 하나로 흐름을 잇는다.
/// - 설정 게임 탭: ↓ 게임 탭 → 판정 오프셋 → 크레딧(Btn_Credits) (오프셋 측정은 기능이 있을 때만 사이에 낀다), ↑로 되돌아감, 크레딧에서 ↓ = 게임 탭 버튼. 줄 3개가 패널 안
/// - Enter(Submit) → 크레딧 열림 (맨 위 팝업, 선택 = 닫기 버튼, 클릭 소리 1)
/// - 배치: 패널 880×660 가운데, 모든 TMP isTextOverflowing = false, 본문 높이 ≤ 상자 (스크롤 없음), 넥슨 안내 원문 · 곡 이름 줄(곡 목록 + 테마곡)
/// - 열린 동안 Tab 키(실제 키 입력) → 설정 탭 그대로
/// - 닫기 세 가지: ESC 키(UIManager) · 닫기 버튼 클릭 · Enter → 크레딧만 닫힘, 설정 창 열림, 선택 = Btn_Credits
/// </summary>
public class CreditsPlayTests
{
    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CR1_OpenFromSettings_Layout_Close()
    {
        yield return LoadAndWait(GameConstants.Scenes.Title);
        EventSystem es = EventSystem.current;
        SoundManager sound = GameManager.Sound;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        Popup_Credits credits = GameManager.UI.Get<Popup_Credits>();
        Assert.IsNotNull(credits, "UIManager에 Popup_Credits 등록");
        Assert.IsFalse(credits.IsOpen);
        StringBuilder log = new StringBuilder("[CreditsPlayTest] CR1\n");

        // 설정 창 → 게임 탭
        Assert.IsTrue(GameManager.UI.OpenSettings());
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Game; i++) { settings.ShowNextTab(); yield return null; }
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab);
        SettingsTab tabBefore = settings.CurrentTab;

        // 게임 탭 줄 3개가 패널 안
        Rect panel = ScreenRect(settings.Panel);
        foreach (Selectable item in settings.GetTabItems(SettingsTab.Game))
        {
            Rect row = ScreenRect((RectTransform)item.transform);
            Assert.IsTrue(Inside(panel, row), $"{item.name} 줄이 설정 패널 안 ({row} / {panel})");
        }
        RectTransform creditsRow = (RectTransform)settings.CreditsButton.transform.parent;
        log.Append($"설정 크레딧 줄 {creditsRow.name}: 화면 {ScreenRect(creditsRow)} · 패널 {panel}\n");

        // ↓: 게임 탭 → 판정 오프셋 → (오프셋 측정: 기능이 있을 때만) → 크레딧 → 게임 탭. 크레딧에서 ↑ = 바로 위 항목
        Selectable[] items = settings.GetTabItems(SettingsTab.Game).ToArray();
        Selectable[] expected = Popup_Settings.IsMeasureOffsetAvailable
            ? new Selectable[] { items[0], settings.MeasureOffsetButton, settings.CreditsButton }
            : new Selectable[] { items[0], settings.CreditsButton };
        CollectionAssert.AreEqual(expected, items, "게임 탭 항목 (오프셋 측정이 꺼져 있으면 판정 오프셋 → 크레딧)");
        GameObject gameTabButton = es.currentSelectedGameObject;
        StringBuilder order = new StringBuilder(gameTabButton.name);
        foreach (Selectable item in items)
        {
            Move(es, MoveDirection.Down); yield return null;
            Assert.AreEqual(item.gameObject, es.currentSelectedGameObject, "↓ " + item.name);
            order.Append(" → ").Append(es.currentSelectedGameObject.name);
        }
        Move(es, MoveDirection.Up); yield return null;
        Assert.AreEqual(items[items.Length - 2].gameObject, es.currentSelectedGameObject, "크레딧에서 ↑");
        Move(es, MoveDirection.Down); yield return null;
        Move(es, MoveDirection.Down); yield return null;
        Assert.AreEqual(gameTabButton, es.currentSelectedGameObject, "크레딧에서 ↓ = 게임 탭 버튼");
        log.Append("↓ 순서: ").Append(order).Append('\n');
        // 게임 탭 버튼의 ↑는 기존 설계대로 닫기 버튼이므로, ↓로 다시 크레딧까지 간다
        for (int i = 0; i < items.Length; i++) { Move(es, MoveDirection.Down); yield return null; }
        Assert.AreEqual(settings.CreditsButton.gameObject, es.currentSelectedGameObject, "↓ 끝 = 크레딧");

        // Enter → 크레딧 열림
        int click0 = sound.UiClickPlayCount;
        Submit(es);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsTrue(credits.IsOpen, "Enter로 크레딧 열림");
        Assert.AreSame(credits, GameManager.UI.TopPopup, "맨 위 팝업");
        Assert.IsTrue(settings.IsOpen, "설정 창은 열린 채");
        Assert.AreEqual(credits.CloseButton.gameObject, es.currentSelectedGameObject, "열면 닫기 버튼 선택");
        Assert.AreEqual(1, sound.UiClickPlayCount - click0, "열기 클릭 소리 1");
        Assert.Greater(credits.transform.GetSiblingIndex(), settings.transform.GetSiblingIndex(), "설정 창 위에 그림");
        Assert.IsTrue(credits.Backdrop != null && credits.Backdrop.gameObject.activeInHierarchy, "덮개 한 겹 더");

        // 배치 · 넘침
        yield return null;
        log.Append(LayoutReport(credits));
        Assert.AreEqual(880f, credits.Panel.rect.width, 0.01f);
        Assert.AreEqual(660f, credits.Panel.rect.height, 0.01f);
        Rect screen = new Rect(0, 0, Screen.width, Screen.height);
        Assert.IsTrue(Inside(screen, ScreenRect(credits.Panel)), "패널이 화면 안");
        foreach (TMP_Text text in credits.GetComponentsInChildren<TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, $"{text.name} 넘침 없음");
        }
        Assert.IsFalse(credits.IsScrollable, "지금 곡 수에서 본문이 상자 안 (스크롤 없음)");
        Assert.AreEqual(CreditsRules.NormalizeLines(GameConstants.Credits.NexonNotice), CreditsRules.NormalizeLines(credits.NexonNoticeText.text), "넥슨 안내 원문");
        System.Collections.Generic.List<string> titles = new System.Collections.Generic.List<string>();
        foreach (SongData song in GameManager.Songs.Songs) titles.Add(song.Title);
        Assert.AreEqual(CreditsRules.BuildPopupMusicLines(titles, GameConstants.Credits.PopupSongsPerLine), credits.MusicNamesText.text, "곡 이름 줄 = 곡 목록 순서 + 테마곡");

        // 열린 동안 설정 Tab 키 막힘 (실제 키 입력)
        yield return Tap(Key.Tab);
        Assert.AreEqual(tabBefore, settings.CurrentTab, "크레딧이 열린 동안 Tab 키로 설정 탭이 바뀌지 않음");
        Assert.IsTrue(credits.IsOpen);

        // ↑↓는 선택을 옮기지 않음 (본문이 짧아 스크롤도 없음)
        Move(es, MoveDirection.Down); yield return null;
        Assert.AreEqual(credits.CloseButton.gameObject, es.currentSelectedGameObject, "↓ 선택 그대로");

        // 닫기 1: ESC 키 → UIManager → 크레딧만
        yield return Tap(Key.Escape);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertClosedBack(credits, settings, es, "ESC");

        // 닫기 2: 닫기 버튼 클릭
        Assert.IsTrue(GameManager.UI.OpenCredits());
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        ExecuteEvents.Execute(credits.CloseButton.gameObject, new PointerEventData(es) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertClosedBack(credits, settings, es, "닫기 버튼");

        // 닫기 3: Enter (닫기 버튼 선택 상태)
        Assert.IsTrue(GameManager.UI.OpenCredits());
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(credits.CloseButton.gameObject, es.currentSelectedGameObject);
        Submit(es);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertClosedBack(credits, settings, es, "Enter");

        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        Debug.Log(log.ToString());
    }

    // ───── 도우미 ─────

    private static void AssertClosedBack(Popup_Credits credits, Popup_Settings settings, EventSystem es, string how)
    {
        Assert.IsFalse(credits.IsOpen, how + ": 크레딧 닫힘");
        Assert.IsTrue(settings.IsOpen, how + ": 설정 창은 열림");
        Assert.AreSame(settings, GameManager.UI.TopPopup, how + ": 맨 위 = 설정 창");
        Assert.AreEqual(settings.CreditsButton.gameObject, es.currentSelectedGameObject, how + ": 선택 = Btn_Credits");
    }

    private static string LayoutReport(Popup_Credits credits)
    {
        StringBuilder sb = new StringBuilder();
        RectTransform viewport = credits.Scroll.viewport;
        RectTransform content = credits.Scroll.content;
        sb.Append($"패널 {credits.Panel.rect.size} 화면 {ScreenRect(credits.Panel)} · 본문 상자 {viewport.rect.height:0.0} / 본문 {content.rect.height:0.0} (남음 {viewport.rect.height - content.rect.height:0.0})\n");
        sb.Append("| 글자 | 크기 | 줄 수 | 넘침 |\n|---|---|---|---|\n");
        foreach (TMP_Text text in credits.GetComponentsInChildren<TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            sb.Append($"| {text.name} | {text.fontSize} | {text.textInfo.lineCount} | {text.isTextOverflowing} |\n");
        }
        return sb.ToString();
    }

    private static Rect ScreenRect(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static bool Inside(Rect outer, Rect inner)
    {
        const float e = 0.5f;
        return inner.xMin >= outer.xMin - e && inner.yMin >= outer.yMin - e && inner.xMax <= outer.xMax + e && inner.yMax <= outer.yMax + e;
    }

    private static void Move(EventSystem es, MoveDirection dir)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = dir }, ExecuteEvents.moveHandler);
    }

    private static void Submit(EventSystem es)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
    }

    /// <summary>실제 키 입력 한 번 (누름 → 2프레임 → 뗌)</summary>
    private static IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        InputSystem.Update();
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
        yield return null;
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    private static IEnumerator LoadAndWait(string sceneName)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저 대기 시간 초과");
            yield return null;
        }
        if (SceneManager.GetActiveScene().name != sceneName) Assert.IsTrue(GameManager.Scene.Load(sceneName, null), $"{sceneName} 불러오기 시작");
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName || GameManager.Scene.Current == null || !GameManager.Scene.Current.IsEntered)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{sceneName} 대기 시간 초과");
            yield return null;
        }
    }
}
