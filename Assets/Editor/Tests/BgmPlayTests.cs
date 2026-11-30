using System.Collections;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// 타이틀 · 결과 BGM (11/30) 실제 씬 확인 (EnterPlayMode, SongPreviewPlayTests 방식). BGM 시간은 재생 배율과 상관없는 실제 시간이다.
/// 들어가기 전 StopBgm(0), 음량 · 마지막 선택은 끝나면 되돌린다.
/// - B1 타이틀: 페이드 인 약 0.3초 · 음량 = 0.6 · 음악 · 메인 음량 바로 반영 · 같은 곡 PlayBgm은 위치 유지 ·
///   반복 이음매(곡 끝 2.2초 전으로 옮겨 2.8초 관찰: 반복 1회 · 소스 교대 · 앞 소스 정지 · 등전력) · 일반 로딩 → 곡 선택 (OnExit 뒤 0.3 ~ 0.8초에 멈춤, 미리 듣기와 겹침 0)
/// - B2 결과(테스트 플레이 결과): 페이드 인으로 시작 · 다시 하기(곡 로딩) → 인게임 노래와 겹침 0 · 결과 → 일반 로딩 → 곡 선택 미리 듣기와 겹침 0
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

        // 일반 로딩 → 곡 선택
        GameManager.PlayerData.LastSelection.official.songId = TestCharts.OfficialSongId;
        GameManager.PlayerData.LastSelection.official.chartId = TestCharts.OfficialChartId;
        GameSceneManager.SkipLoadingOverlayForTests = false;
        Call(Object.FindFirstObjectByType<Canvas_Title>(), "OnClickPlay");
        Assert.IsTrue(GameManager.Scene.IsLoading, "일반 로딩 시작");
        LeaveWatch watch = new LeaveWatch();
        yield return Watch(GameConstants.Scenes.SongSelect, watch, false);
        log.Append(watch.Row("타이틀 → 일반 로딩 → 곡 선택"));
        Assert.That(watch.StoppedAfterExit, Is.InRange(0.3f, 0.8f), "OnExit 뒤 0.3 ~ 0.8초에 멈춤");
        Assert.IsTrue(watch.ExitWhileCovered, "OnExit는 로딩 화면이 다 덮은 뒤");
        Assert.AreEqual(0, watch.OverlapFrames, "BGM + 미리 듣기 겹침");
        Assert.AreEqual(0, watch.BgmFramesAfterEnter, "곡 선택에 BGM");
        Assert.IsTrue(watch.OtherSeen, "곡 선택 미리 듣기 시작");
        Debug.Log(log.ToString());
    }

    // ───── B2 결과 ─────

    [UnityTest]
    public IEnumerator B2_Result_FadeIn_Retry_Return()
    {
        StringBuilder log = new StringBuilder("[BgmPlayTest] B2 결과 (테스트 플레이 결과)\n");
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Result, Result()));
        float fadeTime = -1f;
        yield return MeasureFadeIn(Sound.ResultBgmClip, t => fadeTime = t);
        log.Append($"페이드 인 {fadeTime:0.000}초 (0부터)\n");
        Assert.That(fadeTime, Is.InRange(0.25f, 0.45f), "결과 BGM 페이드 인");
        Assert.AreEqual(0.6f, Sound.BgmSourceVolume(Sound.BgmActiveIndex), 1e-4f);

        // 다시 하기 → 곡 로딩 → 인게임: 노래와 겹침 0
        GameSceneManager.SkipLoadingOverlayForTests = false;
        Call(Object.FindFirstObjectByType<ResultScene>(), "Retry");
        Assert.IsTrue(GameManager.Scene.IsSongLoading, "곡 로딩 시작");
        LeaveWatch retry = new LeaveWatch();
        yield return Watch(GameConstants.Scenes.InGame, retry, true);
        log.Append(retry.Row("결과 → 곡 로딩 → 인게임"));
        Assert.That(retry.StoppedAfterExit, Is.InRange(0.3f, 0.8f));
        Assert.IsTrue(retry.ExitWhileCovered);
        Assert.AreEqual(0, retry.OverlapFrames, "BGM + 노래 겹침");
        Assert.AreEqual(0, retry.BgmFramesAfterEnter, "인게임에 BGM");
        Assert.IsTrue(retry.OtherSeen, "인게임 노래 시작");

        // 결과 → 일반 로딩 → 곡 선택: 미리 듣기와 겹침 0
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Result, Result()));
        yield return WaitEntered(GameConstants.Scenes.Result);
        yield return Wait(0.6f);
        Assert.AreSame(Sound.ResultBgmClip, Sound.BgmClip);
        GameSceneManager.SkipLoadingOverlayForTests = false;
        Object.FindFirstObjectByType<ResultScene>().OnBack();
        Assert.IsTrue(GameManager.Scene.IsGeneralLoading, "일반 로딩 시작");
        LeaveWatch back = new LeaveWatch();
        yield return Watch(GameConstants.Scenes.SongSelect, back, false);
        log.Append(back.Row("결과 → 일반 로딩 → 곡 선택"));
        Assert.That(back.StoppedAfterExit, Is.InRange(0.3f, 0.8f));
        Assert.IsTrue(back.ExitWhileCovered);
        Assert.AreEqual(0, back.OverlapFrames, "BGM + 미리 듣기 겹침");
        Assert.AreEqual(0, back.BgmFramesAfterEnter);
        Assert.IsTrue(back.OtherSeen, "곡 선택 미리 듣기 시작");
        Debug.Log(log.ToString());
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

        public string Row(string path) =>
            $"{path}: OnExit(줄이기 시작) {ExitAt:0.000}초 · BGM 멈춤 {StoppedAt:0.000}초 (OnExit 뒤 {StoppedAfterExit:0.000}초) · 들어감 {EnteredAt:0.000}초 · 다음 소리 {OtherAt:0.000}초 · 겹침 {OverlapFrames}프레임 · 들어간 뒤 BGM {BgmFramesAfterEnter}프레임\n";
    }

    private static bool BgmSounding => Sound.IsBgmSourcePlaying(0) || Sound.IsBgmSourcePlaying(1);

    /// <summary>로딩 시작부터 다음 씬에 들어가 다음 소리(미리 듣기 / 노래)가 0.5초 날 때까지 본다 (시각은 로딩 시작 기준)</summary>
    private static IEnumerator Watch(string toScene, LeaveWatch w, bool music)
    {
        float origin = Time.unscaledTime;
        float deadline = Time.realtimeSinceStartup + 25f;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, toScene + " 대기 시간 초과");
            float t = Time.unscaledTime - origin;
            bool bgm = BgmSounding;
            bool other = music ? Sound.IsMusicSourcePlaying : Sound.IsPreviewSourcePlaying;
            if (w.ExitAt < 0f && Sound.IsBgmPlaying && Sound.BgmFade < 1f)
            {
                w.ExitAt = t;
                foreach (LoadingStep step in GameManager.Scene.LoadingSteps) w.ExitWhileCovered |= step.Name.Contains("OnExit");
            }
            if (w.StoppedAt < 0f && !bgm && !Sound.IsBgmPlaying) w.StoppedAt = t;
            if (bgm && other) w.OverlapFrames++;
            SceneBase current = GameManager.Scene.Current;
            bool entered = !GameManager.Scene.IsLoading && current != null && current.IsEntered && current.gameObject.scene.name == toScene;
            if (entered)
            {
                if (w.EnteredAt < 0f) w.EnteredAt = t;
                if (bgm) w.BgmFramesAfterEnter++;
                if (other && w.OtherAt < 0f) { w.OtherAt = t; w.OtherSeen = true; }
                if (w.OtherAt >= 0f && t - w.OtherAt > 0.5f) yield break;
            }
            yield return null;
        }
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

    private static void Call(object target, string method, params object[] args)
    {
        MethodInfo info = target.GetType().GetMethod(method, Private);
        Assert.IsNotNull(info, method);
        info.Invoke(target, args);
    }
}
