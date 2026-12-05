using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static PlayTestUtil;

/// <summary>
/// 타이틀 화면 PlayMode 확인 (EnterPlayMode 방식, 타이틀 안에서 확인 · 메뉴 마우스 마지막 단계만 곡 선택으로 이동). 같은 타이틀 진입을 반복하던 테스트를 3개로 합쳤다.
/// 소리 횟수는 SoundManager.UiMovePlayCount · UiClickPlayCount 증가량. 입장 연출은 TestSpeed가 꺼 둔다 (TitleScene.SkipTitleIntroForTests).
/// <para>Title_Menu_KeysHighlightButtonSound (타이틀 메뉴)</para>
/// - 키 안내 "↑↓ 이동 · Enter 선택 · ESC 종료", ESC(실제 키) → 종료 확인 팝업, ESC 한 번 더 → 닫힘 · 게임은 끝나지 않음 (옛 KeyControl K5)
/// - 들어오면 Btn_Play만 강조, ↓(실제 키) → Btn_Editor만 강조, 종료 확인 팝업을 열었다 닫으면 Btn_Editor 강조로 돌아옴 (옛 KeyControl K7)
/// - 버튼 효과음: 첫 선택 이동 0 · ↓ 3번 = 3 · 코드 선택 0 · 갈 곳 없는 ← 0 · 맨 위 ↑(이어짐) 1 · 마우스 올림 1(선택 · 강조 이동) · 같은 버튼 다시 올림 0 ·
///   같은 프레임 두 번 = 1 · Enter 클릭 1 · 설정 창 닫힘 선택 복원 0 · 확인 팝업 동안 뒤 버튼 0 · 효과음 2D (옛 UIButtonSound U1)
/// - 타이틀 메뉴 마우스: TitleScene UISelectOnHover 4 · 입장 직후 Btn_Play · 마우스 올림 = 선택 · 강조 이동 + 이동 1 · 같은 버튼 다시 올림 0 · ↓ 이동 1 ·
///   다른 버튼 마우스 클릭 = 선택 + 실행, 클릭 1 · 이동 0 · Btn_Editor 클릭 → 곡 선택 나만의 채보 탭 (옛 UIButtonSound U2)
/// <para>Title_ConfirmPopup_SoundAndTone (확인 팝업)</para>
/// - 효과음: 열기 0 · ←→ 1 (끝 0) · 마우스 올림 1 · 취소(Enter) 클릭 1 · 닫힘 선택 복원 0 · ESC 클릭 1 · 위험 표시 확인 클릭 1 (콜백 1회) ·
///   설정 창 위에 연 확인 팝업 확인 클릭 1 (옛 PopupSound C1)
/// - 라벤더 톤: 위험이면 확인 버튼 · "!" 원 · 선택 링 빨강, 아니면 하늘색. 처음 선택은 취소. 3줄 문구면 패널이 늘어난다 (옛 PopupTone P1)
/// <para>Title_Settings_ToneSoundMeasureOffsetCredits (설정 창)</para>
/// - 탭을 바꿔도 패널 960×540 그대로, 뒤 화면 블러, 키 안내 줄 = HintText (옛 PopupTone P3)
/// - 효과음: 열기 0 · Tab 1 · 지금 탭 다시 클릭 0 · 다른 탭 마우스 올림 + 클릭 1 · 누름 + 클릭 1 (선택 소리 하나, 탭 전환 소리 없음) · ↑↓는 탭 안 항목만 돎(끝에서 반대쪽) · 탭 줄 · 닫기 ←→ 0 · ↓ 항목 1 · 효과음 슬라이더 값 1 (바뀐 음량으로 재생) · ◀ 1 · 0에서 ◀ 0 ·
///   슬라이더 1초 끌기 = 0.08초 간격 이하로 안 남 · 오프셋 ▶ 1 · 끝값 ▶ 0 · 드롭다운 열기 클릭 1 · 목록 안 ↓ 1 · 같은 값 0 · 다른 값 1 · ESC 닫기 1 (옛 PopupSound S1)
/// - 오프셋 측정 "준비 중": 꺼짐 · 라벨 · 꺼진 버튼 색 · 넘침 없음 · 올림 · 클릭 · Enter 반응 없음 · ↑↓ · 탭 전환 · 다시 열기에서 선택이 가지 않음
///   (옛 MeasureOffsetComingSoon MO1. 기능이 켜져 있으면 이 단계만 건너뜀)
/// - 크레딧: 게임 탭 ↓ 순서 · 줄이 패널 안 · Enter 열기(맨 위, 닫기 선택, 클릭 1) · 배치 880×660 · 넘침 없음 · 넥슨 안내 · 곡 이름 줄 ·
///   열린 동안 Tab 막힘 · ESC · 닫기 버튼 · Enter로 크레딧만 닫힘 (옛 Credits CR1)
/// 음량 · 오프셋 · 화면은 단계가 끝나면 메모리에서 처음 값으로 되돌린다. PlayerData.json은 [PlayerDataGuard]가 되돌린다.
/// </summary>
[PlayerDataGuard]
public class TitlePlayTests
{
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;
    private const float Tolerance = 1.5f / 255f;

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
        // 실제 키 입력이 창 포커스와 상관없이 들어가므로, Game 뷰 위 실제 마우스 포인터가 팝업 버튼을 올림 선택하지 않게 테스트 동안 마우스를 끈다
        if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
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
    }

    // ═════ 1. 타이틀 메뉴 ═════

    /// <summary>1단계 시간: K5 3.3 + K7 2.9 + U1 4.7 + U2 3.9초</summary>
    [UnityTest]
    public IEnumerator Title_Menu_KeysHighlightButtonSound()
    {
        yield return LoadAndWait(GameConstants.Scenes.Title);
        sound = GameManager.Sound;
        yield return MenuKeysAndHighlight();

        yield return LoadAndWait(GameConstants.Scenes.Title);
        yield return MenuButtonSound();

        yield return LoadAndWait(GameConstants.Scenes.Title);
        yield return MenuMouse();
    }

    /// <summary>옛 KeyControl K5 · K7: 키 안내, ESC 종료 확인, 선택 강조</summary>
    private IEnumerator MenuKeysAndHighlight()
    {
        const string S = "[1 키 · 강조] ";
        Canvas_Title title = Object.FindFirstObjectByType<Canvas_Title>();
        CollectionAssert.AreEqual(new[] { "↑↓ 이동", "Enter 선택", "ESC 종료" }, title.KeyGuide.Describe(), S + "키 안내");
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "팝업 없음");
        Assert.AreEqual(4, title.MenuHighlights.Count, S + "메뉴 강조 4개");

        yield return PlayTestUtil.WaitUntil(() => EventSystem.current.currentSelectedGameObject != null, 2f, S + "처음 선택이 정해진다");
        AssertOnlyHighlighted(title, "Btn_Play", S + "들어오면 Btn_Play만 강조");

        yield return Tap(Key.DownArrow);
        yield return null;
        AssertOnlyHighlighted(title, "Btn_Editor", S + "↓ → Btn_Editor만 강조, Btn_Play는 글자만");

        yield return Tap(Key.Escape);
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Confirm, S + "ESC → 종료 확인 팝업");
        yield return Tap(Key.Escape);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "팝업이 열려 있으면 ESC는 팝업 취소 (닫힘)");
        Assert.AreEqual(GameConstants.Scenes.Title, SceneManager.GetActiveScene().name, S + "게임은 끝나지 않는다");
        yield return null;
        AssertOnlyHighlighted(title, "Btn_Editor", S + "팝업을 닫으면 원래 버튼(Btn_Editor) 강조로 돌아옴");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
    }

    private static void AssertOnlyHighlighted(Canvas_Title title, string buttonName, string message)
    {
        foreach (UISelectHighlight highlight in title.MenuHighlights)
            Assert.AreEqual(highlight.name == buttonName, highlight.IsHighlighted, $"{message} ({highlight.name})");
    }

    /// <summary>옛 UIButtonSound U1: 메뉴 버튼 이동 · 클릭 소리</summary>
    private IEnumerator MenuButtonSound()
    {
        const string S = "[2 버튼 효과음] ";
        EventSystem es = EventSystem.current;
        Button play = FindTitleButton("Btn_Play"), editor = FindTitleButton("Btn_Editor"), settings = FindTitleButton("Btn_Settings"), quit = FindTitleButton("Btn_Quit");
        foreach (Button b in new[] { play, editor, settings, quit })
            Assert.IsNotNull(b.GetComponent<UIButtonSound>(), $"{S}{b.name}에 UIButtonSound");
        Assert.IsNotNull(sound.UiMoveClip, S + "이동 소리 로드");
        Assert.IsNotNull(sound.UiClickClip, S + "클릭 소리 로드");
        Assert.AreEqual(0f, sound.MaxSfxSpatialBlend, S + "효과음 2D");

        int moveStart = sound.UiMovePlayCount, clickStart = sound.UiClickPlayCount;
        Assert.AreEqual(play.gameObject, es.currentSelectedGameObject, S + "첫 선택 Btn_Play");

        // ↓ 3번 → 3회
        for (int i = 0; i < 3; i++)
        {
            Move(es, MoveDirection.Down);
            yield return WaitRealtime(Gap);
        }
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, S + "↓3 → Btn_Quit");
        Assert.AreEqual(moveStart + 3, sound.UiMovePlayCount, S + "↓ 3번 = 이동 3회");

        // 코드 선택 0회. 타이틀 메뉴는 위아래가 이어져(Btn_Play ↑ = Btn_Quit) 맨 위 ↑도 선택이 바뀌어 1회,
        // 갈 곳이 없는 ←(선택 안 바뀜)은 0회
        es.SetSelectedGameObject(play.gameObject);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(moveStart + 3, sound.UiMovePlayCount, S + "코드 선택 = 0회");
        Move(es, MoveDirection.Left);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(play.gameObject, es.currentSelectedGameObject, S + "← 갈 곳 없음");
        Assert.AreEqual(moveStart + 3, sound.UiMovePlayCount, S + "선택이 안 바뀌면 0회");
        Move(es, MoveDirection.Up);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, S + "맨 위 ↑ → 맨 아래로 이어짐");
        Assert.AreEqual(moveStart + 4, sound.UiMovePlayCount, S + "이어진 이동 = 1회");

        // 마우스 올림 (UISelectOnHover): 선택 · 강조 이동 + 이동 1회, 같은 버튼 다시 올림 = 0회
        foreach (Button b in new[] { play, editor, settings, quit })
            Assert.IsNotNull(b.GetComponent<UISelectOnHover>(), $"{S}{b.name}에 UISelectOnHover");
        Hover(es, editor.gameObject);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(editor.gameObject, es.currentSelectedGameObject, S + "마우스 올림 = 선택");
        Assert.IsTrue(editor.GetComponent<UISelectHighlight>().IsHighlighted, S + "올린 버튼 강조");
        Assert.IsFalse(quit.GetComponent<UISelectHighlight>().IsHighlighted, S + "앞 선택(Btn_Quit) 강조 꺼짐");
        Assert.AreEqual(moveStart + 5, sound.UiMovePlayCount, S + "마우스 올림 = 이동 1회");
        Hover(es, editor.gameObject);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(moveStart + 5, sound.UiMovePlayCount, S + "같은 버튼 다시 올림 = 이동 0회");

        // 같은 프레임 두 번 → 1회
        int before = sound.UiMovePlayCount;
        sound.PlayUiMove();
        sound.PlayUiMove();
        Assert.AreEqual(before + 1, sound.UiMovePlayCount, S + "최소 간격 안 두 번째는 무시");
        yield return WaitRealtime(Gap);
        int moveBase = sound.UiMovePlayCount;

        // 설정 창: Enter = 클릭 1회 · 이동 0회, 닫으면 선택 복원 = 0회
        es.SetSelectedGameObject(settings.gameObject);
        yield return null;
        ExecuteEvents.Execute(settings.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Settings, S + "설정 창 열림");
        Assert.AreEqual(clickStart + 1, sound.UiClickPlayCount, S + "Enter = 클릭 1회");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "설정 창 닫힘");
        Assert.AreEqual(settings.gameObject, es.currentSelectedGameObject, S + "선택 복원");
        Assert.AreEqual(moveBase, sound.UiMovePlayCount, S + "설정 창 열고 닫기 = 이동 0회");

        // 나가기 확인 팝업 동안 뒤 버튼: 이동 · 클릭 0회
        quit.onClick.Invoke();
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Confirm, S + "나가기 확인 팝업");
        int clickInPopup = sound.UiClickPlayCount;
        Assert.AreEqual(clickStart + 2, clickInPopup, S + "Btn_Quit 클릭 1회");
        yield return WaitRealtime(Gap);
        UIButtonSound playSound = play.GetComponent<UIButtonSound>();
        playSound.OnSelect(new PointerEventData(es));
        playSound.OnSelect(new AxisEventData(es));
        yield return WaitRealtime(Gap);
        quit.onClick.Invoke();
        yield return null;
        Assert.AreEqual(moveBase, sound.UiMovePlayCount, S + "팝업 동안 뒤 버튼 이동 0회");
        Assert.AreEqual(clickInPopup, sound.UiClickPlayCount, S + "팝업 동안 뒤 버튼 클릭 0회");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "확인 팝업 닫힘");
        Assert.AreEqual(moveBase, sound.UiMovePlayCount, S + "확인 팝업 닫힘 선택 복원 = 이동 0회");

        Debug.Log($"[TitlePlayTests] 버튼 효과음: 이동 {sound.UiMovePlayCount - moveStart}회, 클릭 {sound.UiClickPlayCount - clickStart}회 " +
                  $"(이동 {sound.UiMoveClip.length:0.###}s · 클릭 {sound.UiClickClip.length:0.###}s)");
    }

    /// <summary>옛 UIButtonSound U2: 타이틀 메뉴 마우스 (올림 = 선택, 클릭 = 선택 + 실행)</summary>
    private IEnumerator MenuMouse()
    {
        const string S = "[3 메뉴 마우스] ";
        EventSystem es = EventSystem.current;
        Button play = FindTitleButton("Btn_Play"), editor = FindTitleButton("Btn_Editor"), settings = FindTitleButton("Btn_Settings"), quit = FindTitleButton("Btn_Quit");
        Button[] menu = { play, editor, settings, quit };
        int titleHover = 0;
        foreach (UISelectOnHover h in Object.FindObjectsByType<UISelectOnHover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (h.gameObject.scene.name == GameConstants.Scenes.Title) titleHover++;
        Assert.AreEqual(4, titleHover, S + "TitleScene에 UISelectOnHover 4 (메뉴 버튼, 전역 팝업 것은 빼고)");
        StringBuilder log = new StringBuilder("[TitlePlayTests] 타이틀 메뉴 마우스\n");

        string Highlighted()
        {
            string names = "";
            foreach (Button b in menu) if (b.GetComponent<UISelectHighlight>().IsHighlighted) names += (names.Length > 0 ? "," : "") + b.name;
            return names.Length > 0 ? names : "없음";
        }
        void Row(string what, Button expected, int move, int click)
        {
            string selected = es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "없음";
            log.Append($"{what}: 선택 {selected} · 강조 {Highlighted()} · 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}\n");
            Assert.AreEqual(expected.gameObject, es.currentSelectedGameObject, $"{S}{what}: 선택");
            Assert.AreEqual(expected.name, Highlighted(), $"{S}{what}: 강조는 선택 버튼 하나");
            Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{S}{what}: 이동 소리");
            Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{S}{what}: 클릭 소리");
        }

        // 입장 직후 (연출 끝)
        Mark();
        yield return WaitRealtime(Gap);
        Row("입장 직후", play, 0, 0);

        // Btn_Settings 위에 마우스 올림 (PointerEnter): 선택 · 강조 이동, 이동 1
        Mark();
        Hover(es, settings.gameObject);
        yield return WaitRealtime(Gap);
        Row("Btn_Settings 마우스 올림", settings, 1, 0);

        // 나갔다가 같은 버튼에 다시 올림: 선택 그대로, 소리 없음
        Mark();
        ExecuteEvents.Execute(settings.gameObject, new PointerEventData(es), ExecuteEvents.pointerExitHandler);
        yield return WaitRealtime(Gap);
        Hover(es, settings.gameObject);
        yield return WaitRealtime(Gap);
        Row("같은 버튼에 다시 올림", settings, 0, 0);

        // ↓ 키
        Mark();
        Move(es, MoveDirection.Down);
        yield return WaitRealtime(Gap);
        Row("↓ 키", quit, 1, 0);

        // 이미 선택된 Btn_Quit 마우스 클릭 (누름 → 뗌 → 클릭): 종료 확인 팝업, 클릭 1 · 이동 0
        Mark();
        PointerEventData press = new PointerEventData(es) { button = PointerEventData.InputButton.Left, eligibleForClick = true, pointerPress = quit.gameObject };
        ExecuteEvents.Execute(quit.gameObject, press, ExecuteEvents.pointerDownHandler);
        yield return null;
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, S + "누름: 선택 그대로");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, S + "누를 때 이동 소리 없음");
        ExecuteEvents.Execute(quit.gameObject, press, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(quit.gameObject, press, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Confirm, S + "종료 확인 팝업");
        // 팝업이 선택을 가져가므로 선택 · 강조는 팝업이 열린 순간 기준으로 본다
        log.Append($"Btn_Quit 클릭: 팝업 {GameManager.UI.TopPopup.name} · 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}\n");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, S + "Btn_Quit 클릭: 이동 소리");
        Assert.AreEqual(1, sound.UiClickPlayCount - click0, S + "Btn_Quit 클릭: 클릭 소리");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "종료 팝업 닫힘");
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, S + "팝업 닫힘 → Btn_Quit 선택 복원");
        Assert.AreEqual("Btn_Quit", Highlighted(), S + "강조도 Btn_Quit");
        log.Append($"종료 팝업 닫힘: 선택 {es.currentSelectedGameObject.name} · 강조 {Highlighted()}\n");

        // 다른 버튼(Btn_Settings) 마우스 클릭: 선택 + 설정 창, 클릭 1 · 이동 0
        Mark();
        press = new PointerEventData(es) { button = PointerEventData.InputButton.Left, eligibleForClick = true, pointerPress = settings.gameObject };
        ExecuteEvents.Execute(settings.gameObject, press, ExecuteEvents.pointerDownHandler);
        yield return null;
        Row("Btn_Settings 누름", settings, 0, 0);
        ExecuteEvents.Execute(settings.gameObject, press, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(settings.gameObject, press, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Settings, S + "설정 창");
        Assert.AreEqual(1, sound.UiClickPlayCount - click0, S + "Btn_Settings 클릭: 클릭 소리");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, S + "Btn_Settings 클릭: 이동 소리");
        log.Append($"Btn_Settings 클릭: 팝업 {GameManager.UI.TopPopup.name} · 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}\n");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "설정 창 닫힘");

        // Btn_Editor 마우스 클릭 (마지막 단계, 씬을 떠난다): 누르는 순간 선택 · 이동 0, 클릭 1 → 곡 선택 나만의 채보 탭
        Mark();
        press = new PointerEventData(es) { button = PointerEventData.InputButton.Left, eligibleForClick = true, pointerPress = editor.gameObject };
        ExecuteEvents.Execute(editor.gameObject, press, ExecuteEvents.pointerDownHandler);
        yield return null;
        Row("Btn_Editor 누름", editor, 0, 0);
        ExecuteEvents.Execute(editor.gameObject, press, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(editor.gameObject, press, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.AreEqual(1, sound.UiClickPlayCount - click0, S + "Btn_Editor 클릭: 클릭 소리");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, S + "Btn_Editor 클릭: 이동 소리");
        float deadline = Time.realtimeSinceStartup + 20f;
        while (SceneManager.GetActiveScene().name != GameConstants.Scenes.SongSelect || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "Btn_Editor → 곡 선택 이동");
            yield return null;
        }
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(ChartType.Custom, songSelect.CurrentTab, S + "Btn_Editor → 나만의 채보 탭");
        log.Append($"Btn_Editor 클릭: 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0} → {SceneManager.GetActiveScene().name} {songSelect.CurrentTab} 탭\n");

        Debug.Log(log.ToString());
    }

    // ═════ 2. 확인 팝업 ═════

    /// <summary>1단계 시간: C1 5.7 + P1 3.4초</summary>
    [UnityTest]
    public IEnumerator Title_ConfirmPopup_SoundAndTone()
    {
        yield return LoadAndWait(GameConstants.Scenes.Title);
        yield return WaitRealtime(0.2f);
        sound = GameManager.Sound;
        yield return ConfirmSound();
        yield return ConfirmTone();
    }

    /// <summary>옛 PopupSound C1: 확인 팝업 이동 · 클릭 소리</summary>
    private IEnumerator ConfirmSound()
    {
        const string S = "[1 확인 팝업 효과음] ";
        EventSystem es = EventSystem.current;
        GameObject titleSelected = es.currentSelectedGameObject;
        Popup_Confirm confirm = GameManager.UI.Get<Popup_Confirm>();

        Mark();
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, false), S + "종료 확인 열기");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(confirm.CancelButton.gameObject, es.currentSelectedGameObject, S + "첫 선택 = 취소");
        AssertSounds(0, 0, S + "확인 팝업 열기");

        Mark();
        Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
        Assert.AreEqual(confirm.ConfirmButton.gameObject, es.currentSelectedGameObject, S + "→ 확인");
        Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
        Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
        Assert.AreEqual(confirm.CancelButton.gameObject, es.currentSelectedGameObject, S + "← 취소");
        AssertSounds(2, 0, S + "→ 확인 · 끝에서 → · ← 취소");

        Mark();
        Hover(es, confirm.ConfirmButton.gameObject); yield return WaitRealtime(Gap);
        Hover(es, confirm.ConfirmButton.gameObject); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, S + "마우스 올림 (다른 버튼 1, 같은 버튼 0)");

        // 취소 Enter → 클릭 1, 닫힘 선택 복원 0
        es.SetSelectedGameObject(confirm.CancelButton.gameObject);
        yield return null;
        Mark();
        ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "취소 Enter → 닫힘");
        Assert.AreEqual(titleSelected, es.currentSelectedGameObject, S + "닫힘 뒤 타이틀 선택 복원");
        AssertSounds(0, 1, S + "취소 Enter");

        // ESC → 클릭 1
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, false), S + "다시 열기");
        yield return WaitRealtime(Gap);
        Mark();
        GameManager.UI.TopPopup.OnCancelRequested();
        GameManager.UI.TopPopup?.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertSounds(0, 1, S + "ESC 취소 (두 번 불러도 한 번)");

        // 위험 표시 확인 클릭 → 클릭 1, 콜백 1
        int confirmed = 0;
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.InGameExitMessage, GameConstants.Confirm.InGameExitLabel, () => confirmed++, null,
            GameConstants.Confirm.InGameExitIsDanger), S + "위험 확인 열기");
        yield return WaitRealtime(Gap);
        Assert.IsTrue(confirm.IsDanger, S + "위험 표시");
        Mark();
        ExecuteEvents.Execute(confirm.ConfirmButton.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(1, confirmed, S + "확인 콜백 1회");
        AssertSounds(0, 1, S + "위험 확인 클릭");

        // 다른 팝업(설정 창) 위의 확인 팝업: 확인 Enter → 클릭 1 (닫힌 뒤 아래 팝업이 맨 위가 되어도 소리가 난다)
        Assert.IsTrue(GameManager.UI.OpenSettings(), S + "설정 창 열기");
        yield return WaitRealtime(Gap);
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.OffsetRestart, GameConstants.Confirm.OffsetRestartLabel, () => confirmed++, null, false), S + "설정 창 위 확인 열기");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Mark();
        ExecuteEvents.Execute(confirm.ConfirmButton.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(2, confirmed, S + "설정 창 위 확인 콜백");
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Settings, S + "아래 설정 창이 맨 위");
        AssertSounds(0, 1, S + "설정 창 위 확인 팝업 확인");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "설정 창 닫힘");
    }

    /// <summary>옛 PopupTone P1: 확인 팝업 위험 빨강 / 아니면 하늘색, 처음 선택 취소, 3줄이면 패널이 늘어남</summary>
    private IEnumerator ConfirmTone()
    {
        const string S = "[2 확인 팝업 톤] ";
        UITheme theme = UITheme.Current;
        Popup_Confirm confirm = GameManager.UI.Get<Popup_Confirm>();

        // 위험 (인게임 나가기 문구, 2줄)
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.InGameExitMessage, GameConstants.Confirm.InGameExitLabel, null, null,
            GameConstants.Confirm.InGameExitIsDanger), S + "위험 확인 열기");
        yield return null;
        Assert.IsTrue(confirm.IsDanger, S + "위험 표시");
        AssertColor(theme.danger, confirm.ConfirmButton.targetGraphic.color, S + "확인 버튼 빨강");
        AssertColor(theme.danger, confirm.IconText.color, S + "\"!\" 빨강");
        AssertColor(UITheme.WithAlpha(theme.danger, theme.dangerSelectedAlpha), confirm.IconImage.color, S + "\"!\" 원 빨강 16%");
        AssertColor(theme.popupButton, confirm.CancelButton.targetGraphic.color, S + "취소 = 기본 버튼");
        Assert.AreEqual(confirm.CancelButton.gameObject, EventSystem.current.currentSelectedGameObject, S + "처음 선택은 취소");
        UIPopupSelect cancelSelect = confirm.CancelButton.GetComponent<UIPopupSelect>();
        UIPopupSelect confirmSelect = confirm.ConfirmButton.GetComponent<UIPopupSelect>();
        Assert.IsTrue(cancelSelect.RingOuter.gameObject.activeSelf, S + "취소 버튼 링");
        AssertColor(theme.accent, cancelSelect.RingOuter.color, S + "취소 버튼 링은 하늘색");
        EventSystem.current.SetSelectedGameObject(confirm.ConfirmButton.gameObject);
        yield return null;
        Assert.IsTrue(confirmSelect.RingOuter.gameObject.activeSelf, S + "확인 버튼 링");
        AssertColor(theme.danger, confirmSelect.RingOuter.color, S + "위험 확인 버튼 링 빨강");
        Assert.IsFalse(cancelSelect.RingOuter.gameObject.activeSelf, S + "취소 버튼 링 꺼짐");
        float twoLineHeight = confirm.Panel.rect.height;
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);

        // 위험 아님 (오프셋 재시작 문구, 3줄)
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.OffsetRestart, GameConstants.Confirm.OffsetRestartLabel, null, null,
            GameConstants.Confirm.OffsetRestartIsDanger), S + "오프셋 재시작 확인 열기");
        yield return null;
        Assert.IsFalse(confirm.IsDanger, S + "위험 아님");
        AssertColor(theme.accent, confirm.ConfirmButton.targetGraphic.color, S + "확인 버튼 하늘색");
        AssertColor(theme.accent, confirm.IconText.color, S + "\"!\" 하늘색");
        Assert.AreEqual(confirm.CancelButton.gameObject, EventSystem.current.currentSelectedGameObject, S + "처음 선택은 취소 (위험 아님)");
        EventSystem.current.SetSelectedGameObject(confirm.ConfirmButton.gameObject);
        yield return null;
        AssertColor(theme.accent, confirmSelect.RingOuter.color, S + "확인 버튼 링 하늘색");
        Assert.AreEqual(3, confirm.MessageText.textInfo.lineCount, S + "오프셋 재시작 문구 3줄");
        Assert.IsFalse(confirm.MessageText.isTextOverflowing, S + "문구 넘침 없음");
        Assert.Greater(confirm.Panel.rect.height, twoLineHeight, S + "줄 수에 맞춰 패널이 늘어난다");
        Assert.IsFalse(confirm.SubMessageText.gameObject.activeSelf, S + "보조 문구가 없으면 숨김");
        Debug.Log($"[TitlePlayTests] 확인 팝업 높이: 2줄 {twoLineHeight:0} / 3줄 {confirm.Panel.rect.height:0}, 캡처+블러 {confirm.Backdrop.LastCaptureMilliseconds:0.###}ms");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return null;
    }

    // ═════ 3. 설정 창 ═════

    /// <summary>1단계 시간: P3 3.1 + S1 7.0 + MO1 4.1 + CR1 5.5초</summary>
    [UnityTest]
    public IEnumerator Title_Settings_ToneSoundMeasureOffsetCredits()
    {
        yield return LoadAndWait(GameConstants.Scenes.Title);
        yield return WaitRealtime(0.2f);
        sound = GameManager.Sound;
        yield return SettingsTone();
        yield return SettingsSound();
        if (Popup_Settings.IsMeasureOffsetAvailable) Debug.Log("[TitlePlayTests] 오프셋 측정 기능이 켜져 있어 \"준비 중\" 단계는 확인하지 않는다");
        else yield return MeasureOffsetComingSoon();
        yield return CreditsPopup();
    }

    /// <summary>옛 PopupTone P3: 탭을 바꿔도 패널 크기 · 위치 그대로, 블러, 키 안내 줄</summary>
    private IEnumerator SettingsTone()
    {
        const string S = "[1 설정 창 톤] ";
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        int captures = settings.Backdrop.CaptureCount;
        Assert.IsTrue(GameManager.UI.OpenSettings(), S + "설정 창 열기");
        yield return WaitCapture(settings.Backdrop, captures + 1, S);
        Assert.IsTrue(settings.Backdrop.HasBlurTexture, S + "뒤 화면 블러");
        Assert.AreEqual(GameConstants.Settings.HintText, string.Join(" · ", settings.KeyGuide.Describe()), S + "키 안내 줄 = HintText");
        // 여는 연출(크기 0.9 → 1.0)이 끝난 뒤에 잰다
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);

        Vector3[] first = new Vector3[4];
        settings.Panel.GetWorldCorners(first);

        // 키 안내 줄(Enter 선택 포함 5개)의 글자 · 키 칩이 패널 안에 들어가고 넘치지 않음
        foreach (RectTransform rect in settings.KeyGuide.GetComponentsInChildren<RectTransform>())
        {
            Vector3[] c = new Vector3[4];
            rect.GetWorldCorners(c);
            Assert.IsTrue(c[0].x >= first[0].x - 0.5f && c[2].x <= first[2].x + 0.5f, S + "키 안내 " + rect.name + " 패널 안 (가로)");
            Assert.IsTrue(c[0].y >= first[0].y - 0.5f && c[2].y <= first[2].y + 0.5f, S + "키 안내 " + rect.name + " 패널 안 (세로)");
        }
        foreach (TMP_Text text in settings.KeyGuide.GetComponentsInChildren<TMP_Text>())
            Assert.IsFalse(text.isTextOverflowing, S + "키 안내 " + text.name + " 글자 넘침 없음 (" + text.text + ")");

        for (int i = 0; i < 3; i++)
        {
            settings.ShowNextTab();
            yield return null;
            Assert.AreEqual(GameConstants.Settings.Width, settings.Panel.rect.width, 0.01f, $"{S}탭 {settings.CurrentTab} 폭");
            Assert.AreEqual(GameConstants.Settings.Height, settings.Panel.rect.height, 0.01f, $"{S}탭 {settings.CurrentTab} 높이");
            Vector3[] corners = new Vector3[4];
            settings.Panel.GetWorldCorners(corners);
            Assert.AreEqual(first[0], corners[0], $"{S}탭 {settings.CurrentTab} 위치 그대로");
        }

        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "닫힘");
    }

    /// <summary>옛 PopupSound S1: 설정 창 이동 · 클릭 소리. 음량 · 오프셋은 끝나면 메모리에서 되돌린다</summary>
    private IEnumerator SettingsSound()
    {
        const string S = "[2 설정 창 효과음] ";
        EventSystem es = EventSystem.current;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        float savedMaster = sound.MasterVolume, savedMusic = sound.MusicVolume, savedSfx = sound.SfxVolume;
        int savedOffset = GameManager.Settings.OffsetMs;

        try
        {
            // 열기: 저장값 채우기 · 첫 선택 소리 없음
            Mark();
            Assert.IsTrue(GameManager.UI.OpenSettings(), S + "설정 창 열기");
            yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
            AssertSounds(0, 0, S + "설정 창 열기");

            // 사운드 탭으로 (Tab 키 = ShowNextTab, 한 번에 1)
            for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Sound; i++)
            {
                Mark();
                settings.ShowNextTab(); yield return WaitRealtime(Gap);
                AssertSounds(1, 0, S + "Tab 키 탭 전환");
            }
            Assert.AreEqual(SettingsTab.Sound, settings.CurrentTab, S + "사운드 탭");
            Mark();
            Get<Button>(settings, "soundTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(0, 0, S + "지금 탭 다시 클릭");
            // 다른 탭을 마우스로: 올림(선택 → 이동 1) → 누름 · 클릭(탭 전환, 소리 더 없음) = 한 동작 한 소리
            Mark();
            Hover(es, Get<Button>(settings, "gameTabButton").gameObject); yield return WaitRealtime(Gap);
            MouseClick(es, Get<Button>(settings, "gameTabButton").gameObject); yield return WaitRealtime(Gap);
            Assert.AreEqual(SettingsTab.Game, settings.CurrentTab, S + "다른 탭 올림 + 클릭 → 게임 탭");
            AssertSounds(1, 0, S + "다른 탭 올림 + 클릭");
            // 올리지 않고 바로 누름 · 클릭 (누르는 순간 선택 → 이동 1, 클릭은 소리 없음)
            Mark();
            MouseClick(es, Get<Button>(settings, "screenTabButton").gameObject); yield return WaitRealtime(Gap);
            Assert.AreEqual(SettingsTab.Screen, settings.CurrentTab, S + "누름 + 클릭 → 화면 탭");
            AssertSounds(1, 0, S + "다른 탭 누름 + 클릭");
            Get<Button>(settings, "soundTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);

            // 키 이동 (12/4): ↑↓는 지금 탭 안 항목만 돈다 (끝에서 반대쪽 끝으로), 탭 버튼 · 닫기로 가지 않음. ←→는 탭 줄 · 닫기에서 아무 일 없음.
            // 탭 전환은 Tab 키 · 클릭, 열 때 · 탭 전환 뒤 선택은 첫 항목
            const string LR = "[2 설정 창 키 이동] ";
            Button soundTab = Get<Button>(settings, "soundTabButton"), gameTab = Get<Button>(settings, "gameTabButton");
            Button screenTab = Get<Button>(settings, "screenTabButton"), close = Get<Button>(settings, "closeButton");
            StringBuilder lrLog = new StringBuilder("[TitlePlayTests] 설정 창 키 이동\n| 위치 | 키 | 선택 · 탭 | 소리 이동 · 클릭 |\n|---|---|---|---|\n");
            void LrRow(string where, string key, Selectable expected, SettingsTab tab, int move, string what)
            {
                string selected = es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "없음";
                lrLog.Append($"| {where} | {key} | {selected} · {settings.CurrentTab} | {sound.UiMovePlayCount - move0} · {sound.UiClickPlayCount - click0} |\n");
                Assert.AreEqual(expected.gameObject, es.currentSelectedGameObject, $"{LR}{what}: 선택");
                Assert.AreEqual(tab, settings.CurrentTab, $"{LR}{what}: 탭");
                Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{LR}{what}: 이동 소리");
                Assert.AreEqual(0, sound.UiClickPlayCount - click0, $"{LR}{what}: 클릭 소리");
            }
            foreach (Button b in new[] { soundTab, gameTab, screenTab, close })
            {
                Assert.IsNull(b.navigation.selectOnLeft, $"{LR}{b.name} ← 연결 없음");
                Assert.IsNull(b.navigation.selectOnRight, $"{LR}{b.name} → 연결 없음");
            }
            List<Selectable> soundItems = settings.GetTabItems(SettingsTab.Sound);
            Selectable firstSound = soundItems[0], lastSound = soundItems[soundItems.Count - 1];
            Assert.AreEqual(firstSound.gameObject, es.currentSelectedGameObject, LR + "탭 클릭 뒤 선택 = 첫 항목(메인 음량)");

            // ↓를 항목 수의 두 배만큼: 항목만 돌고 탭 버튼 · 닫기는 한 번도 선택되지 않음
            Mark();
            for (int i = 0; i < soundItems.Count * 2; i++)
            {
                Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
                GameObject now = es.currentSelectedGameObject;
                Assert.AreEqual(soundItems[(i + 1) % soundItems.Count].gameObject, now, $"{LR}↓ {i + 1}번: 다음 항목");
                foreach (Button b in new[] { soundTab, gameTab, screenTab, close })
                    Assert.AreNotEqual(b.gameObject, now, $"{LR}↓ {i + 1}번: {b.name}로 가지 않음");
            }
            LrRow("사운드 탭 항목", $"↓ ×{soundItems.Count * 2}", firstSound, SettingsTab.Sound, soundItems.Count * 2, "↓ 한 바퀴 두 번");
            Mark();
            Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
            LrRow("첫 항목(메인 음량)", "↑", lastSound, SettingsTab.Sound, 1, "첫 항목 ↑ = 마지막 항목");
            Mark();
            Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
            LrRow("마지막 항목(효과음 음량)", "↓", firstSound, SettingsTab.Sound, 1, "마지막 항목 ↓ = 첫 항목");

            // 마우스로 탭 버튼 · 닫기를 선택한 뒤: ←→ 아무 일 없음, ↓ 첫 항목 · ↑ 마지막 항목
            Hover(es, gameTab.gameObject); yield return WaitRealtime(Gap);
            Mark();
            Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
            Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
            LrRow("게임 탭 버튼 (마우스 올림)", "← · →", gameTab, SettingsTab.Sound, 0, "탭 버튼 ← · →");
            Mark();
            Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
            LrRow("게임 탭 버튼 (마우스 올림)", "↓", firstSound, SettingsTab.Sound, 1, "탭 버튼 ↓ = 첫 항목");
            Hover(es, close.gameObject); yield return WaitRealtime(Gap);
            Mark();
            Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
            Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
            LrRow("닫기 버튼 (마우스 올림)", "← · →", close, SettingsTab.Sound, 0, "닫기 ← · →");
            Mark();
            Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
            LrRow("닫기 버튼 (마우스 올림)", "↑", lastSound, SettingsTab.Sound, 1, "닫기 ↑ = 마지막 항목");

            // Tab 키 · 마우스 클릭 탭 전환: 첫 항목 선택, 소리 한 번
            Mark();
            settings.ShowNextTab(); yield return WaitRealtime(Gap);
            LrRow("효과음 음량", "Tab", settings.GetTabItems(SettingsTab.Game)[0], SettingsTab.Game, 1, "Tab 키");

            // 첫 항목이 아닌 항목을 고른 채 Tab으로 한 바퀴 돌아오면 선택 표시는 첫 항목 하나만 (숨긴 항목에 표시가 남지 않음)
            const string RS = "[2 탭 한 바퀴 뒤 선택 표시] ";
            Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
            List<Selectable> gameItems = settings.GetTabItems(SettingsTab.Game);
            Assert.AreEqual(gameItems[gameItems.Count - 1].gameObject, es.currentSelectedGameObject, RS + "↑ = 게임 탭 마지막 항목");
            for (int i = 0; i < 3; i++) { settings.ShowNextTab(); yield return WaitRealtime(Gap); }
            Assert.AreEqual(SettingsTab.Game, settings.CurrentTab, RS + "Tab 세 번이면 게임 탭");
            for (int i = 0; i < gameItems.Count; i++)
            {
                UIPopupSelect select = gameItems[i].GetComponent<UIPopupSelect>();
                Assert.IsNotNull(select, RS + gameItems[i].name + "에 UIPopupSelect");
                Assert.AreEqual(i == 0, select.IsHighlighted, RS + gameItems[i].name + (i == 0 ? " 선택 표시 켜짐" : " 선택 표시 꺼짐"));
            }

            Mark();
            Hover(es, screenTab.gameObject); yield return WaitRealtime(Gap);
            MouseClick(es, screenTab.gameObject); yield return WaitRealtime(Gap);
            LrRow("화면 탭 버튼 올림 + 클릭", "(마우스)", settings.GetTabItems(SettingsTab.Screen)[0], SettingsTab.Screen, 1, "화면 탭 올림 + 클릭");
            soundTab.onClick.Invoke(); yield return WaitRealtime(Gap);

            // ↓ 항목 이동 (메인 음량 → 음악 음량)
            Mark();
            Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
            Assert.AreEqual(settings.MusicVolumeSlider.gameObject, es.currentSelectedGameObject, S + "↓ → 음악 음량");
            AssertSounds(1, 0, S + "↓ 항목 1번");

            // 음량 슬라이더 ←→: 값만 바뀌고 선택 그대로, 슬라이더 소리
            Slider music = settings.MusicVolumeSlider;
            float musicBefore = music.value;
            Mark();
            Move(es, musicBefore > music.minValue ? MoveDirection.Left : MoveDirection.Right); yield return WaitRealtime(0.1f);
            Assert.AreNotEqual(musicBefore, music.value, LR + "음악 음량 ←→: 값 바뀜");
            Move(es, musicBefore > music.minValue ? MoveDirection.Right : MoveDirection.Left); yield return WaitRealtime(0.1f);
            Assert.AreEqual(musicBefore, music.value, LR + "음악 음량 ←→: 원래 값");
            LrRow("음악 음량 슬라이더", "← · →", music, SettingsTab.Sound, 2, "음악 음량 ←→");

            // 효과음 음량: 값 50 → ◀ 45 → ◀ 40, 소리는 바뀐 음량으로
            Slider sfx = settings.SfxVolumeSlider;
            sfx.value = 60; yield return WaitRealtime(0.1f);
            Mark();
            sfx.value = 50; yield return WaitRealtime(0.1f);
            Assert.AreEqual(sound.MasterVolume * 0.5f, sound.SfxSourceVolume, 1e-4f, S + "효과음 50 적용 뒤 재생");
            Get<Button>(settings, "sfxVolumeDownButton").onClick.Invoke(); yield return WaitRealtime(0.1f);
            Assert.AreEqual(sound.MasterVolume * 0.45f, sound.SfxSourceVolume, 1e-4f, S + "효과음 45");
            Get<Button>(settings, "sfxVolumeDownButton").onClick.Invoke(); yield return WaitRealtime(0.1f);
            Assert.AreEqual(sound.MasterVolume * 0.40f, sound.SfxSourceVolume, 1e-4f, S + "효과음 40");
            AssertSounds(3, 0, S + "효과음 50 · ◀ · ◀");
            sfx.value = 0; yield return WaitRealtime(0.1f);
            Mark();
            Get<Button>(settings, "sfxVolumeDownButton").onClick.Invoke(); yield return WaitRealtime(0.1f);
            AssertSounds(0, 0, S + "효과음 0에서 ◀ (안 바뀜)");
            sfx.value = 0; yield return WaitRealtime(0.1f);
            AssertSounds(0, 0, S + "같은 값 다시 넣기");

            // 슬라이더 1초 끌기 (매 프레임 값 바꿈): 0.08초 간격보다 잦지 않게
            Slider master = settings.MasterVolumeSlider;
            Mark();
            float start = Time.realtimeSinceStartup;
            int frames = 0;
            while (Time.realtimeSinceStartup - start < 1f)
            {
                master.value = 50 + (frames % 40);
                frames++;
                yield return null;
            }
            int dragSounds = sound.UiMovePlayCount - move0;
            Debug.Log($"[TitlePlayTests] 슬라이더 1초 끌기: 값 변경 {frames}번, 이동 소리 {dragSounds}회");
            Assert.LessOrEqual(dragSounds, Mathf.FloorToInt(1f / GameConstants.Sound.UiSliderSfxMinInterval) + 1, S + "0.08초 간격 이하로 나지 않는다");
            Assert.GreaterOrEqual(dragSounds, 5, S + "끄는 동안 소리가 난다");

            // 게임 탭: 오프셋 ▶ 1, 끝값 ▶ 0
            Get<Button>(settings, "gameTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            GameManager.Settings.OffsetMs = 0;
            Mark();
            Get<Button>(settings, "offsetUpButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(1, 0, S + "오프셋 ▶");
            GameManager.Settings.OffsetMs = GameConstants.Settings.MaxOffsetMs;
            Mark();
            Get<Button>(settings, "offsetUpButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(0, 0, S + "오프셋 끝값 ▶");
            Mark();
            Get<Button>(settings, "measureOffsetButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(0, 1, S + "오프셋 측정 버튼");
            // 측정 기능이 켜져 있으면 측정 팝업이 열린다. 다음 단계가 설정 창에서 이어지도록 바로 닫는다
            if (Popup_Settings.IsMeasureOffsetAvailable)
            {
                Popup_OffsetMeasure measurePopup = GameManager.UI.Get<Popup_OffsetMeasure>();
                Assert.IsTrue(measurePopup.IsOpen, S + "오프셋 측정 팝업 열림");
                measurePopup.Close();
                yield return WaitRealtime(Gap);
                Assert.AreEqual(settings, GameManager.UI.TopPopup, S + "측정 팝업 닫은 뒤 설정 창");
            }

            // 판정 오프셋 줄 ←→: 값만 바뀌고 선택 그대로 (UINavigateStepper)
            Selectable offsetRow = Get<Selectable>(settings, "offsetRow");
            GameManager.Settings.OffsetMs = 0;
            es.SetSelectedGameObject(offsetRow.gameObject);
            yield return WaitRealtime(Gap);
            Mark();
            Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
            Assert.Greater(GameManager.Settings.OffsetMs, 0, LR + "오프셋 →: 값 늘어남");
            Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
            Assert.AreEqual(0, GameManager.Settings.OffsetMs, LR + "오프셋 ←: 원래 값");
            LrRow("판정 오프셋 줄", "← · →", offsetRow, SettingsTab.Game, 2, "오프셋 ←→");
            Debug.Log(lrLog.ToString());

            // 화면 탭: 드롭다운 열기 클릭 1 · 목록 안 ↓ 1 · 같은 값 0 · 다른 값 1
            Get<Button>(settings, "screenTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            TMP_Dropdown mode = settings.WindowModeDropdown;
            int modeValue = mode.value;
            Mark();
            ExecuteEvents.Execute(mode.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
            yield return WaitRealtime(0.3f);
            Assert.IsTrue(mode.IsExpanded, S + "목록 열림");
            AssertSounds(0, 1, S + "드롭다운 열기");
            Mark();
            GameObject before = es.currentSelectedGameObject;
            Move(es, modeValue == 0 ? MoveDirection.Down : MoveDirection.Up); yield return WaitRealtime(Gap);
            Assert.AreNotEqual(before, es.currentSelectedGameObject, S + "목록 안 이동");
            AssertSounds(1, 0, S + "목록 안 이동");
            mode.Hide();
            yield return WaitRealtime(0.3f);
            Mark();
            mode.value = modeValue; yield return WaitRealtime(Gap);
            AssertSounds(0, 0, S + "같은 값");
            mode.value = modeValue == 0 ? 1 : 0; yield return WaitRealtime(Gap);
            AssertSounds(0, 1, S + "다른 값 고르기");
            mode.value = modeValue; yield return WaitRealtime(Gap);

            // ESC 닫기: 클릭 1, 선택 복원 0. 바로 앞 값 되돌리기의 클릭 소리와 UI 효과음 최소 간격(UiSfxMinInterval)을 띄운다
            yield return WaitRealtime(GameConstants.Sound.UiSfxMinInterval + 0.02f);
            Mark();
            GameManager.UI.TopPopup.OnCancelRequested();
            yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
            Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "ESC 닫힘");
            AssertSounds(0, 1, S + "ESC 닫기");
        }
        finally
        {
            // 다음 단계가 바뀐 음량 · 오프셋을 받지 않게 메모리 값만 되돌린다 (파일은 PlayerDataGuard가 되돌린다)
            if (SoundManager.HasInstance)
            {
                sound.MasterVolume = savedMaster;
                sound.MusicVolume = savedMusic;
                sound.SfxVolume = savedSfx;
            }
            if (GameManager.IsInitialized) GameManager.Settings.OffsetMs = savedOffset;
        }
    }

    /// <summary>옛 MeasureOffsetComingSoon MO1: 오프셋 측정 버튼 "준비 중" (꺼짐 · 회색 · 반응 없음)</summary>
    private IEnumerator MeasureOffsetComingSoon()
    {
        const string S = "[3 오프셋 측정 준비 중] ";
        EventSystem es = EventSystem.current;
        UITheme theme = UITheme.Current;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        Button measure = settings.MeasureOffsetButton;
        StringBuilder log = new StringBuilder("[TitlePlayTests] 오프셋 측정 준비 중\n| 항목 | 결과 |\n|---|---|\n");

        Assert.IsTrue(GameManager.UI.OpenSettings(), S + "설정 창 열기");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Game; i++) { settings.ShowNextTab(); yield return null; }
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab, S + "게임 탭");
        yield return null;

        // 꺼짐 · 라벨 · 색
        Assert.IsFalse(measure.interactable, S + "버튼 꺼짐");
        Assert.AreEqual(GameConstants.Settings.MeasureOffsetComingSoonLabel, settings.MeasureOffsetText.text, S + "라벨 = 준비 중");
        UIThemePaint.GetPopupButtonColors(theme, PopupButtonStyle.Disabled, out Color fill, out _, out Color label);
        Assert.AreEqual(theme.popupButtonDisabled, fill, S + "Disabled 스타일 바탕 = UITheme.popupButtonDisabled");
        Assert.AreEqual(theme.popupButtonDisabledText, label, S + "Disabled 스타일 글자 = UITheme.popupButtonDisabledText");
        Assert.AreEqual(fill, measure.image.color, S + "버튼 바탕 = 꺼진 회색");
        Assert.AreEqual(label, settings.MeasureOffsetText.color, S + "라벨 = 흐린 회색");
        Color tint = measure.image.canvasRenderer.GetColor();
        Assert.AreEqual(Color.white, tint, S + "Button 틴트가 회색을 바꾸지 않음 (disabledColor 흰색)");
        settings.MeasureOffsetText.ForceMeshUpdate();
        Assert.IsFalse(settings.MeasureOffsetText.isTextOverflowing, S + "\"준비 중\" 넘침 없음");
        log.Append($"| interactable | {measure.interactable} |\n| 라벨 | \"{settings.MeasureOffsetText.text}\" |\n");
        log.Append($"| 바탕 · 라벨 색 | {Hex(measure.image.color)} · {Hex(settings.MeasureOffsetText.color)} (UITheme {Hex(theme.popupButtonDisabled)} · {Hex(theme.popupButtonDisabledText)}), 틴트 {Hex(tint)} |\n");
        log.Append($"| isTextOverflowing | {settings.MeasureOffsetText.isTextOverflowing} |\n");

        // ↓ 순서: 판정 오프셋(탭 전환 뒤 첫 선택) → 크레딧 → 판정 오프셋 (꺼진 버튼을 지나지 않고 탭 안에서만 돈다)
        GameObject firstItem = es.currentSelectedGameObject;
        Assert.AreEqual(settings.GetTabItems(SettingsTab.Game)[0].gameObject, firstItem, S + "탭 전환 뒤 선택 = 첫 항목(판정 오프셋)");
        StringBuilder order = new StringBuilder(firstItem.name);
        for (int i = 0; i < 2; i++)
        {
            Move(es, MoveDirection.Down); yield return null;
            Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, S + "↓ 꺼진 버튼으로 가지 않음");
            order.Append(" → ").Append(es.currentSelectedGameObject.name);
        }
        Assert.AreEqual(firstItem, es.currentSelectedGameObject, S + "↓ 두 번이면 첫 항목으로 돌아옴 (항목 2개)");
        Move(es, MoveDirection.Down); yield return null;
        Assert.AreEqual(settings.CreditsButton.gameObject, es.currentSelectedGameObject, S + "↓ → 크레딧");
        Move(es, MoveDirection.Up); yield return null;
        Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, S + "크레딧에서 ↑ = 판정 오프셋");
        order.Append(" | 크레딧 ↑ → ").Append(es.currentSelectedGameObject.name);
        log.Append($"| ↓ 순서 | {order} |\n");

        // 마우스 올림 · 클릭 · Enter: 반응 없음
        GameObject before = es.currentSelectedGameObject;
        int moveStart = sound.UiMovePlayCount, clickStart = sound.UiClickPlayCount;
        UIPopup top0 = GameManager.UI.TopPopup;
        int measureLogs = 0;
        void OnLog(string message, string stack, LogType type) { if (message.Contains("[Popup_Settings] 오프셋 측정")) measureLogs++; }
        Application.logMessageReceived += OnLog;
        PointerEventData pointer = Pointer(es);
        ExecuteEvents.Execute(measure.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        yield return WaitRealtime(0.05f);
        ExecuteEvents.Execute(measure.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(0.05f);
        ExecuteEvents.Execute(measure.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(0.05f);
        Application.logMessageReceived -= OnLog;
        Assert.AreEqual(before, es.currentSelectedGameObject, S + "마우스 올림 · 클릭 · Enter로 선택이 바뀌지 않음");
        Assert.AreEqual(0, sound.UiMovePlayCount - moveStart, S + "이동 소리 없음");
        Assert.AreEqual(0, sound.UiClickPlayCount - clickStart, S + "클릭 소리 없음");
        Assert.AreEqual(0, measureLogs, S + "오프셋 측정 로그 없음");
        Assert.AreSame(top0, GameManager.UI.TopPopup, S + "새 팝업 없음");
        Assert.AreEqual(Color.white, measure.image.canvasRenderer.GetColor(), S + "올림 · 누름 강조 없음 (틴트 그대로)");
        log.Append($"| 마우스 올림 · 클릭 · Enter | 선택 {es.currentSelectedGameObject.name} 그대로, 소리 이동 {sound.UiMovePlayCount - moveStart} · 클릭 {sound.UiClickPlayCount - clickStart}, 측정 로그 {measureLogs}, 맨 위 팝업 {GameManager.UI.TopPopup.name} |\n");

        // 탭 전환 · 다시 열기: 선택은 첫 항목(판정 오프셋), 꺼진 버튼 아님
        settings.ShowNextTab(); yield return null;
        settings.ShowNextTab(); yield return null;
        settings.ShowNextTab(); yield return null;
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab, S + "세 번 돌아 게임 탭");
        Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, S + "탭 전환 뒤");
        settings.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsTrue(GameManager.UI.OpenSettings(), S + "다시 열기");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, S + "다시 열기 뒤");
        Assert.IsFalse(measure.interactable, S + "다시 열어도 꺼짐");
        Assert.AreEqual(theme.popupButtonDisabled, measure.image.color, S + "다시 열어도 회색");
        log.Append($"| 탭 전환 · 다시 열기 뒤 선택 | {es.currentSelectedGameObject.name} |\n");
        settings.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Debug.Log(log.ToString());
    }

    /// <summary>옛 Credits CR1: 설정 게임 탭에서 크레딧 열기 · 배치 · 닫기 세 가지</summary>
    private IEnumerator CreditsPopup()
    {
        const string S = "[4 크레딧] ";
        EventSystem es = EventSystem.current;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        Popup_Credits credits = GameManager.UI.Get<Popup_Credits>();
        Assert.IsNotNull(credits, S + "UIManager에 Popup_Credits 등록");
        Assert.IsFalse(credits.IsOpen, S + "처음엔 닫힘");
        StringBuilder log = new StringBuilder("[TitlePlayTests] 크레딧\n");

        // 설정 창 → 게임 탭
        Assert.IsTrue(GameManager.UI.OpenSettings(), S + "설정 창 열기");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Game; i++) { settings.ShowNextTab(); yield return null; }
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab, S + "게임 탭");
        SettingsTab tabBefore = settings.CurrentTab;

        // 게임 탭 줄 3개가 패널 안
        Rect panel = ScreenRect(settings.Panel);
        foreach (Selectable item in settings.GetTabItems(SettingsTab.Game))
        {
            Rect row = ScreenRect((RectTransform)item.transform);
            Assert.IsTrue(Inside(panel, row), $"{S}{item.name} 줄이 설정 패널 안 ({row} / {panel})");
        }
        RectTransform creditsRow = (RectTransform)settings.CreditsButton.transform.parent;
        log.Append($"설정 크레딧 줄 {creditsRow.name}: 화면 {ScreenRect(creditsRow)} · 패널 {panel}\n");

        // ↓: 판정 오프셋(첫 선택) → (오프셋 측정: 기능이 있을 때만) → 크레딧 → 판정 오프셋. 크레딧에서 ↑ = 바로 위 항목
        Selectable[] items = settings.GetTabItems(SettingsTab.Game).ToArray();
        Selectable[] expected = Popup_Settings.IsMeasureOffsetAvailable
            ? new Selectable[] { items[0], settings.MeasureOffsetButton, settings.CreditsButton }
            : new Selectable[] { items[0], settings.CreditsButton };
        CollectionAssert.AreEqual(expected, items, S + "게임 탭 항목 (오프셋 측정이 꺼져 있으면 판정 오프셋 → 크레딧)");
        Assert.AreEqual(items[0].gameObject, es.currentSelectedGameObject, S + "탭 전환 뒤 선택 = 첫 항목");
        StringBuilder order = new StringBuilder(items[0].name);
        for (int i = 1; i < items.Length; i++)
        {
            Move(es, MoveDirection.Down); yield return null;
            Assert.AreEqual(items[i].gameObject, es.currentSelectedGameObject, S + "↓ " + items[i].name);
            order.Append(" → ").Append(es.currentSelectedGameObject.name);
        }
        Move(es, MoveDirection.Up); yield return null;
        Assert.AreEqual(items[items.Length - 2].gameObject, es.currentSelectedGameObject, S + "크레딧에서 ↑");
        Move(es, MoveDirection.Down); yield return null;
        Move(es, MoveDirection.Down); yield return null;
        Assert.AreEqual(items[0].gameObject, es.currentSelectedGameObject, S + "크레딧에서 ↓ = 첫 항목 (탭 버튼으로 가지 않음)");
        order.Append(" → ").Append(es.currentSelectedGameObject.name);
        log.Append("↓ 순서: ").Append(order).Append('\n');
        // 첫 항목에서 ↑ = 마지막 항목(크레딧)
        Move(es, MoveDirection.Up); yield return null;
        Assert.AreEqual(settings.CreditsButton.gameObject, es.currentSelectedGameObject, S + "첫 항목 ↑ = 크레딧");

        // Enter → 크레딧 열림
        int clickStart = sound.UiClickPlayCount;
        Submit(es);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsTrue(credits.IsOpen, S + "Enter로 크레딧 열림");
        Assert.AreSame(credits, GameManager.UI.TopPopup, S + "맨 위 팝업");
        Assert.IsTrue(settings.IsOpen, S + "설정 창은 열린 채");
        Assert.AreEqual(credits.CloseButton.gameObject, es.currentSelectedGameObject, S + "열면 닫기 버튼 선택");
        Assert.AreEqual(1, sound.UiClickPlayCount - clickStart, S + "열기 클릭 소리 1");
        Assert.Greater(credits.transform.GetSiblingIndex(), settings.transform.GetSiblingIndex(), S + "설정 창 위에 그림");
        Assert.IsTrue(credits.Backdrop != null && credits.Backdrop.gameObject.activeInHierarchy, S + "덮개 한 겹 더");

        // 배치 · 넘침
        yield return null;
        log.Append(CreditsLayoutReport(credits));
        Assert.AreEqual(880f, credits.Panel.rect.width, 0.01f, S + "패널 폭 880");
        Assert.AreEqual(660f, credits.Panel.rect.height, 0.01f, S + "패널 높이 660");
        Rect screen = new Rect(0, 0, Screen.width, Screen.height);
        Assert.IsTrue(Inside(screen, ScreenRect(credits.Panel)), S + "패널이 화면 안");
        foreach (TMP_Text text in credits.GetComponentsInChildren<TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, $"{S}{text.name} 넘침 없음");
        }
        Assert.IsFalse(credits.IsScrollable, S + "지금 곡 수에서 본문이 상자 안 (스크롤 없음)");
        Assert.AreEqual(CreditsRules.NormalizeLines(GameConstants.Credits.NexonNotice), CreditsRules.NormalizeLines(credits.NexonNoticeText.text), S + "넥슨 안내 원문");
        List<string> titles = new List<string>();
        foreach (SongData song in GameManager.Songs.Songs) titles.Add(song.Title);
        Assert.AreEqual(CreditsRules.BuildPopupMusicLines(titles, GameConstants.Credits.PopupSongsPerLine), credits.MusicNamesText.text, S + "곡 이름 줄 = 곡 목록 순서 + 테마곡");

        // 열린 동안 설정 Tab 키 막힘 (실제 키 입력)
        yield return Tap(Key.Tab);
        Assert.AreEqual(tabBefore, settings.CurrentTab, S + "크레딧이 열린 동안 Tab 키로 설정 탭이 바뀌지 않음");
        Assert.IsTrue(credits.IsOpen, S + "Tab 뒤에도 크레딧 열림");

        // ↑↓는 선택을 옮기지 않음 (본문이 짧아 스크롤도 없음)
        Move(es, MoveDirection.Down); yield return null;
        Assert.AreEqual(credits.CloseButton.gameObject, es.currentSelectedGameObject, S + "↓ 선택 그대로");

        // 닫기 1: ESC 키 → UIManager → 크레딧만
        yield return Tap(Key.Escape);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertCreditsClosedBack(credits, settings, es, S + "ESC");

        // 닫기 2: 닫기 버튼 클릭
        Assert.IsTrue(GameManager.UI.OpenCredits(), S + "크레딧 다시 열기 (닫기 버튼)");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        ExecuteEvents.Execute(credits.CloseButton.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertCreditsClosedBack(credits, settings, es, S + "닫기 버튼");

        // 닫기 3: Enter (닫기 버튼 선택 상태)
        Assert.IsTrue(GameManager.UI.OpenCredits(), S + "크레딧 다시 열기 (Enter)");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(credits.CloseButton.gameObject, es.currentSelectedGameObject, S + "다시 열면 닫기 버튼 선택");
        Submit(es);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertCreditsClosedBack(credits, settings, es, S + "Enter");

        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "설정 창까지 닫힘");
        Debug.Log(log.ToString());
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

    private static Button FindTitleButton(string name)
    {
        Canvas_Title canvas = Object.FindFirstObjectByType<Canvas_Title>();
        Assert.IsNotNull(canvas, "Canvas_Title");
        foreach (Button b in canvas.GetComponentsInChildren<Button>(true))
            if (b.name == name) return b;
        Assert.Fail($"{name} 없음");
        return null;
    }

    private static PointerEventData Pointer(EventSystem es) => new PointerEventData(es) { button = PointerEventData.InputButton.Left };

    /// <summary>마우스 올림: pointerEnterHandler</summary>
    private static void Hover(EventSystem es, GameObject target)
    {
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerEnterHandler);
    }

    /// <summary>마우스 왼쪽 클릭: 누름(선택) → 뗌 → 클릭 (실제 마우스와 같은 순서)</summary>
    private static void MouseClick(EventSystem es, GameObject target)
    {
        PointerEventData press = new PointerEventData(es) { button = PointerEventData.InputButton.Left, eligibleForClick = true, pointerPress = target };
        ExecuteEvents.Execute(target, press, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(target, press, ExecuteEvents.pointerClickHandler);
    }

    private static void AssertColor(Color expected, Color actual, string message)
    {
        Assert.AreEqual(expected.r, actual.r, Tolerance, message + " R");
        Assert.AreEqual(expected.g, actual.g, Tolerance, message + " G");
        Assert.AreEqual(expected.b, actual.b, Tolerance, message + " B");
        Assert.AreEqual(expected.a, actual.a, Tolerance, message + " A");
    }

    /// <summary>뒤 화면 캡처 횟수가 count가 될 때까지 (실제 3초 마감)</summary>
    private static IEnumerator WaitCapture(PopupBackdrop backdrop, int count, string step)
    {
        float deadline = Time.realtimeSinceStartup + 3f;
        while (backdrop.CaptureCount < count)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, step + "뒤 화면 캡처 대기 시간 초과");
            yield return null;
        }
    }

    private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

    private static void AssertCreditsClosedBack(Popup_Credits credits, Popup_Settings settings, EventSystem es, string how)
    {
        Assert.IsFalse(credits.IsOpen, how + ": 크레딧 닫힘");
        Assert.IsTrue(settings.IsOpen, how + ": 설정 창은 열림");
        Assert.AreSame(settings, GameManager.UI.TopPopup, how + ": 맨 위 = 설정 창");
        Assert.AreEqual(settings.CreditsButton.gameObject, es.currentSelectedGameObject, how + ": 선택 = Btn_Credits");
    }

    private static string CreditsLayoutReport(Popup_Credits credits)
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
}
