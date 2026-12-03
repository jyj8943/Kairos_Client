using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// 타이틀 버튼 UI 효과음 PlayMode 확인 (11/29, EnterPlayMode 방식, 타이틀만 · 씬 이동 없음).
/// - 진입 첫 선택(Btn_Play)은 이동 소리 0회, ↓ 내비게이션(moveHandler) 3번 = 3회, 코드 선택 = 0회,
///   갈 곳 없는 ←(선택 안 바뀜) = 0회, 맨 위 ↑(메뉴가 이어져 Btn_Quit로) = 1회
/// - 마우스 올림(pointerEnterHandler): 타이틀 메뉴는 UISelectOnHover가 없어 선택 · 강조 그대로, 이동 0회 (12/3). 메뉴 버튼 클릭은 선택 + 클릭 1회
/// - 같은 프레임에 두 번 = 1회 (최소 간격)
/// - Enter(submitHandler) = 클릭 1회 · 이동 0회. 설정 창 닫힘 선택 복원 = 이동 0회
/// - 나가기 확인 팝업이 떠 있는 동안 뒤 버튼 이동 · 클릭 0회
/// - 효과음 AudioSource는 2D(spatialBlend 0)
/// - U2 타이틀 메뉴 마우스 (12/3): 입장 직후 Btn_Play · 마우스 올림 선택 · 강조 그대로 소리 0 · ↓ 이동 1 · 다른 버튼 마우스 클릭 = 선택 + 실행, 클릭 1 · 이동 0
/// </summary>
public class UIButtonSoundPlayTests
{
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;

    [UnityTest]
    public IEnumerator U1_TitleMoveClick_UserOnly()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return LoadAndWait(GameConstants.Scenes.Title);
        SoundManager sound = GameManager.Sound;
        EventSystem es = EventSystem.current;
        Button play = Find("Btn_Play"), editor = Find("Btn_Editor"), settings = Find("Btn_Settings"), quit = Find("Btn_Quit");
        foreach (Button b in new[] { play, editor, settings, quit })
            Assert.IsNotNull(b.GetComponent<UIButtonSound>(), $"{b.name}에 UIButtonSound");
        Assert.IsNotNull(sound.UiMoveClip, "이동 소리 로드");
        Assert.IsNotNull(sound.UiClickClip, "클릭 소리 로드");
        Assert.AreEqual(0f, sound.MaxSfxSpatialBlend, "효과음 2D");

        int move0 = sound.UiMovePlayCount, click0 = sound.UiClickPlayCount;
        Assert.AreEqual(play.gameObject, es.currentSelectedGameObject, "첫 선택 Btn_Play");

        // ↓ 3번 → 3회
        for (int i = 0; i < 3; i++)
        {
            Move(es, MoveDirection.Down);
            yield return WaitRealtime(Gap);
        }
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, "↓3 → Btn_Quit");
        Assert.AreEqual(move0 + 3, sound.UiMovePlayCount, "↓ 3번 = 이동 3회");

        // 코드 선택 0회. 타이틀 메뉴는 위아래가 이어져(Btn_Play ↑ = Btn_Quit) 맨 위 ↑도 선택이 바뀌어 1회,
        // 갈 곳이 없는 ←(선택 안 바뀜)은 0회
        es.SetSelectedGameObject(play.gameObject);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(move0 + 3, sound.UiMovePlayCount, "코드 선택 = 0회");
        Move(es, MoveDirection.Left);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(play.gameObject, es.currentSelectedGameObject, "← 갈 곳 없음");
        Assert.AreEqual(move0 + 3, sound.UiMovePlayCount, "선택이 안 바뀌면 0회");
        Move(es, MoveDirection.Up);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, "맨 위 ↑ → 맨 아래로 이어짐");
        Assert.AreEqual(move0 + 4, sound.UiMovePlayCount, "이어진 이동 = 1회");

        // 마우스 올림: 선택 · 강조 그대로, 이동 0회 (타이틀 메뉴에 UISelectOnHover 없음)
        foreach (Button b in new[] { play, editor, settings, quit })
            Assert.IsNull(b.GetComponent<UISelectOnHover>(), $"{b.name}에 UISelectOnHover 없음");
        Hover(es, editor);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, "마우스 올림으로 선택 안 바뀜");
        Assert.IsTrue(quit.GetComponent<UISelectHighlight>().IsHighlighted, "강조는 선택(Btn_Quit)에 그대로");
        Assert.IsFalse(editor.GetComponent<UISelectHighlight>().IsHighlighted, "올린 버튼은 강조 안 됨");
        Assert.AreEqual(move0 + 4, sound.UiMovePlayCount, "마우스 올림 = 이동 0회");

        // 같은 프레임 두 번 → 1회
        int before = sound.UiMovePlayCount;
        sound.PlayUiMove();
        sound.PlayUiMove();
        Assert.AreEqual(before + 1, sound.UiMovePlayCount, "최소 간격 안 두 번째는 무시");
        yield return WaitRealtime(Gap);
        int moveBase = sound.UiMovePlayCount;

        // 설정 창: Enter = 클릭 1회 · 이동 0회, 닫으면 선택 복원 = 0회
        es.SetSelectedGameObject(settings.gameObject);
        yield return null;
        ExecuteEvents.Execute(settings.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Settings, "설정 창 열림");
        Assert.AreEqual(click0 + 1, sound.UiClickPlayCount, "Enter = 클릭 1회");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        Assert.AreEqual(settings.gameObject, es.currentSelectedGameObject, "선택 복원");
        Assert.AreEqual(moveBase, sound.UiMovePlayCount, "설정 창 열고 닫기 = 이동 0회");

        // 나가기 확인 팝업 동안 뒤 버튼: 이동 · 클릭 0회
        quit.onClick.Invoke();
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Confirm, "나가기 확인 팝업");
        int clickInPopup = sound.UiClickPlayCount;
        Assert.AreEqual(click0 + 2, clickInPopup, "Btn_Quit 클릭 1회");
        yield return WaitRealtime(Gap);
        UIButtonSound playSound = play.GetComponent<UIButtonSound>();
        playSound.OnSelect(new PointerEventData(es));
        playSound.OnSelect(new AxisEventData(es));
        yield return WaitRealtime(Gap);
        quit.onClick.Invoke();
        yield return null;
        Assert.AreEqual(moveBase, sound.UiMovePlayCount, "팝업 동안 뒤 버튼 이동 0회");
        Assert.AreEqual(clickInPopup, sound.UiClickPlayCount, "팝업 동안 뒤 버튼 클릭 0회");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        Assert.AreEqual(moveBase, sound.UiMovePlayCount, "확인 팝업 닫힘 선택 복원 = 이동 0회");

        Debug.Log($"[UIButtonSoundPlayTests] 이동 {sound.UiMovePlayCount - move0}회, 클릭 {sound.UiClickPlayCount - click0}회 " +
                  $"(이동 {sound.UiMoveClip.length:0.###}s · 클릭 {sound.UiClickClip.length:0.###}s)");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator U2_TitleMenu_HoverDoesNotSelect_ClickSelectsAndRuns()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return LoadAndWait(GameConstants.Scenes.Title);
        SoundManager sound = GameManager.Sound;
        EventSystem es = EventSystem.current;
        Button play = Find("Btn_Play"), editor = Find("Btn_Editor"), settings = Find("Btn_Settings"), quit = Find("Btn_Quit");
        Button[] menu = { play, editor, settings, quit };
        int titleHover = 0;
        foreach (UISelectOnHover h in Object.FindObjectsByType<UISelectOnHover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (h.gameObject.scene.name == GameConstants.Scenes.Title) titleHover++;
        Assert.AreEqual(0, titleHover, "TitleScene에 UISelectOnHover 0 (전역 팝업 것은 빼고)");
        System.Text.StringBuilder log = new System.Text.StringBuilder("[UIButtonSoundPlayTests] U2 타이틀 메뉴 마우스\n");

        string Highlighted()
        {
            string names = "";
            foreach (Button b in menu) if (b.GetComponent<UISelectHighlight>().IsHighlighted) names += (names.Length > 0 ? "," : "") + b.name;
            return names.Length > 0 ? names : "없음";
        }
        int move0 = 0, click0 = 0;
        void Mark() { move0 = sound.UiMovePlayCount; click0 = sound.UiClickPlayCount; }
        void Row(string what, Button expected, int move, int click)
        {
            string selected = es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "없음";
            log.Append($"{what}: 선택 {selected} · 강조 {Highlighted()} · 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}\n");
            Assert.AreEqual(expected.gameObject, es.currentSelectedGameObject, $"{what}: 선택");
            Assert.AreEqual(expected.name, Highlighted(), $"{what}: 강조는 선택 버튼 하나");
            Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
            Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
        }

        // 입장 직후 (연출 끝)
        Mark();
        yield return WaitRealtime(Gap);
        Row("입장 직후", play, 0, 0);

        // Btn_Settings 위에 마우스 올림 (PointerEnter) · 나감: 그대로
        Mark();
        Hover(es, settings);
        yield return WaitRealtime(Gap);
        ExecuteEvents.Execute(settings.gameObject, new PointerEventData(es), ExecuteEvents.pointerExitHandler);
        yield return WaitRealtime(Gap);
        Row("Btn_Settings 마우스 올림", play, 0, 0);

        // ↓ 키
        Mark();
        Move(es, MoveDirection.Down);
        yield return WaitRealtime(Gap);
        Row("↓ 키", editor, 1, 0);

        // Btn_Quit 마우스 클릭 (누름 → 뗌 → 클릭): 선택 + 종료 확인 팝업, 클릭 1 · 이동 0
        Mark();
        PointerEventData press = new PointerEventData(es) { button = PointerEventData.InputButton.Left, eligibleForClick = true, pointerPress = quit.gameObject };
        ExecuteEvents.Execute(quit.gameObject, press, ExecuteEvents.pointerDownHandler);
        yield return null;
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, "누르는 순간 선택");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, "누를 때 이동 소리 없음");
        ExecuteEvents.Execute(quit.gameObject, press, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(quit.gameObject, press, ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Confirm, "종료 확인 팝업");
        // 팝업이 선택을 가져가므로 선택 · 강조는 팝업이 열린 순간 기준으로 본다
        log.Append($"Btn_Quit 클릭: 팝업 {GameManager.UI.TopPopup.name} · 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}\n");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, "Btn_Quit 클릭: 이동 소리");
        Assert.AreEqual(1, sound.UiClickPlayCount - click0, "Btn_Quit 클릭: 클릭 소리");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        Assert.AreEqual(quit.gameObject, es.currentSelectedGameObject, "팝업 닫힘 → Btn_Quit 선택 복원");
        Assert.AreEqual("Btn_Quit", Highlighted(), "강조도 Btn_Quit");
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
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Settings, "설정 창");
        Assert.AreEqual(1, sound.UiClickPlayCount - click0, "Btn_Settings 클릭: 클릭 소리");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, "Btn_Settings 클릭: 이동 소리");
        log.Append($"Btn_Settings 클릭: 팝업 {GameManager.UI.TopPopup.name} · 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}\n");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);

        Debug.Log(log.ToString());
        yield return new ExitPlayMode();
    }

    private static Button Find(string name)
    {
        Canvas_Title canvas = Object.FindFirstObjectByType<Canvas_Title>();
        Assert.IsNotNull(canvas, "Canvas_Title");
        foreach (Button b in canvas.GetComponentsInChildren<Button>(true))
            if (b.name == name) return b;
        Assert.Fail($"{name} 없음");
        return null;
    }

    /// <summary>↑↓ 키 내비게이션: 입력 모듈처럼 지금 선택에 moveHandler(AxisEventData)를 보낸다</summary>
    private static void Move(EventSystem es, MoveDirection dir)
    {
        var data = new AxisEventData(es) { moveDir = dir };
        ExecuteEvents.Execute(es.currentSelectedGameObject, data, ExecuteEvents.moveHandler);
    }

    /// <summary>마우스 올림: pointerEnterHandler (UISelectOnHover가 받는다)</summary>
    private static void Hover(EventSystem es, Button button)
    {
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(es), ExecuteEvents.pointerEnterHandler);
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
        Assert.IsTrue(GameManager.Scene.Load(sceneName, null), $"{sceneName} 불러오기 시작");
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{sceneName} 대기 시간 초과");
            yield return null;
        }
        yield return null;
        yield return null;
    }
}
