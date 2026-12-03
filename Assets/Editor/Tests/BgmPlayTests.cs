using System.Collections;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// 타이틀 · 결과 BGM (11/30) 실제 씬 확인 (EnterPlayMode, SongPreviewPlayTests 방식). BGM 시간은 재생 배율과 상관없는 실제 시간이다.
/// 들어가기 전 StopBgm(0), 음량 · 마지막 선택은 끝나면 되돌린다.
/// - B1 타이틀: 페이드 인 약 0.3초 · 음량 = 0.6 · 음악 · 메인 음량 바로 반영 · 같은 곡 PlayBgm은 위치 유지 ·
///   반복 이음매(곡 끝 2.2초 전으로 옮겨 2.8초 관찰: 반복 1회 · 소스 교대 · 앞 소스 정지 · 등전력) ·
///   플레이 · 에디터 버튼 → 일반 로딩 → 곡 선택 (누른 프레임에 줄이기 시작, 입력 뒤 약 0.3초에 멈춤 · 로딩 화면이 다 덮기 전, 미리 듣기와 겹침 0)
/// - B2 결과(테스트 플레이 결과): 페이드 인으로 시작 · F5 다시 하기 · 다시 하기 버튼(곡 로딩) · 돌아가기 Enter · ESC(일반 로딩) 모두
///   누른 프레임에 줄이기 시작해 입력 뒤 약 0.3초(Bgm.LeaveFadeOut)에 멈춤 · 로딩 화면이 다 덮기 전 · 다음 소리와 겹침 0 · 되감기/클릭 소리 하나 (12/3)
/// - B3 비교: 곡 선택 → 곡 로딩의 미리 듣기 (누른 순간 SongPreview.LeaveFadeOut)
/// </summary>
public class BgmPlayTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private bool savedSkip;
    private LastSelectionSaveData savedSelection;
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
        savedSelection = GameManager.PlayerData.LastSelection.Clone();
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
        if (PlayerDataManager.HasInstance)
        {
            Sound.MasterVolume = savedMaster;
            Sound.MusicVolume = savedMusic;
            GameManager.PlayerData.LastSelection.CopyFrom(savedSelection);
            GameManager.PlayerData.Save();
        }
        foreach (InputDevice device in InputSystem.devices)
            if (device is Mouse && !device.enabled) InputSystem.EnableDevice(device);
        yield return new ExitPlayMode();
    }

    // ───── B1 타이틀 ─────

    [UnityTest]
    public IEnumerator B1_Title_FadeVolumeLoopSeam_LeaveToSongSelect()
    {
        StringBuilder log = new StringBuilder("[BgmPlayTest] B1 타이틀\n");
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Title, null));
        yield return WaitEntered(GameConstants.Scenes.Title);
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
        yield return Wait(0.3f);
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
        GameManager.PlayerData.LastSelection.official.songId = TestCharts.OfficialSongId;
        GameManager.PlayerData.LastSelection.official.chartId = TestCharts.OfficialChartId;
        foreach (string button in new[] { "OnClickPlay", "OnClickEditor" })
        {
            if (button != "OnClickPlay")
            {
                GameSceneManager.SkipLoadingOverlayForTests = true;
                Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Title, null));
                yield return WaitEntered(GameConstants.Scenes.Title);
                yield return Wait(0.5f);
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
            yield return Watch(GameConstants.Scenes.SongSelect, watch, false);
            string path = button == "OnClickPlay" ? "타이틀 플레이 → 일반 로딩 → 곡 선택" : "타이틀 에디터 → 일반 로딩 → 곡 선택";
            log.Append(watch.Row(path));
            Assert.That(watch.FadeStartAt, Is.InRange(0f, 0.05f), $"{path}: 누른 순간 줄이기 시작");
            Assert.That(watch.StoppedAt, Is.InRange(GameConstants.Bgm.LeaveFadeOut - 0.05f, GameConstants.Bgm.LeaveFadeOut + 0.15f), $"{path}: 입력 뒤 약 0.3초에 멈춤");
            Assert.Greater(watch.CoveredAt, watch.StoppedAt, $"{path}: 로딩 화면이 다 덮기 전에 멈춤");
            Assert.AreEqual(0, watch.OverlapFrames, $"{path}: BGM + 미리 듣기 겹침");
            Assert.AreEqual(0, watch.BgmFramesAfterEnter, $"{path}: 곡 선택에 BGM");
            if (button == "OnClickPlay") Assert.IsTrue(watch.OtherSeen, $"{path}: 곡 선택 미리 듣기 시작");
        }
        Debug.Log(log.ToString());
    }

    // ───── B2 결과 · B3 곡 선택 (비교) ─────

    /// <summary>결과에서 떠나는 입력 종류</summary>
    private enum ResultLeave { RetryF5, RetryButton, ReturnEnter, ReturnEsc }

    [UnityTest]
    public IEnumerator B2_Result_FadeIn_RetryReturn_FadeOutOnPress()
    {
        StringBuilder log = new StringBuilder("[BgmPlayTest] B2 결과 (테스트 플레이 결과) — 시각은 입력 기준 초\n");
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
                yield return Wait(0.5f);
                Assert.AreSame(Sound.ResultBgmClip, Sound.BgmClip);
                Assert.IsFalse(Sound.IsBgmFadingOut);
                GameSceneManager.SkipLoadingOverlayForTests = false;

                ResultScene scene = Object.FindFirstObjectByType<ResultScene>();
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
                Release();
                Assert.AreEqual(isRetry ? 1 : 0, w.Retry, $"{kind}: 되감기 소리");
                Assert.AreEqual(isRetry ? 0 : 1, w.Click, $"{kind}: 클릭 소리");
                // 로딩 중 한 번 더 눌러도 (실패) 그대로
                if (kind == ResultLeave.RetryF5) { Press(Key.F5); Release(); }

                yield return Watch(isRetry ? GameConstants.Scenes.InGame : GameConstants.Scenes.SongSelect, w, isRetry);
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
            }
            Debug.Log(log.ToString());
        }
        finally
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
            InputSystem.settings.backgroundBehavior = savedBackground;
        }
    }

    [UnityTest]
    public IEnumerator B3_SongSelect_StartGame_PreviewFadeOnPress_Compare()
    {
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.SongSelect,
            new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Official, chartId = TestCharts.OfficialChartId }));
        yield return WaitEntered(GameConstants.Scenes.SongSelect);
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!Sound.IsPreviewSourcePlaying || Sound.PreviewFade < 1f)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "미리 듣기 대기 시간 초과");
            yield return null;
        }
        yield return Wait(0.3f);
        GameSceneManager.SkipLoadingOverlayForTests = false;

        LeaveWatch w = new LeaveWatch();
        w.Begin(true);
        Call(Object.FindFirstObjectByType<Canvas_SongSelect>(), "StartGame");
        Assert.IsTrue(GameManager.Scene.IsSongLoading, "곡 로딩 시작");
        w.TakeSounds();
        yield return Watch(GameConstants.Scenes.InGame, w, true);
        Debug.Log("[BgmPlayTest] B3 비교 — 시각은 입력 기준 초\n" + w.Row("곡 선택 → 곡 로딩 (미리 듣기)"));
        Assert.That(w.FadeStartAt, Is.InRange(0f, 0.05f), "누른 순간 미리 듣기 줄이기 시작");
        Assert.Greater(w.CoveredAt, w.StoppedAt, "로딩 화면이 다 덮기 전에 멈춤");
        Assert.AreEqual(0, w.OverlapFrames);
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

    private class LeaveWatch
    {
        public float ExitAt = -1f;
        public float StoppedAt = -1f;
        public bool ExitWhileCovered;
        public int OverlapFrames;
        public int BgmFramesAfterEnter;
        public bool OtherSeen;
        public float EnteredAt = -1f;
        public float OtherAt = -1f;
        public float StoppedAfterExit => StoppedAt - ExitAt;

        /// <summary>떠나는 소리가 미리 듣기면 true (곡 선택 비교), 아니면 BGM</summary>
        public bool Preview;
        /// <summary>떠나는 소리를 줄이기 시작한 시각 · 로딩 화면이 다 덮은 시각(OnExit 단계가 생긴 프레임)</summary>
        public float FadeStartAt = -1f;
        public float CoveredAt = -1f;
        /// <summary>입력 기준 시각 (Begin 때 unscaled)</summary>
        public float Origin = -1f;
        /// <summary>입력한 프레임의 되감기 · 클릭 소리 수, 로딩 끝까지 되감기 합계</summary>
        public int Retry, Click, RetryTotal;
        public float StartVolume;
        public readonly StringBuilder Volumes = new StringBuilder();
        private int retry0, click0, start0;

        /// <summary>입력 직전: 기준 시각 · 소리 카운터 · 시작 음량</summary>
        public void Begin(bool preview)
        {
            Preview = preview;
            Origin = Time.unscaledTime;
            retry0 = Sound.RetryPlayCount;
            start0 = Sound.SongSelectStartPlayCount;
            click0 = Sound.UiClickPlayCount;
            StartVolume = LeavingVolume;
        }

        /// <summary>입력한 프레임의 소리 수 (되감기 = 다시 하기 + 곡 선택 시작)</summary>
        public void TakeSounds()
        {
            Retry = Sound.RetryPlayCount - retry0 + Sound.SongSelectStartPlayCount - start0;
            Click = Sound.UiClickPlayCount - click0;
        }

        public float LeavingVolume => Preview ? Sound.PreviewSourceVolume : Mathf.Max(Sound.BgmSourceVolume(0), Sound.BgmSourceVolume(1));
        public bool LeavingSounding => Preview ? Sound.IsPreviewSourcePlaying : BgmSounding;
        public bool LeavingFading => Preview ? LeavingVolume < StartVolume - 1e-3f : Sound.IsBgmFadingOut;

        public string Row(string path) =>
            $"{path}: OnExit(줄이기 시작) {ExitAt:0.000}초 · BGM 멈춤 {StoppedAt:0.000}초 (OnExit 뒤 {StoppedAfterExit:0.000}초) · 들어감 {EnteredAt:0.000}초 · 다음 소리 {OtherAt:0.000}초 · 겹침 {OverlapFrames}프레임 · 들어간 뒤 BGM {BgmFramesAfterEnter}프레임\n" +
            (Origin < 0f ? "" : $"  └ 줄이기 시작 {FadeStartAt:0.000}초 · 멈춤 {StoppedAt:0.000}초 · 로딩 화면 다 덮임 {CoveredAt:0.000}초 · 되감기 {Retry} · 클릭 {Click} (로딩 끝까지 되감기 {RetryTotal}) | 음량(시작 {StartVolume:0.000}) {Volumes}\n");
    }

    private static bool BgmSounding => Sound.IsBgmSourcePlaying(0) || Sound.IsBgmSourcePlaying(1);

    /// <summary>로딩 시작부터 다음 씬에 들어가 다음 소리(미리 듣기 / 노래)가 0.5초 날 때까지 본다 (시각은 로딩 시작 기준)</summary>
    private static IEnumerator Watch(string toScene, LeaveWatch w, bool music)
    {
        float origin = w.Origin >= 0f ? w.Origin : Time.unscaledTime;
        int retry0 = Sound.RetryPlayCount - w.Retry;
        float deadline = Time.realtimeSinceStartup + 25f;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, toScene + " 대기 시간 초과");
            float t = Time.unscaledTime - origin;
            bool bgm = w.Origin >= 0f ? w.LeavingSounding : BgmSounding;
            if (w.Origin >= 0f)
            {
                // 입력 기준: 줄이기 시작 · 다 덮임 · 1.0초까지 프레임마다 음량
                if (w.FadeStartAt < 0f && w.LeavingFading) w.FadeStartAt = t;
                if (w.CoveredAt < 0f)
                    foreach (LoadingStep step in GameManager.Scene.LoadingSteps)
                        if (step.Name.Contains("OnExit")) { w.CoveredAt = t; break; }
                if (t <= 1.0f) w.Volumes.Append($"{t:0.000}={w.LeavingVolume:0.00} ");
                w.RetryTotal = Sound.RetryPlayCount - retry0;
            }
            bool other = music ? Sound.IsMusicSourcePlaying : Sound.IsPreviewSourcePlaying;
            if (w.ExitAt < 0f && (w.Origin >= 0f ? HasStep("OnExit") : Sound.IsBgmPlaying && Sound.BgmFade < 1f))
            {
                w.ExitAt = t;
                foreach (LoadingStep step in GameManager.Scene.LoadingSteps) w.ExitWhileCovered |= step.Name.Contains("OnExit");
            }
            if (w.StoppedAt < 0f && !bgm && (w.Preview || !Sound.IsBgmPlaying)) w.StoppedAt = t;
            if (bgm && other) w.OverlapFrames++;
            SceneBase current = GameManager.Scene.Current;
            bool entered = !GameManager.Scene.IsLoading && current != null && current.IsEntered && current.gameObject.scene.name == toScene;
            if (entered)
            {
                if (w.EnteredAt < 0f) w.EnteredAt = t;
                if (bgm) w.BgmFramesAfterEnter++;
                if (other && w.OtherAt < 0f) { w.OtherAt = t; w.OtherSeen = true; }
                if (w.OtherAt >= 0f && t - w.OtherAt > 0.5f) yield break;
                // 다음 소리가 없는 화면 (나만의 채보 탭에 미리 듣기 곡이 없을 때 등): 들어간 뒤 1.5초 보고 끝
                if (w.OtherAt < 0f && t - w.EnteredAt > 1.5f) yield break;
            }
            yield return null;
        }
    }

    /// <summary>이번 로딩 단계에 name이 들어간 단계가 있으면 true</summary>
    private static bool HasStep(string name)
    {
        foreach (LoadingStep step in GameManager.Scene.LoadingSteps) if (step.Name.Contains(name)) return true;
        return false;
    }

    private static IEnumerator WaitEntered(string sceneName)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName || GameManager.Scene.Current == null || !GameManager.Scene.Current.IsEntered)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, sceneName + " 대기 시간 초과");
            yield return null;
        }
    }

    private static IEnumerator Wait(float seconds)
    {
        float until = Time.unscaledTime + seconds;
        while (Time.unscaledTime < until) yield return null;
    }

    /// <summary>키를 누른 상태로 바로 입력을 처리한다 (액션 콜백이 이 프레임에 불린다)</summary>
    private static void Press(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        InputSystem.Update();
    }

    private static void Release()
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
    }

    private static T Get<T>(object target, string field)
    {
        FieldInfo info = target.GetType().GetField(field, Private);
        Assert.IsNotNull(info, field);
        return (T)info.GetValue(target);
    }

    private static void Call(object target, string method, params object[] args)
    {
        MethodInfo info = target.GetType().GetMethod(method, Private);
        Assert.IsNotNull(info, method);
        info.Invoke(target, args);
    }
}
