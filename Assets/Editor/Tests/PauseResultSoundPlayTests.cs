using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// 일시정지 · 결과 효과음 PlayMode 확인 (11/29, 재생 배율 TestSpeed.PlaybackRate). 채보는 테스트 안에서 만든 작은 채보, 결과는 테스트 안에서 만든 ResultData.
/// 소리 횟수는 SoundManager 카운터(PausePlayCount · RankBadgePlayCount · UiMovePlayCount · UiClickPlayCount)의 증가량.
/// - P1 일시정지: ESC 열기 Pause 1 (노래를 멈춘 프레임과 같음) · 이동 · 클릭 0 / 계속 ESC 클릭 1 · Pause 0 / 카운트다운 중 ESC Pause 1 /
///   계속 버튼 클릭 1 / 창 포커스 잃음 자동 일시정지 Pause 0 / ↓ 이동 1 (끝 0) · 마우스 올림 1 / 설정 버튼 클릭 1 · 설정 ESC 클릭 1 · 선택 복원 0 /
///   재시작 버튼 클릭 1 · 확인 팝업 ESC 클릭 1 · 선택 복원 0 / 개발용 패널 토글 값 변경 이동 1
/// - P2 일시정지할 수 없을 때: F5 다시 하기(암전 · 로딩) 직후 ESC · ALL PERFECT 연출 중 ESC → 팝업 · Pause 0
/// - P3 입장 연출 중 F5: 다시 하기 막힘 → 되감기 소리 0 · 클릭 0
/// - R2 결과 다시 하기 (12/3): F5 · 버튼 → 되감기 소리(RetryPlayCount) 1 · 클릭 0, 이동 중 F5 연타해도 1 / 연출 중 F5는 건너뛰기 소리만 (되감기 0)
/// - R1 결과: 연출 RankStamp 시각에 RankBadge 1 · 연출 끝 뒤 Enter 클릭 1 / 2.0초 건너뛰기 RankBadge 1 · 클릭 0 → ESC 클릭 1 /
///   3.8초(찍힌 뒤) 건너뛰기 RankBadge 0 · 클릭 1 → Enter 클릭 1 · 씬을 떠나도 랭크 소리 이어짐 / 테스트 플레이 결과 RankBadge 0 · Enter 클릭 1
/// </summary>
public class PauseResultSoundPlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;

    private SoundManager sound;
    private int move0, click0, pause0, rank0, retry0;
    private bool savedSkipIntro;
    private bool savedSkipOverlay;
    private bool savedIgnoreFocus;
    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedSkipIntro = ResultScene.SkipResultIntroForTests;
        savedSkipOverlay = GameSceneManager.SkipLoadingOverlayForTests;
        savedIgnoreFocus = InGameScene.IgnoreFocusPauseForTests;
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
        InGameScene.TestNormalChart = null;
        ResultScene.SkipResultIntroForTests = savedSkipIntro;
        GameSceneManager.SkipLoadingOverlayForTests = savedSkipOverlay;
        InGameScene.IgnoreFocusPauseForTests = savedIgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
    }

    // ───── P1 · P2 일시정지 ─────

    [UnityTest]
    public IEnumerator P1_Pause_SoundAndMenuSounds()
    {
        InGameScene.TestNormalChart = Chart(4, 40f); // 노트가 곡 시간 16초 뒤라 도중에 끝나지 않는다
        InGameScene scene = null;
        yield return LoadInGame(s => scene = s);
        Popup_Pause pause = Get<Popup_Pause>(scene, "pausePopup");
        EventSystem es = EventSystem.current;
        yield return WaitRealtime(0.3f);

        // ESC 일시정지: Pause 1, 노래를 멈춘 프레임과 같은 프레임
        Mark();
        scene.OnBack();
        Assert.IsTrue(pause.IsOpen, "ESC → 일시정지 메뉴");
        Assert.IsTrue(sound.IsMusicPaused);
        Assert.AreEqual(sound.LastMusicPauseFrame, sound.LastPausePlayFrame, "노래 정지와 같은 프레임");
        int pausedFrame = sound.LastPausePlayFrame;
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(pause.ResumeButton.gameObject, es.currentSelectedGameObject, "첫 선택 = 계속");
        AssertSounds(0, 0, 1, 0, "ESC 일시정지");

        // 계속 (ESC = OnCancelRequested): 클릭 1 · Pause 0
        Mark();
        pause.OnCancelRequested();
        yield return WaitRealtime(Gap);
        Assert.IsFalse(pause.IsOpen, "계속 → 닫힘 (카운트다운)");
        AssertSounds(0, 1, 0, 0, "계속 ESC");

        // 카운트다운 중 ESC → 메뉴를 다시 연다 (Pause 1)
        Mark();
        scene.OnBack();
        Assert.IsTrue(pause.IsOpen);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertSounds(0, 0, 1, 0, "카운트다운 중 ESC");

        // 계속 버튼 클릭: 클릭 1 · Pause 0, 카운트다운 뒤 재개
        Mark();
        pause.ResumeButton.onClick.Invoke();
        yield return WaitRealtime(Gap);
        AssertSounds(0, 1, 0, 0, "계속 버튼");
        float deadline = Time.realtimeSinceStartup + GameConstants.Pause.CountdownSeconds + 3f;
        while (Get<bool>(scene, "isPaused"))
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "재개 대기 시간 초과");
            yield return null;
        }
        Assert.AreEqual(0, sound.PausePlayCount - pause0, "카운트다운 동안 Pause 0");

        // 창 포커스 잃음 (자동 일시정지): 메뉴는 열리고 Pause 0
        Mark();
        InGameScene.IgnoreFocusPauseForTests = false;
        try { typeof(InGameScene).GetMethod("OnApplicationFocus", Private).Invoke(scene, new object[] { false }); }
        finally { InGameScene.IgnoreFocusPauseForTests = savedIgnoreFocus; }
        Assert.IsTrue(pause.IsOpen, "자동 일시정지 → 메뉴");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertSounds(0, 0, 0, 0, "창 포커스 잃음 자동 일시정지");

        // ↓ 이동 3 · 끝(나가기)에서 ↓ 0 · 마우스 올림 1
        Mark();
        for (int i = 0; i < 4; i++) { Move(es, MoveDirection.Down); yield return WaitRealtime(Gap); }
        Assert.AreEqual(pause.ExitButton.gameObject, es.currentSelectedGameObject);
        Hover(es, pause.ResumeButton.gameObject); yield return WaitRealtime(Gap);
        AssertSounds(4, 0, 0, 0, "↓ 3 · 끝 0 · 마우스 올림 1");

        // 설정 버튼 → 클릭 1 · 설정 ESC → 클릭 1 · 선택 복원 0
        Button settingsButton = Get<Button>(pause, "settingsButton");
        es.SetSelectedGameObject(settingsButton.gameObject);
        Mark();
        settingsButton.onClick.Invoke();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        Assert.AreEqual(settings, GameManager.UI.TopPopup, "설정 창이 위에");
        settings.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(pause, GameManager.UI.TopPopup);
        Assert.AreEqual(settingsButton.gameObject, es.currentSelectedGameObject, "설정 버튼으로 선택 복원");
        AssertSounds(0, 2, 0, 0, "설정 버튼 · 설정 ESC · 선택 복원");

        // 재시작 버튼 → 클릭 1 · 확인 팝업 ESC → 클릭 1 · 선택 복원 0
        Button restartButton = Get<Button>(pause, "restartButton");
        es.SetSelectedGameObject(restartButton.gameObject);
        Mark();
        restartButton.onClick.Invoke();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Popup_Confirm confirm = GameManager.UI.Get<Popup_Confirm>();
        Assert.AreEqual(confirm, GameManager.UI.TopPopup, "재시작 확인 팝업");
        confirm.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(pause, GameManager.UI.TopPopup);
        Assert.AreEqual(restartButton.gameObject, es.currentSelectedGameObject, "재시작 버튼으로 선택 복원");
        AssertSounds(0, 2, 0, 0, "재시작 버튼 · 확인 ESC · 선택 복원");

        // 개발용 패널(F1) 토글: 값이 바뀔 때 이동 1
        Canvas_InGameDebug debug = Object.FindFirstObjectByType<Canvas_InGameDebug>(FindObjectsInactive.Include);
        if (debug != null)
        {
            foreach (string field in new[] { "laneGlowToggle", "keySoundToggle" })
            {
                Toggle toggle = Get<Toggle>(debug, field);
                bool before = toggle.isOn;
                Mark();
                toggle.isOn = !before; yield return WaitRealtime(Gap);
                toggle.isOn = before; yield return WaitRealtime(Gap);
                AssertSounds(2, 0, 0, 0, field + " 켜기 · 끄기");
            }
        }
        Debug.Log($"[PauseResultSoundPlayTest] P1 ESC 일시정지 Pause 프레임 {pausedFrame} = 노래 정지 프레임, 개발용 패널 {(debug != null ? "있음" : "없음")}");
    }

    [UnityTest]
    public IEnumerator P2_NoPauseSound_WhenCannotPause()
    {
        ChartData chart = Chart(8, 6f);
        InGameScene.TestNormalChart = chart;
        InGameScene scene = null;
        yield return LoadInGame(s => scene = s);

        // F5 다시 하기 직후 (암전 · 로딩): ESC → 팝업 · Pause 0
        Mark();
        Assert.IsTrue((bool)typeof(InGameScene).GetMethod("QuickRestart", Private).Invoke(scene, new object[] { "테스트" }));
        scene.OnBack();
        yield return null;
        Assert.IsFalse(GameManager.UI.HasOpenPopup, "다시 하기 중 ESC → 팝업 없음");
        AssertSounds(0, 0, 0, 0, "다시 하기 중 ESC");

        InGameScene.TestNormalChart = chart;
        yield return WaitNewInGame(scene, s => scene = s);

        // ALL PERFECT 연출 중 ESC → 팝업 · Pause 0
        NoteJudge judge = Get<NoteJudge>(scene, "judge");
        float deadline = TestSpeed.Deadline(20f);
        for (int i = 0; i < judge.Notes.Count; i++)
        {
            PlayNote note = judge.Notes[i];
            while (sound.SongTime < note.Time)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "노트 대기 시간 초과");
                yield return null;
            }
            scene.TestPress(note.Lane, note.Time);
        }
        yield return null;
        Canvas_InGame canvas = Get<Canvas_InGame>(scene, "canvas");
        Assert.IsTrue(canvas.IsClearPlaying, "ALL PERFECT 연출 중");
        Mark();
        LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("곡 끝 연출 중 ESC 무시"));
        scene.OnBack();
        yield return null;
        Assert.IsFalse(GameManager.UI.HasOpenPopup, "연출 중 ESC → 팝업 없음");
        AssertSounds(0, 0, 0, 0, "ALL PERFECT 연출 중 ESC");
    }

    [UnityTest]
    public IEnumerator P3_NoRetrySound_WhenIntroBlocksF5()
    {
        bool savedSkipInGameIntro = InGameScene.SkipInGameIntroForTests;
        InGameScene.SkipInGameIntroForTests = false;
        try
        {
            yield return WaitManagers();
            sound = GameManager.Sound;
            GameSceneManager.SkipLoadingOverlayForTests = true;
            InGameScene.TestNormalChart = Chart(4, 40f);
            Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame,
                new InGameEntryData { songId = Song, chartType = ChartType.Custom, mode = InGameMode.Normal, scrollMultiplier = 1f }));
            InGameScene scene = null;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (scene == null || GameManager.Scene.IsLoading || !scene.IsIntroPlaying)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "입장 연출 대기 시간 초과");
                scene = Object.FindFirstObjectByType<InGameScene>();
                yield return null;
            }

            // 입장 연출 중 F5 (키 · 테스트 경로): 막힘 → 되감기 0 · 클릭 0 · 씬 그대로
            Mark();
            yield return Tap(Key.F5);
            Assert.IsFalse(scene.TestPressRestartKey(), "입장 연출 중 F5는 막힘");
            Assert.IsFalse(GameManager.Scene.IsLoading, "다시 하기 시작 안 함");
            AssertRetry(0, "입장 연출 중 F5");
            AssertSounds(0, 0, 0, 0, "입장 연출 중 F5");
            Debug.Log($"[PauseResultSoundPlayTest] P3 입장 연출 중 F5: 연출 중 {scene.IsIntroPlaying} · 되감기 {sound.RetryPlayCount - retry0} · 클릭 {sound.UiClickPlayCount - click0}");
        }
        finally
        {
            InGameScene.SkipInGameIntroForTests = savedSkipInGameIntro;
        }
    }

    // ───── R1 결과 ─────

    [UnityTest]
    public IEnumerator R1_Result_RankBadgeAndClicks()
    {
        ResultScene.SkipResultIntroForTests = false;
        float impact = GameConstants.ResultIntro.RankStart + GameConstants.ResultIntro.RankDuration * GameConstants.ResultIntro.RankImpactAt;
        List<string> log = new List<string>();

        // ① 연출 끝까지: RankStamp 시각에 RankBadge 1 → 끝 뒤 Enter 클릭 1
        ResultScene scene = null;
        yield return LoadResult(CvNormalResult(false), s => scene = s);
        Canvas_Result canvas = scene.Canvas;
        Assert.IsTrue(canvas.IsIntroPlaying);
        Mark();
        float rankAt = -1f;
        float deadline = Time.realtimeSinceStartup + 15f;
        while (canvas.IsIntroPlaying)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "연출 대기 시간 초과");
            if (rankAt < 0f && sound.RankBadgePlayCount > rank0) rankAt = canvas.IntroTime;
            yield return null;
        }
        Assert.GreaterOrEqual(rankAt, impact - 1e-4f, "RankStamp 시각 전에는 안 남");
        Assert.Less(rankAt - impact, 0.05f, "RankStamp 시각에서 한 프레임 안");
        AssertSounds(0, 0, 0, 1, "연출 끝까지");
        Mark();
        yield return Tap(Key.Enter);
        AssertSounds(0, 1, 0, 0, "연출 끝 뒤 Enter");
        log.Add($"끝까지: 랭크 소리 {rankAt:0.000}초 (표 {impact:0.000}초)");
        yield return WaitLeaveResult();

        // ② 2.0초 건너뛰기: RankBadge 1 · 클릭 0 → ESC 클릭 1
        yield return LoadResult(CvNormalResult(false), s => scene = s);
        canvas = scene.Canvas;
        yield return WaitIntro(canvas, 2.0f);
        Mark();
        yield return Tap(Key.Enter);
        Assert.IsFalse(canvas.IsIntroPlaying, "건너뜀");
        AssertSounds(0, 0, 0, 1, "랭크 전 건너뛰기 (2.0초)");
        yield return WaitRealtime(Gap);
        Mark();
        scene.OnBack();
        AssertSounds(0, 1, 0, 0, "건너뛴 뒤 ESC");
        yield return WaitLeaveResult();

        // ③ 3.8초(찍힌 뒤) 건너뛰기: RankBadge 0 · 클릭 1 → Enter 클릭 1 · 씬을 떠나도 랭크 소리 이어짐
        yield return LoadResult(CvNormalResult(false), s => scene = s);
        canvas = scene.Canvas;
        yield return WaitIntro(canvas, 3.8f);
        Assert.IsTrue(canvas.IsRankStamped);
        Mark();
        yield return Tap(Key.Enter);
        Assert.IsFalse(canvas.IsIntroPlaying, "건너뜀");
        AssertSounds(0, 1, 0, 0, "랭크 뒤 건너뛰기 (3.8초)");
        yield return WaitRealtime(Gap);
        Mark();
        yield return Tap(Key.Enter);
        AssertSounds(0, 1, 0, 0, "건너뛴 뒤 Enter");
        yield return WaitRealtime(0.4f);
        Assert.Greater(sound.ActiveSfxSourceCount, 0, "씬을 떠나는 중에도 랭크 소리 여운이 남음");
        log.Add($"찍힌 뒤 이동 0.4초 뒤 재생 중 효과음 소스 {sound.ActiveSfxSourceCount}개");
        yield return WaitLeaveResult();

        // ④ 테스트 플레이 결과 (연출 없음): RankBadge 0 → Enter 클릭 1
        yield return LoadResult(CvNormalResult(true), s => scene = s);
        canvas = scene.Canvas;
        Assert.IsFalse(canvas.IsIntroPlaying, "테스트 플레이는 연출 없음");
        Mark();
        yield return WaitRealtime(0.5f);
        AssertSounds(0, 0, 0, 0, "테스트 플레이 결과");
        yield return Tap(Key.Enter);
        AssertSounds(0, 1, 0, 0, "테스트 플레이 결과 Enter");
        yield return WaitLeaveResult();
        Debug.Log("[PauseResultSoundPlayTest] R1 " + string.Join(" / ", log));
    }

    [UnityTest]
    public IEnumerator R2_Result_RetryRewindSound()
    {
        List<string> log = new List<string>();

        // ① F5: 되감기 1 · 클릭 0 · 같은 프레임 → 이동 중 F5 연타해도 1
        ResultScene.SkipResultIntroForTests = true;
        ResultScene scene = null;
        yield return LoadResult(CvNormalResult(false), s => scene = s);
        Assert.IsFalse(scene.Canvas.IsIntroPlaying);
        Mark();
        int suppressed0 = sound.UiClickSuppressedCount;
        int frame = Time.frameCount;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.F5));
        InputSystem.Update();
        Assert.AreEqual(frame, sound.LastRetryPlayFrame, "F5와 같은 프레임에 되감기 소리");
        AssertRetry(1, "결과 F5");
        AssertSounds(0, 0, 0, 0, "결과 F5");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
        yield return null;
        Assert.IsTrue(GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != GameConstants.Scenes.Result, "인게임으로 이동 시작");
        for (int i = 0; i < 4 && SceneManager.GetActiveScene().name == GameConstants.Scenes.Result; i++) yield return Tap(Key.F5);
        AssertRetry(1, "이동 중 F5 연타");
        AssertSounds(0, 0, 0, 0, "이동 중 F5 연타");
        log.Add($"F5: 같은 프레임 되감기 · 클릭 0 · 막은 클릭 {sound.UiClickSuppressedCount - suppressed0}");
        yield return WaitLeaveResult();

        // ② 다시 하기 버튼: 되감기 1 · 클릭 0 (버튼 UIButtonSound는 클릭을 끔)
        yield return LoadResult(CvNormalResult(false), s => scene = s);
        Button retryButton = Get<Button>(scene.Canvas, "retryButton");
        Mark();
        frame = Time.frameCount;
        retryButton.onClick.Invoke();
        Assert.AreEqual(frame, sound.LastRetryPlayFrame, "버튼과 같은 프레임에 되감기 소리");
        AssertRetry(1, "결과 다시 하기 버튼");
        AssertSounds(0, 0, 0, 0, "결과 다시 하기 버튼");
        retryButton.onClick.Invoke();
        AssertRetry(1, "다시 하기 버튼 두 번");
        yield return WaitLeaveResult();

        // ③ 연출 중 F5 = 건너뛰기만: 랭크 전이면 랭크 도장 1 · 되감기 0
        ResultScene.SkipResultIntroForTests = false;
        yield return LoadResult(CvNormalResult(false), s => scene = s);
        yield return WaitIntro(scene.Canvas, 2.0f);
        Mark();
        yield return Tap(Key.F5);
        Assert.IsFalse(scene.Canvas.IsIntroPlaying, "건너뜀");
        Assert.AreEqual(GameConstants.Scenes.Result, SceneManager.GetActiveScene().name, "건너뛰기만 하고 이동 안 함");
        AssertRetry(0, "연출 중 F5 (건너뛰기)");
        AssertSounds(0, 0, 0, 1, "연출 중 F5 (건너뛰기)");
        yield return WaitRealtime(Gap);
        Mark();
        yield return Tap(Key.F5);
        AssertRetry(1, "건너뛴 뒤 F5");
        AssertSounds(0, 0, 0, 0, "건너뛴 뒤 F5");
        yield return WaitLeaveResult();
        Debug.Log("[PauseResultSoundPlayTest] R2 " + string.Join(" / ", log));
    }

    // ───── 도우미 ─────

    private void Mark()
    {
        sound = GameManager.Sound;
        move0 = sound.UiMovePlayCount;
        click0 = sound.UiClickPlayCount;
        pause0 = sound.PausePlayCount;
        rank0 = sound.RankBadgePlayCount;
        retry0 = sound.RetryPlayCount;
    }

    /// <summary>Mark 뒤 되감기(다시 하기) 소리 횟수</summary>
    private void AssertRetry(int retry, string what)
    {
        Assert.AreEqual(retry, sound.RetryPlayCount - retry0, $"{what}: 되감기 소리");
    }

    private void AssertSounds(int move, int click, int pause, int rank, string what)
    {
        Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
        Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
        Assert.AreEqual(pause, sound.PausePlayCount - pause0, $"{what}: 일시정지 소리");
        Assert.AreEqual(rank, sound.RankBadgePlayCount - rank0, $"{what}: 랭크 도장 소리");
    }

    private static T Get<T>(object target, string field)
    {
        FieldInfo info = target.GetType().GetField(field, Private);
        Assert.IsNotNull(info, $"필드 {field}가 없습니다");
        return (T)info.GetValue(target);
    }

    /// <summary>노트 count개(첫 박 firstBeat, 반 박 간격)짜리 채보</summary>
    private static ChartData Chart(int count, float firstBeat)
    {
        List<NoteData> notes = new List<NoteData>();
        for (int i = 0; i < count; i++) notes.Add(new NoteData { beat = firstBeat + i * 0.5f, lane = i % 4, type = NoteData.TypeShort });
        return new ChartData
        {
            version = GameConstants.Chart.CurrentVersion, songId = Song, type = ChartData.TypeCustom, chartName = "효과음 확인용",
            keyCount = GameConstants.Editor.LaneCount, level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } }, notes = notes
        };
    }

    private static IEnumerator WaitManagers()
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저 대기 시간 초과");
            yield return null;
        }
    }

    /// <summary>보통 플레이(InGameScene.TestNormalChart 채보, chartId가 비어 기록은 남지 않음)로 인게임에 들어가 재생 시작까지 기다린다</summary>
    private IEnumerator LoadInGame(System.Action<InGameScene> done)
    {
        yield return WaitManagers();
        sound = GameManager.Sound;
        GameSceneManager.SkipLoadingOverlayForTests = true;
        float speed = PlayerDataManager.HasInstance ? GameManager.PlayerData.LastScrollMultiplier : 1f;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame,
            new InGameEntryData { songId = Song, chartType = ChartType.Custom, mode = InGameMode.Normal, scrollMultiplier = speed }));
        yield return WaitNewInGame(null, done);
    }

    private static IEnumerator WaitNewInGame(InGameScene old, System.Action<InGameScene> done)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
            if (scene != null && scene != old && !GameManager.Scene.IsLoading && Get<bool>(scene, "isPlaying"))
            {
                done(scene);
                yield break;
            }
            yield return null;
        }
    }

    /// <summary>Critical Velocity NORMAL 모양의 결과 (기록하지 않음: 다시 하기 데이터가 테스트 플레이)</summary>
    private static ResultData CvNormalResult(bool isTestPlay)
    {
        ScoreCalculator score = new ScoreCalculator(812);
        for (int i = 0; i < 709; i++) score.Add(JudgeType.Perfect);
        for (int i = 0; i < 88; i++) score.Add(JudgeType.Great);
        for (int i = 0; i < 15; i++) score.Add(JudgeType.Good);
        ResultData r = ResultData.FromScore(score);
        r.songId = Song;
        r.songTitle = "Critical Velocity";
        r.artist = "Kairos";
        r.chartType = ChartType.Official;
        r.difficulty = "NORMAL";
        r.level = 7;
        r.scrollMultiplier = 1f;
        r.isTestPlay = isTestPlay;
        r.retryEntry = new InGameEntryData
        {
            songId = Song, chartType = ChartType.Custom, mode = InGameMode.TestPlay, scrollMultiplier = 1f,
            testPlay = new TestPlayData { songId = Song, chart = Chart(2, 4f), startBeat = 0f, autoPlay = true, showResult = true }
        };
        r.returnTarget = new ResultReturnTarget
        {
            sceneName = GameConstants.Scenes.SongSelect,
            sceneData = new SongSelectEntryData { songId = Song, chartType = ChartType.Official, chartId = TestCharts.OfficialChartId, scrollMultiplier = 1f },
            buttonLabel = GameConstants.Play.ReturnToSongSelectLabel
        };
        return r;
    }

    /// <summary>결과 씬을 바로(오버레이 없이) 불러와 OnEnter까지 기다린다</summary>
    private IEnumerator LoadResult(ResultData data, System.Action<ResultScene> done)
    {
        yield return WaitManagers();
        sound = GameManager.Sound;
        GameSceneManager.SkipLoadingOverlayForTests = true;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.Result, data));
        float deadline = Time.realtimeSinceStartup + 20f;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "결과 대기 시간 초과");
            ResultScene scene = Object.FindFirstObjectByType<ResultScene>();
            if (scene != null && !GameManager.Scene.IsLoading && scene.IsEntered)
            {
                done(scene);
                yield break;
            }
            yield return null;
        }
    }

    private static IEnumerator WaitIntro(Canvas_Result canvas, float time)
    {
        float deadline = Time.realtimeSinceStartup + 10f;
        while (canvas.IntroTime < time)
        {
            Assert.IsTrue(canvas.IsIntroPlaying, "연출 중");
            Assert.Less(Time.realtimeSinceStartup, deadline, "연출 시각 대기 시간 초과");
            yield return null;
        }
    }

    private static IEnumerator WaitLeaveResult()
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name == GameConstants.Scenes.Result)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "결과에서 나가기 대기 시간 초과");
            yield return null;
        }
        yield return WaitManagers();
    }

    private static IEnumerator Tap(params Key[] keys)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        InputSystem.Update();
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.Update();
        yield return null;
    }

    private static void Move(EventSystem es, MoveDirection dir)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = dir }, ExecuteEvents.moveHandler);
    }

    private static void Hover(EventSystem es, GameObject target)
    {
        ExecuteEvents.Execute(target, new PointerEventData(es) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerEnterHandler);
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }
}
