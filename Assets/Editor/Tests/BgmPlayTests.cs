using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static PlayTestUtil;
using static TransitionTestUtil;

/// <summary>
/// 타이틀 · 결과 BGM (11/30)과 씬 전환 때 미리 듣기 (옛 SongPreviewPlayTests P3~P5) · 결과 다시 하기 곡 로딩 (옛 SongLoadingPlayTests L2) 실제 씬 확인 (EnterPlayMode).
/// BGM · 미리 듣기 시간은 재생 배율과 상관없는 실제 시간이다. 들어가기 전 StopBgm(0), 음량은 끝나면 되돌린다 (마지막 선택은 [PlayerDataGuard]가 되돌림).
/// - B1 타이틀: 페이드 인 약 0.3초 · 음량 = 0.6 · 음악 · 메인 음량 바로 반영 · 같은 곡 PlayBgm은 위치 유지 ·
///   반복 이음매(곡 끝 2.2초 전으로 옮겨 2.8초 관찰: 반복 1회 · 소스 교대 · 앞 소스 정지 · 등전력) ·
///   플레이 · 에디터 버튼 → 일반 로딩 → 곡 선택 (누른 프레임에 줄이기 시작, 입력 뒤 약 0.3초에 멈춤 · 로딩 화면이 다 덮기 전, 미리 듣기와 겹침 0)
///   + 타이틀에는 미리 듣기 · 노래 없음, 플레이 → 곡 선택: 미리 듣기는 닫기 끝 뒤 · OnEnter와 같은 프레임 · 구간 시작, 로딩 중 미리 듣기 · 노래 0프레임 (옛 SongPreview P3 앞)
///   + 에디터(재생 중) → 일반 로딩 → 곡 선택: 같은 미리 듣기 시작 확인, 로딩 동안 에디터 노래 0프레임 (옛 SongPreview P5)
/// - B2 결과(테스트 플레이 결과): 페이드 인으로 시작 · F5 다시 하기 · 다시 하기 버튼(곡 로딩) · 돌아가기 Enter · ESC(일반 로딩) 모두
///   누른 프레임에 줄이기 시작해 입력 뒤 약 0.3초(Bgm.LeaveFadeOut)에 멈춤 · 로딩 화면이 다 덮기 전 · 다음 소리와 겹침 0 · 되감기/클릭 소리 하나 (12/3)
///   + 결과에는 미리 듣기 · 노래 없음 (옛 SongPreview P4)
///   + 다시 하기 버튼 → 곡 로딩 → 인게임: 단계 순서 · 바늘 · 로딩 중 키 무시 (옛 SongLoading L2, SongLoadingPlayTests.FollowSongLoading · CheckSteps)
///   + ESC → 곡 선택: 미리 듣기 시작 확인 (옛 SongPreview P4), 곡 선택 → 일반 로딩 → 타이틀: 미리 듣기 0.2~0.5초에 멈춤 · 덮인 동안 0프레임 (옛 SongPreview P4 뒤)
/// 곡 선택 → 곡 로딩의 미리 듣기 비교(옛 B3)는 SongLoadingPlayTests.L1로 옮겼다.
/// </summary>
[PlayerDataGuard]
public class BgmPlayTests
{
    private bool savedSkip;
    private float savedMaster, savedMusic;

    private static SoundManager Sound => GameManager.Sound;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedSkip = GameSceneManager.SkipLoadingOverlayForTests;
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading) yield return null;
        savedMaster = Sound.MasterVolume;
        savedMusic = Sound.MusicVolume;
        Sound.MasterVolume = 1f;
        Sound.MusicVolume = 1f;
        Sound.StopBgm(0f);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        GameSceneManager.SkipLoadingOverlayForTests = savedSkip;
        if (SoundManager.HasInstance)
        {
            Sound.MasterVolume = savedMaster;
            Sound.MusicVolume = savedMusic;
        }
        foreach (InputDevice device in InputSystem.devices)
            if (device is Mouse && !device.enabled) InputSystem.EnableDevice(device);
        yield return new ExitPlayMode();
    }

    // ───── B1 타이틀 ─────

    [UnityTest]
    public IEnumerator B1_Title_FadeVolumeLoopSeam_LeaveToSongSelect_EditorToSongSelect()
    {
        StringBuilder log = new StringBuilder("[BgmPlayTest] B1 타이틀\n");
        StringBuilder previewLog = new StringBuilder("[BgmPlayTest] B1 곡 선택에 들어갈 때 미리 듣기 (옛 SongPreview P3 · P5)\n" + EnterHeader);
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Title, null));
        yield return WaitEntered(GameConstants.Scenes.Title);
        Assert.IsFalse(Sound.IsPreviewSourcePlaying || Sound.IsMusicSourcePlaying, "[P3 타이틀] 타이틀에는 소리 없음");
        float fadeTime = -1f;
        yield return MeasureFadeIn(Sound.TitleBgmClip, t => fadeTime = t);
        log.Append($"페이드 인 {fadeTime:0.000}초\n");
        Assert.That(fadeTime, Is.InRange(0.25f, 0.45f), "페이드 인 약 0.3초");
        int a = Sound.BgmActiveIndex;
        Assert.AreEqual(0.6f, Sound.BgmSourceVolume(a), 1e-4f, "음량 = 메인 1 × 음악 1 × 0.6");
        Assert.AreEqual(0f, Sound.BgmSourceVolume(1 - a), "다른 소스 0");
        Assert.IsFalse(Sound.IsBgmSourcePlaying(1 - a));

        // 음악 · 메인 음량 바로 반영
        Sound.MusicVolume = 0.5f;
        Assert.AreEqual(0.3f, Sound.BgmSourceVolume(a), 1e-4f, "음악 0.5");
        Sound.MasterVolume = 0.5f;
        Assert.AreEqual(0.15f, Sound.BgmSourceVolume(a), 1e-4f, "메인 0.5 · 음악 0.5");
        log.Append($"음량: 1·1 → 0.600, 음악 0.5 → 0.300, 메인 0.5 → {Sound.BgmSourceVolume(a):0.000}\n");
        Sound.MasterVolume = 1f;
        Sound.MusicVolume = 1f;

        // 같은 곡 PlayBgm: 위치 유지
        yield return WaitRealtime(0.3f);
        double before = Sound.BgmSourcePosition(a);
        Sound.PlayBgm(Sound.TitleBgmClip, GameConstants.Bgm.FadeIn);
        yield return null;
        Assert.AreEqual(a, Sound.BgmActiveIndex);
        Assert.GreaterOrEqual(Sound.BgmSourcePosition(a), before, "다시 시작하지 않음");
        Assert.AreEqual(1f, Sound.BgmFade, "음량 그대로");
        log.Append($"같은 곡 PlayBgm: 위치 {before:0.000} → {Sound.BgmSourcePosition(a):0.000}초\n");

        // 반복 이음매: 곡 끝 2.2초 전으로 옮겨 2.8초 관찰
        AudioClip clip = Sound.TitleBgmClip;
        int loops = Sound.BgmLoopCount;
        Sound.BgmSource(a).timeSamples = (int)((clip.length - 2.2f) * clip.frequency);
        log.Append("| t | 소스0 음량 | 소스0 위치 | 소스1 음량 | 소스1 위치 | 등전력 |\n|---|---|---|---|---|---|\n");
        float start = Time.unscaledTime;
        float nextRow = 0f;
        float minPower = 9f, maxPower = 0f;
        float loopAt = -1f;
        while (Time.unscaledTime - start < 2.8f)
        {
            float t = Time.unscaledTime - start;
            float v0 = Sound.BgmSourceVolume(0) / GameConstants.Bgm.Volume, v1 = Sound.BgmSourceVolume(1) / GameConstants.Bgm.Volume;
            float power = v0 * v0 + v1 * v1;
            if (loopAt < 0f && Sound.BgmLoopCount > loops) loopAt = t;
            minPower = Mathf.Min(minPower, power);
            maxPower = Mathf.Max(maxPower, power);
            if (t >= nextRow)
            {
                log.Append($"| {t:0.00} | {Sound.BgmSourceVolume(0):0.000} | {Sound.BgmSourcePosition(0):0.000} | {Sound.BgmSourceVolume(1):0.000} | {Sound.BgmSourcePosition(1):0.000} | {power:0.000} |\n");
                nextRow += 0.25f;
            }
            yield return null;
        }
        float observed = Time.unscaledTime - start;
        log.Append($"반복 {Sound.BgmLoopCount - loops}회 ({loopAt:0.000}초, 곡 끝 2.2초 전부터 → 표 0.2초), 소스 {a} → {Sound.BgmActiveIndex}, 앞 소스 재생 {Sound.IsBgmSourcePlaying(a)}, " +
                   $"새 소스 위치 {Sound.BgmSourcePosition(1 - a):0.000}초 (반복 뒤 {observed - loopAt:0.000}초), 등전력 {minPower:0.000} ~ {maxPower:0.000}\n");
        Assert.AreEqual(1, Sound.BgmLoopCount - loops, "반복 1회");
        Assert.AreEqual(1 - a, Sound.BgmActiveIndex, "소스 교대");
        Assert.IsFalse(Sound.IsBgmSourcePlaying(a), "앞 소스 정지");
        Assert.IsTrue(Sound.IsBgmSourcePlaying(1 - a));
        Assert.That(loopAt, Is.InRange(0.15f, 0.3f), "곡 끝 2초 전에 반복 시작");
        Assert.AreEqual(observed - loopAt, Sound.BgmSourcePosition(1 - a), 0.15, "새 소스는 반복 시각에 처음부터");
        Assert.That(minPower, Is.InRange(0.98f, 1.02f), "등전력 최소");
        Assert.That(maxPower, Is.InRange(0.98f, 1.02f), "등전력 최대");

        // 일반 로딩 → 곡 선택 (플레이 · 에디터 버튼): 누른 프레임에 줄이기 시작해 입력 뒤 약 0.3초에 멈춤 (12/3)
        // 플레이 버튼은 같은 전환에서 곡 선택에 들어갈 때 미리 듣기 시작도 같이 본다 (옛 SongPreview P3 앞)
        GameManager.PlayerData.LastSelection.official.songId = TestCharts.OfficialSongId;
        GameManager.PlayerData.LastSelection.official.chartId = TestCharts.OfficialChartId;
        foreach (string button in new[] { "OnClickPlay", "OnClickEditor" })
        {
            if (button != "OnClickPlay")
            {
                GameSceneManager.SkipLoadingOverlayForTests = true;
                Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Title, null));
                yield return WaitEntered(GameConstants.Scenes.Title);
                yield return WaitRealtime(0.5f);
                Assert.AreSame(Sound.TitleBgmClip, Sound.BgmClip);
            }
            Assert.IsFalse(Sound.IsBgmFadingOut);
            GameSceneManager.SkipLoadingOverlayForTests = false;
            LeaveWatch watch = new LeaveWatch();
            watch.Begin(false);
            Call(Object.FindFirstObjectByType<Canvas_Title>(), button);
            Assert.IsTrue(GameManager.Scene.IsGeneralLoading, $"{button}: 일반 로딩 시작");
            Assert.IsTrue(Sound.IsBgmFadingOut, $"{button}: 누른 프레임에 BGM 줄이기 시작");
            watch.TakeSounds();
            string path = button == "OnClickPlay" ? "타이틀 플레이 → 일반 로딩 → 곡 선택" : "타이틀 에디터 → 일반 로딩 → 곡 선택";
            if (button == "OnClickPlay")
            {
                LoadingWatch enter = new LoadingWatch();
                yield return Parallel(WatchLeave(GameConstants.Scenes.SongSelect, watch, false), WatchLoading(GameConstants.Scenes.SongSelect, enter));
                CheckPreviewEntered("[P3] 타이틀 → 곡 선택", enter, previewLog);
                Assert.AreEqual(0, enter.PreviewFrames, "[P3] 타이틀 → 곡 선택: 로딩 중 미리 듣기 프레임");
                Assert.AreEqual(0, enter.MusicFrames, "[P3] 타이틀 → 곡 선택: 로딩 중 노래 프레임");
            }
            else
            {
                yield return WatchLeave(GameConstants.Scenes.SongSelect, watch, false);
            }
            log.Append(watch.Row(path));
            Assert.That(watch.FadeStartAt, Is.InRange(0f, 0.05f), $"{path}: 누른 순간 줄이기 시작");
            Assert.That(watch.StoppedAt, Is.InRange(GameConstants.Bgm.LeaveFadeOut - 0.05f, GameConstants.Bgm.LeaveFadeOut + 0.15f), $"{path}: 입력 뒤 약 0.3초에 멈춤");
            Assert.Greater(watch.CoveredAt, watch.StoppedAt, $"{path}: 로딩 화면이 다 덮기 전에 멈춤");
            Assert.AreEqual(0, watch.OverlapFrames, $"{path}: BGM + 미리 듣기 겹침");
            Assert.AreEqual(0, watch.BgmFramesAfterEnter, $"{path}: 곡 선택에 BGM");
            if (button == "OnClickPlay") Assert.IsTrue(watch.OtherSeen, $"{path}: 곡 선택 미리 듣기 시작");
        }

        // 에디터(재생 중) → 일반 로딩 → 곡 선택 (옛 SongPreview P5)
        const string P5 = "[P5 에디터 → 곡 선택] ";
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Editor, new EditorEntryData { songId = TestCharts.OfficialSongId, chartName = "미리 듣기 확인", level = 1 }), P5 + "에디터 불러오기");
        yield return WaitEntered(GameConstants.Scenes.Editor);
        EditorScene editor = Object.FindFirstObjectByType<EditorScene>();
        yield return PlayTestUtil.WaitUntil(() => Get<bool>(editor, "isReady"), 20f, P5 + "에디터 준비");
        // 에디터에서 곡을 재생하다가 나간다
        Get<EditorPlayback>(editor, "playback").Play();
        yield return WaitRealtime(0.4f);
        Assert.IsTrue(Sound.IsMusicSourcePlaying, P5 + "에디터 재생 중");
        GameSceneManager.SkipLoadingOverlayForTests = false;
        Call(editor, "ExitToSongSelect");
        Assert.IsTrue(GameManager.Scene.IsGeneralLoading, P5 + "일반 로딩 시작");
        LoadingWatch fromEditor = new LoadingWatch();
        yield return WatchLoading(GameConstants.Scenes.SongSelect, fromEditor);
        CheckPreviewEntered("[P5] 에디터(재생 중) → 곡 선택", fromEditor, previewLog);
        Assert.AreEqual(0, fromEditor.PreviewFrames, P5 + "로딩 중 미리 듣기 프레임");
        Assert.AreEqual(0, fromEditor.MusicFrames, P5 + "로딩 동안 에디터 노래가 남지 않음");
        Debug.Log(log.ToString());
        Debug.Log(previewLog.ToString());
    }

    // ───── B2 결과 ─────

    /// <summary>결과에서 떠나는 입력 종류</summary>
    private enum ResultLeave { RetryF5, RetryButton, ReturnEnter, ReturnEsc }

    [UnityTest]
    public IEnumerator B2_Result_FadeIn_RetryReturn_FadeOutOnPress_SongLoading_PreviewToTitle()
    {
        StringBuilder log = new StringBuilder("[BgmPlayTest] B2 결과 (테스트 플레이 결과) — 시각은 입력 기준 초\n");
        StringBuilder previewLog = new StringBuilder("[BgmPlayTest] B2 결과 → 곡 선택 → 타이틀 미리 듣기 (옛 SongPreview P4)\n" + EnterHeader);
        StringBuilder loadingLog = new StringBuilder($"[BgmPlayTest] B2 결과 다시 하기 버튼 → 곡 로딩 → 인게임 (옛 SongLoading L2, 재생 배율 x{TestSpeed.CurrentRate})\n");
        InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSettings.BackgroundBehavior savedBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        try
        {
            bool fadeInChecked = false;
            foreach (ResultLeave kind in new[] { ResultLeave.RetryF5, ResultLeave.RetryButton, ResultLeave.ReturnEnter, ResultLeave.ReturnEsc })
            {
                GameSceneManager.SkipLoadingOverlayForTests = true;
                Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Result, Result()));
                if (!fadeInChecked)
                {
                    float fadeTime = -1f;
                    yield return MeasureFadeIn(Sound.ResultBgmClip, t => fadeTime = t);
                    log.Append($"페이드 인 {fadeTime:0.000}초 (0부터)\n");
                    Assert.That(fadeTime, Is.InRange(0.25f, 0.45f), "결과 BGM 페이드 인");
                    Assert.AreEqual(0.6f, Sound.BgmSourceVolume(Sound.BgmActiveIndex), 1e-4f);
                    fadeInChecked = true;
                }
                yield return WaitEntered(GameConstants.Scenes.Result);
                if (kind == ResultLeave.RetryF5)
                    Assert.IsFalse(Sound.IsPreviewSourcePlaying || Sound.IsMusicSourcePlaying, "[P4 결과] 결과에는 소리 없음");
                yield return WaitRealtime(0.5f);
                Assert.AreSame(Sound.ResultBgmClip, Sound.BgmClip);
                Assert.IsFalse(Sound.IsBgmFadingOut);
                GameSceneManager.SkipLoadingOverlayForTests = false;

                ResultScene scene = Object.FindFirstObjectByType<ResultScene>();
                GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                bool isRetry = kind == ResultLeave.RetryF5 || kind == ResultLeave.RetryButton;
                LeaveWatch w = new LeaveWatch();
                w.Begin(false);
                switch (kind)
                {
                    case ResultLeave.RetryF5: Press(Key.F5); break;
                    case ResultLeave.RetryButton: Get<UnityEngine.UI.Button>(scene.Canvas, "retryButton").onClick.Invoke(); break;
                    case ResultLeave.ReturnEnter: Press(Key.Enter); break;
                    case ResultLeave.ReturnEsc: scene.OnBack(); break;
                }
                // 누른 그 프레임: 로딩 시작 · BGM 줄이기 시작 · 소리
                Assert.IsTrue(isRetry ? GameManager.Scene.IsSongLoading : GameManager.Scene.IsGeneralLoading, $"{kind}: 로딩 시작");
                Assert.IsTrue(Sound.IsBgmFadingOut, $"{kind}: 누른 프레임에 BGM 줄이기 시작");
                w.TakeSounds();
                ReleaseAll();
                Assert.AreEqual(isRetry ? 1 : 0, w.Retry, $"{kind}: 되감기 소리");
                Assert.AreEqual(isRetry ? 0 : 1, w.Click, $"{kind}: 클릭 소리");
                // 로딩 중 한 번 더 눌러도 (실패) 그대로
                if (kind == ResultLeave.RetryF5) { Press(Key.F5); ReleaseAll(); }

                string toScene = isRetry ? GameConstants.Scenes.InGame : GameConstants.Scenes.SongSelect;
                LoadingWatch enter = null;
                if (kind == ResultLeave.RetryButton)
                {
                    // 옛 SongLoading L2: 같은 전환에서 곡 로딩 단계 · 바늘 · 로딩 중 키 무시를 같이 본다
                    yield return Parallel(WatchLeave(toScene, w, true), SongLoadingPlayTests.FollowSongLoading(GameConstants.Scenes.Result, selected, loadingLog));
                    SongLoadingPlayTests.CheckSteps(GameConstants.Scenes.Result, loadingLog);
                }
                else if (kind == ResultLeave.ReturnEsc)
                {
                    // 옛 SongPreview P4: 결과 → 일반 로딩 → 곡 선택에 들어갈 때 미리 듣기
                    enter = new LoadingWatch();
                    yield return Parallel(WatchLeave(toScene, w, false), WatchLoading(toScene, enter));
                }
                else
                {
                    yield return WatchLeave(toScene, w, isRetry);
                }
                string path = kind switch
                {
                    ResultLeave.RetryF5 => "결과 F5 다시 하기",
                    ResultLeave.RetryButton => "결과 다시 하기 버튼",
                    ResultLeave.ReturnEnter => "결과 돌아가기 Enter",
                    _ => "결과 돌아가기 ESC"
                };
                log.Append(w.Row(path));
                Assert.That(w.FadeStartAt, Is.InRange(0f, 0.05f), $"{path}: 누른 순간 줄이기 시작");
                Assert.That(w.StoppedAt, Is.InRange(GameConstants.Bgm.LeaveFadeOut - 0.05f, GameConstants.Bgm.LeaveFadeOut + 0.15f), $"{path}: 입력 뒤 약 0.3초에 멈춤");
                Assert.Greater(w.CoveredAt, w.StoppedAt, $"{path}: 로딩 화면이 다 덮기 전에 멈춤");
                Assert.AreEqual(0, w.OverlapFrames, $"{path}: BGM + 다음 소리 겹침");
                Assert.AreEqual(0, w.BgmFramesAfterEnter, $"{path}: 다음 씬에 BGM");
                Assert.IsTrue(w.OtherSeen, $"{path}: 다음 소리 시작");
                Assert.AreEqual(isRetry ? 1 : 0, w.RetryTotal, $"{path}: 되감기 소리 합계 (로딩 중 F5 포함)");

                if (enter != null)
                {
                    const string P4 = "[P4 곡 선택 → 타이틀] ";
                    CheckPreviewEntered("[P4] 결과 → 곡 선택", enter, previewLog);
                    Assert.AreEqual(0, enter.PreviewFrames, "[P4] 결과 → 곡 선택: 로딩 중 미리 듣기 프레임");

                    // 곡 선택 → 일반 로딩 → 타이틀: 미리 듣기는 0.2~0.5초에 멈추고 덮인 동안 0프레임
                    yield return WaitRealtime(0.6f);
                    Object.FindFirstObjectByType<Canvas_SongSelect>().ExitToTitle();
                    LoadingWatch leave = new LoadingWatch();
                    yield return WatchLoading(GameConstants.Scenes.Title, leave);
                    previewLog.Append($"곡 선택 → 일반 로딩 → 타이틀: 미리 듣기 멈춤 {leave.PreviewStoppedAt:0.000}초, 로드 시작 뒤 {leave.CoveredPreviewFrames}프레임\n");
                    Assert.That(leave.PreviewStoppedAt, Is.InRange(0.2f, 0.5f), P4 + "미리 듣기 멈춤 시각");
                    Assert.AreEqual(0, leave.CoveredPreviewFrames, P4 + "로딩 화면이 덮은 동안 미리 듣기 프레임");
                }
            }
            Debug.Log(log.ToString());
            Debug.Log(loadingLog.ToString());
            Debug.Log(previewLog.ToString());
        }
        finally
        {
            ReleaseAll();
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
            InputSystem.settings.backgroundBehavior = savedBackground;
        }
    }

    // ───── 도우미 ─────

    /// <summary>테스트 플레이 결과 (연출 없음 · 기록 안 함). 다시 하기는 Critical Velocity NORMAL 보통 플레이(곡 로딩), 돌아갈 곳은 곡 선택</summary>
    private static ResultData Result()
    {
        ResultData r = ResultData.FromScore(new ScoreCalculator(1));
        r.songId = TestCharts.OfficialSongId;
        r.songTitle = "Critical Velocity";
        r.chartType = ChartType.Official;
        r.difficulty = GameConstants.Chart.DifficultyNormal;
        r.level = 7;
        r.isTestPlay = true;
        r.retryEntry = InGameLauncher.CreateNormalEntry(TestCharts.OfficialSongId, TestCharts.OfficialChartId, ChartType.Official, 1f);
        r.returnTarget = new ResultReturnTarget
        {
            sceneName = GameConstants.Scenes.SongSelect,
            sceneData = new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Official, chartId = TestCharts.OfficialChartId },
            buttonLabel = GameConstants.Play.ReturnToSongSelectLabel
        };
        return r;
    }

    /// <summary>clip BGM이 시작한 프레임부터 페이드 계수가 1이 될 때까지 걸린 시간 (시작 프레임 페이드는 0.2 아래여야 함)</summary>
    private static IEnumerator MeasureFadeIn(AudioClip clip, System.Action<float> done)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (Sound.BgmClip != clip)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "BGM 시작 대기 시간 초과");
            yield return null;
        }
        Assert.Less(Sound.BgmFade, 0.2f, "0 근처에서 시작");
        float started = Time.unscaledTime;
        while (Sound.BgmFade < 1f)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "페이드 인 대기 시간 초과");
            yield return null;
        }
        done(Time.unscaledTime - started);
    }

    /// <summary>씬 로딩이 끝나고 OnEnter까지 마칠 때까지 (PlayTestUtil.WaitScene과 달리 뒤 두 프레임을 기다리지 않는다: 페이드 인 시작을 재야 해서)</summary>
    private static IEnumerator WaitEntered(string sceneName)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName || GameManager.Scene.Current == null || !GameManager.Scene.Current.IsEntered)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, sceneName + " 대기 시간 초과");
            yield return null;
        }
    }
}
