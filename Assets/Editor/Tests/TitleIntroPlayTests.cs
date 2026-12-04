using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// 타이틀 입장 연출 (11/30) 실제 씬 확인 (EnterPlayMode). 이 테스트만 TitleScene.SkipTitleIntroForTests를 끄고,
/// 첫 입장 진입 데이터(TitleEntryData { playIntro = true })로 타이틀을 Load한다. 들어가기 전 StopBgm(0) (BGM이 처음부터 시작하게).
/// 연출 시계는 BGM 재생 위치라 재생 배율과 상관없다.
/// - T1 시각: 요소별 "알파가 0을 넘은 BGM 위치 − 시간표 시각" (한 프레임 이내) · 끝나면 선택 Btn_Play · sendNavigationEvents 원래대로
/// - T2 입력 막힘: 연출 중 마우스 올림 → 버튼 레이캐스트가 닿지 않아 선택 · 소리 그대로, 연출 중 ↓ · Enter · ESC → 건너뛰기만 (선택 그대로 · 씬 이동 없음 · 종료 팝업 없음) → 다음 Enter에 곡 선택으로
/// - T3 건너뛰기: 3초쯤 아무 키 → 그 프레임에 끝 상태 (요소 값 = 처음 값) · BGM은 계속 흐름
/// - T4 두 번째 입장: 곡 선택에 갔다가 돌아오면 연출 없음 · 첫 프레임부터 끝 상태 · 바로 조작
/// - 끝 상태마다 버전 글자 = GameConstants.Title.VersionFormat(Application.version), Application.version = Player Settings Version
/// </summary>
[PlayerDataGuard]
public class TitleIntroPlayTests
{
    private bool savedSkipIntro;
    private bool savedSkipOverlay;
    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    private static SoundManager Sound => GameManager.Sound;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedSkipIntro = TitleScene.SkipTitleIntroForTests;
        savedSkipOverlay = GameSceneManager.SkipLoadingOverlayForTests;
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
        TitleScene.SkipTitleIntroForTests = false;
        GameSceneManager.SkipLoadingOverlayForTests = true;
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading) yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        TitleScene.SkipTitleIntroForTests = savedSkipIntro;
        GameSceneManager.SkipLoadingOverlayForTests = savedSkipOverlay;
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        foreach (InputDevice device in InputSystem.devices)
            if (device is Mouse && !device.enabled) InputSystem.EnableDevice(device);
        yield return new ExitPlayMode();
    }

    // ───── T1 시각 ─────

    [UnityTest]
    public IEnumerator T1_Timeline_FollowsBgmPosition()
    {
        Canvas_Title title = null;
        yield return LoadTitle(true, t => title = t);
        Assert.IsTrue(title.IsIntroPlaying, "첫 입장 진입 데이터 → 연출");
        Assert.IsTrue(title.IntroUsesBgm, "시계 = 타이틀 BGM 위치");
        Assert.IsFalse(EventSystem.current.sendNavigationEvents, "연출 중 메뉴 이동 · Enter 전달 끔");

        string[] names = { "로고", "Btn_Play", "Btn_Editor", "Btn_Settings", "Btn_Quit", "키 안내", "버전" };
        float[] starts = { TitleIntroRules.LogoStart, TitleIntroRules.ButtonStart(0), TitleIntroRules.ButtonStart(1), TitleIntroRules.ButtonStart(2),
                           TitleIntroRules.ButtonStart(3), TitleIntroRules.KeyGuideStart, TitleIntroRules.KeyGuideStart };
        double[] shownAt = { -1, -1, -1, -1, -1, -1, -1 };
        double[] shownBgm = { -1, -1, -1, -1, -1, -1, -1 };
        double previous = 0;
        double maxStep = 0;
        float firstBlack = title.IntroBlackGroup.alpha;
        float firstScale = title.BackgroundScale.x;
        float deadline = Time.realtimeSinceStartup + 15f;
        while (title.IsIntroPlaying)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "연출 대기 시간 초과");
            double t = title.IntroTime;
            maxStep = System.Math.Max(maxStep, t - previous);
            previous = t;
            float[] alphas = { title.LogoGroup.alpha, title.ButtonGroup(0).alpha, title.ButtonGroup(1).alpha, title.ButtonGroup(2).alpha,
                               title.ButtonGroup(3).alpha, title.KeyGuideGroup.alpha, title.VersionGroup.alpha };
            for (int i = 0; i < alphas.Length; i++)
            {
                if (shownAt[i] >= 0 || alphas[i] <= 0f) continue;
                shownAt[i] = t;
                shownBgm[i] = Sound.BgmPosition;
            }
            yield return null;
        }

        StringBuilder log = new StringBuilder("[TitleIntroPlayTest] T1 요소별 나타난 시각 (BGM 위치 기준)\n| 요소 | 시간표 | 알파가 0을 넘은 연출 시각 | 그때 BGM 위치 | 차이 |\n|---|---|---|---|---|\n");
        for (int i = 0; i < names.Length; i++)
        {
            double diff = shownAt[i] - starts[i];
            log.Append($"| {names[i]} | {starts[i]:0.000} | {shownAt[i]:0.000} | {shownBgm[i]:0.000} | {diff * 1000:0.0}ms |\n");
            Assert.GreaterOrEqual(shownAt[i], 0, names[i] + " 나타남");
            Assert.GreaterOrEqual(diff, 0, names[i] + " 시간표보다 일찍 나타나지 않음");
            Assert.LessOrEqual(diff, maxStep + 1e-6, names[i] + " 한 프레임 이내");
        }
        log.Append($"처음 검정 알파 {firstBlack:0.00} · 배경 크기 {firstScale:0.000}, 프레임 사이 최대 BGM 진행 {maxStep * 1000:0.0}ms, 끝 연출 시각 {title.IntroTime:0.000}초 (계산 {TitleIntroRules.EndTime:0.000})\n");
        Assert.AreEqual(1f, firstBlack, 0.05f, "처음은 검정");
        Assert.AreEqual(1.04f, firstScale, 0.005f, "처음 배경 1.04");
        Assert.Less(maxStep, 0.1, "BGM 위치가 프레임마다 흐름 (멈춤 없음)");

        // 끝: 선택 Btn_Play · 조작 허용
        Assert.AreEqual(title.ButtonRect(0).gameObject, EventSystem.current.currentSelectedGameObject, "끝나면 선택 Btn_Play");
        Assert.IsTrue(EventSystem.current.sendNavigationEvents, "sendNavigationEvents 원래대로");
        Assert.IsFalse(title.IsIntroInputHeld);
        AssertEndState(title, "자연 종료");
        log.Append(EndRow(title, "자연 종료"));
        Debug.Log(log.ToString());
    }

    // ───── T2 입력 막힘 ─────

    [UnityTest]
    public IEnumerator T2_InputDuringIntro_SkipOnly_ThenEnterWorks()
    {
        StringBuilder log = new StringBuilder("[TitleIntroPlayTest] T2 연출 중 입력\n");
        Key[] keys = { Key.DownArrow, Key.Enter, Key.Escape };
        foreach (Key key in keys)
        {
            Canvas_Title title = null;
            yield return LoadTitle(true, t => title = t);
            yield return WaitIntro(title, 1.0);
            GameObject play = title.ButtonRect(0).gameObject;
            Assert.AreEqual(play, EventSystem.current.currentSelectedGameObject, "연출 중 선택 Btn_Play (숨김)");
            if (key == Key.DownArrow)
            {
                // 연출 중 마우스 올림: 메뉴 버튼 레이캐스트가 꺼져 있어 포인터가 닿지 않는다 (UISelectOnHover가 받지 못함 → 선택 · 소리 그대로)
                int move = Sound.UiMovePlayCount;
                for (int i = 0; i < TitleIntroRules.ButtonCount; i++)
                    Assert.IsFalse(PointerHits(title.ButtonRect(i)), $"연출 중 버튼 {title.ButtonRect(i).name} 위 마우스가 닿지 않음");
                yield return null;
                Assert.AreEqual(play, EventSystem.current.currentSelectedGameObject, "연출 중 마우스 올림: 선택 그대로");
                Assert.AreEqual(move, Sound.UiMovePlayCount, "연출 중 마우스 올림: 이동 소리 없음");
                log.Append($"연출 중 마우스 올림 ({title.IntroTime:0.000}초): 버튼 4개 레이캐스트 닿지 않음 · 선택 {play.name} 그대로 · 이동 0\n");
            }
            double at = title.IntroTime;
            yield return Hold(key, 4, title);
            Assert.IsFalse(title.IsIntroPlaying, key + ": 건너뜀");
            Assert.AreEqual(play, EventSystem.current.currentSelectedGameObject, key + ": 선택 그대로");
            Assert.IsFalse(GameManager.Scene.IsLoading, key + ": 씬 이동 없음");
            Assert.AreEqual(GameConstants.Scenes.Title, SceneManager.GetActiveScene().name);
            Assert.IsFalse(GameManager.UI.HasOpenPopup, key + ": 종료 팝업 없음");
            Assert.IsTrue(EventSystem.current.sendNavigationEvents, key + ": 다음 프레임부터 조작");
            if (key == Key.DownArrow)
                Assert.IsTrue(PointerHits(title.ButtonRect(2)), "건너뛴 뒤 Btn_Settings 위 마우스가 닿음 (마우스 올림 선택 가능)");
            log.Append($"{key}: {at:0.000}초에 건너뜀 → 선택 {EventSystem.current.currentSelectedGameObject.name}, 로딩 {GameManager.Scene.IsLoading}, 팝업 {GameManager.UI.HasOpenPopup}\n");
        }

        // 다음 Enter: 플레이 → 곡 선택
        yield return Hold(Key.Enter, 4, null);
        float deadline = Time.realtimeSinceStartup + 20f;
        while (SceneManager.GetActiveScene().name != GameConstants.Scenes.SongSelect)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "다음 Enter로 곡 선택 이동");
            yield return null;
        }
        log.Append("건너뛴 뒤 다음 Enter → 곡 선택으로 이동\n");
        Debug.Log(log.ToString());
    }

    // ───── T3 건너뛰기 ─────

    [UnityTest]
    public IEnumerator T3_SkipAt3s_EndStateSameFrame_BgmKeepsFlowing()
    {
        Canvas_Title title = null;
        yield return LoadTitle(true, t => title = t);
        yield return WaitIntro(title, 3.0);
        double at = title.IntroTime;
        double bgmBefore = Sound.BgmPosition;
        int frame = Time.frameCount;

        // 같은 프레임: 아무 키 → 끝 상태
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.A));
        InputSystem.Update();
        Assert.AreEqual(frame, Time.frameCount, "같은 프레임에서 확인");
        Assert.IsFalse(title.IsIntroPlaying, "건너뜀");
        AssertEndState(title, "3초 건너뛰기");
        Assert.AreEqual(title.ButtonRect(0).gameObject, EventSystem.current.currentSelectedGameObject, "선택 Btn_Play");
        string row = EndRow(title, $"{at:0.000}초 건너뛰기 (같은 프레임)");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();

        yield return Wait(0.5f);
        double bgmAfter = Sound.BgmPosition;
        Assert.AreSame(Sound.TitleBgmClip, Sound.BgmClip, "BGM 그대로");
        Assert.Greater(bgmAfter - bgmBefore, 0.4, "BGM 위치가 계속 흐름");
        Assert.IsTrue(EventSystem.current.sendNavigationEvents);
        Debug.Log($"[TitleIntroPlayTest] T3 건너뛰기\n{row}BGM 위치 {bgmBefore:0.000} → 0.5초 뒤 {bgmAfter:0.000}초 (끊김 없음)\n");
    }

    // ───── T4 두 번째 입장 ─────

    [UnityTest]
    public IEnumerator T4_SecondEntry_NoIntro_ImmediateControl()
    {
        Canvas_Title title = null;
        yield return LoadTitle(true, t => title = t);
        yield return Tap(Key.Space); // 첫 입장은 건너뛴다
        Assert.IsFalse(title.IsIntroPlaying);
        yield return null;

        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.SongSelect, new SongSelectEntryData { chartType = ChartType.Official }));
        yield return WaitEntered(GameConstants.Scenes.SongSelect);

        // 돌아오기 (진입 데이터 없음): 첫 프레임부터 끝 상태
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Title));
        int checkedFrames = 0;
        float deadline = Time.realtimeSinceStartup + 20f;
        Canvas_Title back = null;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "타이틀 대기 시간 초과");
            back = Object.FindFirstObjectByType<Canvas_Title>();
            if (back != null && back.LogoGroup != null)
            {
                checkedFrames++;
                Assert.IsFalse(back.IsIntroPlaying || back.IsIntroPending, "두 번째 입장은 연출 없음");
                AssertEndState(back, "두 번째 입장 프레임 " + checkedFrames);
            }
            SceneBase current = GameManager.Scene.Current;
            if (!GameManager.Scene.IsLoading && current != null && current.IsEntered && current.gameObject.scene.name == GameConstants.Scenes.Title) break;
            yield return null;
        }
        Assert.IsTrue(EventSystem.current.sendNavigationEvents, "바로 조작");
        Assert.IsFalse(back.IsIntroInputHeld);
        GameObject before = EventSystem.current.currentSelectedGameObject;
        yield return Tap(Key.DownArrow);
        yield return null;
        GameObject after = EventSystem.current.currentSelectedGameObject;
        Assert.AreNotEqual(before, after, "↓가 바로 선택을 옮김");
        Debug.Log($"[TitleIntroPlayTest] T4 두 번째 입장: 연출 없음 · 끝 상태 확인 {checkedFrames}프레임 · ↓ {before?.name} → {after?.name}\n{EndRow(back, "두 번째 입장")}");
    }

    // ───── 도우미 ─────

    /// <summary>끝 상태 = 연출 없는 처음 상태: 검정 0, 배경 크기 1, 요소 알파 1, 위치 = 처음 위치, 버튼 레이캐스트 켬</summary>
    private static void AssertEndState(Canvas_Title t, string what)
    {
        Assert.AreEqual(0f, t.IntroBlackGroup.alpha, what + ": 검정 0");
        Assert.AreEqual(1f, t.BackgroundScale.x, 1e-6f, what + ": 배경 크기 1");
        Assert.AreEqual(1f, t.LogoGroup.alpha, what + ": 로고");
        Assert.AreEqual(1f, t.LogoLineGroup.alpha, what + ": 밑줄");
        AssertPos(t.LogoBasePosition, t.LogoRect.anchoredPosition, what + ": 로고 위치");
        for (int i = 0; i < TitleIntroRules.ButtonCount; i++)
        {
            Assert.AreEqual(1f, t.ButtonGroup(i).alpha, $"{what}: 버튼 {i} 알파");
            AssertPos(t.ButtonBasePosition(i), t.ButtonRect(i).anchoredPosition, $"{what}: 버튼 {i} 위치");
            AssertPos(Vector2.zero, t.ButtonBasePosition(i), $"{what}: 버튼 {i}는 칸 안 제자리 (0, 0)");
            Assert.IsTrue(t.ButtonGroup(i).blocksRaycasts, $"{what}: 버튼 {i} 마우스");
        }
        Assert.AreEqual(1f, t.KeyGuideGroup.alpha, what + ": 키 안내");
        Assert.AreEqual(1f, t.VersionGroup.alpha, what + ": 버전");
        Assert.AreEqual(string.Format(GameConstants.Title.VersionFormat, Application.version), t.VersionText, what + ": 버전 글자 = Application.version");
        Assert.AreEqual(UnityEditor.PlayerSettings.bundleVersion, Application.version, what + ": Application.version = Player Settings Version");
        AssertPos(t.KeyGuideBasePosition, t.KeyGuideRect.anchoredPosition, what + ": 키 안내 위치");
    }

    /// <summary>위치가 같은지 (RectTransform 값을 넣고 다시 읽으면 소수 끝자리가 달라질 수 있어 0.001px까지 본다)</summary>
    private static void AssertPos(Vector2 expected, Vector2 actual, string what)
    {
        Assert.Less(Vector2.Distance(expected, actual), 1e-3f, $"{what}: {expected} ≠ {actual}");
    }

    private static string EndRow(Canvas_Title t, string what)
    {
        StringBuilder sb = new StringBuilder($"| {what} | 검정 {t.IntroBlackGroup.alpha:0.00} | 배경 {t.BackgroundScale.x:0.000} | 로고 a{t.LogoGroup.alpha:0.00} Δ{t.LogoRect.anchoredPosition - t.LogoBasePosition} |");
        for (int i = 0; i < TitleIntroRules.ButtonCount; i++) sb.Append($" 버튼{i} a{t.ButtonGroup(i).alpha:0.00} Δ{t.ButtonRect(i).anchoredPosition - t.ButtonBasePosition(i)} |");
        sb.Append($" 키 안내 a{t.KeyGuideGroup.alpha:0.00} Δ{t.KeyGuideRect.anchoredPosition - t.KeyGuideBasePosition} | 버전 a{t.VersionGroup.alpha:0.00} \"{t.VersionText}\" (Application.version {Application.version}) |\n");
        return sb.ToString();
    }

    /// <summary>BGM을 멈춘 뒤 타이틀을 불러와 OnEnter까지 기다린다 (firstEntry면 첫 입장 진입 데이터)</summary>
    private static IEnumerator LoadTitle(bool firstEntry, System.Action<Canvas_Title> done)
    {
        while (GameManager.Scene.IsLoading) yield return null;
        Sound.StopBgm(0f);
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Title, firstEntry ? new TitleEntryData { playIntro = true } : null));
        yield return WaitEntered(GameConstants.Scenes.Title);
        done(Object.FindFirstObjectByType<Canvas_Title>());
    }

    private static IEnumerator WaitEntered(string sceneName)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, sceneName + " 대기 시간 초과");
            SceneBase current = GameManager.Scene.Current;
            if (!GameManager.Scene.IsLoading && current != null && current.IsEntered && current.gameObject.scene.name == sceneName) yield break;
            yield return null;
        }
    }

    private static IEnumerator WaitIntro(Canvas_Title title, double time)
    {
        float deadline = Time.realtimeSinceStartup + 10f;
        while (title.IntroTime < time)
        {
            Assert.IsTrue(title.IsIntroPlaying, "연출 중");
            Assert.Less(Time.realtimeSinceStartup, deadline, "연출 시각 대기 시간 초과");
            yield return null;
        }
    }

    private static IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        InputSystem.Update();
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
        yield return null;
    }

    /// <summary>
    /// 실제 키처럼 frames 프레임 누르고 있다가 뗀다 (InputSystem.Update를 직접 부르지 않아 EventSystem이 Submit · Navigate를 받는다).
    /// title이 있으면 누르는 동안 메뉴 조작이 막혀 있는지 본다 (건너뛰기 키를 누르고 있는 동안).
    /// </summary>
    private static IEnumerator Hold(Key key, int frames, Canvas_Title title)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        for (int i = 0; i < frames; i++)
        {
            yield return null;
            if (title != null)
            {
                Assert.IsFalse(title.IsIntroPlaying, key + ": 누른 프레임에 건너뜀");
                Assert.IsTrue(title.IsIntroInputHeld, key + ": 누르고 있는 동안 메뉴 조작 막힘");
                Assert.IsFalse(EventSystem.current.sendNavigationEvents, key + ": 누르고 있는 동안 이동 · Enter 전달 끔");
            }
        }
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
        yield return null;
    }

    /// <summary>버튼 가운데에 포인터를 두었을 때 맨 위 레이캐스트가 그 버튼(또는 자식)에 닿으면 true (실제 마우스 올림이 가능한지)</summary>
    private static bool PointerHits(RectTransform button)
    {
        Canvas root = button.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, button.TransformPoint(button.rect.center));
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, results);
        return results.Count > 0 && results[0].gameObject.transform.IsChildOf(button);
    }

    private static IEnumerator Wait(float seconds)
    {
        float until = Time.unscaledTime + seconds;
        while (Time.unscaledTime < until) yield return null;
    }
}
