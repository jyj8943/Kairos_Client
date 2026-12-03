using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

/// <summary>
/// 인게임 입장 연출 (12/3, 기획서 3-4 「입장 연출」) 실제 씬 확인 (EnterPlayMode). 이 테스트만 InGameScene.SkipInGameIntroForTests를 끈다.
/// 연출 시간(1.3초)은 실제 시간(unscaled)이라 재생 배율과 상관없다. 채보는 테스트 안에서 만든 노트 몇 개짜리.
/// - I1 일반 플레이: 시각별 값 (0 · 0.3 · 0.6 · 0.9 · 1.3초), 연출 중 노트 · 마디선 0개 · 노래 예약 없음, 입력 무시(키 · 테스트 경로 · 포커스),
///   끝 상태 = 연출 없이 시작한 상태 (요소별 비교), 판 시작 곡 시간 · 클릭 예약(연출 전 · 후 같음), 메트로놈 펄스 시각 = 클릭 시각
/// - I2 다시 하기 3경로 (F5 · 일시정지 재시작 · 결과 다시 하기) 모두 연출, 일시정지 후 이어 하기는 연출 없음
/// - I3 테스트 플레이 0박 시작 · 중간 시작(메트로놈 없음, 펄스 없음) 모두 연출 뒤 시작
/// </summary>
public class InGameIntroPlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly Key[] BlockedKeys = { Key.A, Key.F5, Key.Escape, Key.Digit1, Key.Digit2, Key.PageUp, Key.PageDown };

    private bool savedSkipIntro;
    private bool savedSkipResultIntro;
    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedSkipIntro = InGameScene.SkipInGameIntroForTests;
        savedSkipResultIntro = ResultScene.SkipResultIntroForTests;
        InGameScene.SkipInGameIntroForTests = false;
        ResultScene.SkipResultIntroForTests = true;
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
        InGameScene.SkipInGameIntroForTests = savedSkipIntro;
        ResultScene.SkipResultIntroForTests = savedSkipResultIntro;
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
    }

    // ───── 준비 ─────

    private static T Get<T>(object target, string field)
    {
        FieldInfo info = target.GetType().GetField(field, Private);
        Assert.IsNotNull(info, $"필드 {field}가 없습니다");
        return (T)info.GetValue(target);
    }

    private static void Call(object target, string method, params object[] args)
    {
        MethodInfo info = target.GetType().GetMethod(method, Private | BindingFlags.Public);
        Assert.IsNotNull(info, $"메서드 {method}가 없습니다");
        info.Invoke(target, args);
    }

    private static ChartData Chart(float firstBeat, int count)
    {
        List<NoteData> notes = new List<NoteData>();
        for (int i = 0; i < count; i++) notes.Add(new NoteData { beat = firstBeat + i, lane = i % 4, type = NoteData.TypeShort });
        return new ChartData
        {
            version = GameConstants.Chart.CurrentVersion, songId = Song, type = ChartData.TypeCustom, chartName = "입장 연출 확인용",
            keyCount = GameConstants.Editor.LaneCount, level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = notes
        };
    }

    private static InGameEntryData NormalEntry()
    {
        InGameScene.TestNormalChart = Chart(4f, 4);
        float speed = PlayerDataManager.HasInstance ? GameManager.PlayerData.LastScrollMultiplier : 1f;
        return new InGameEntryData { songId = Song, chartType = ChartType.Custom, mode = InGameMode.Normal, scrollMultiplier = speed };
    }

    private static InGameEntryData TestPlayEntry(float startBeat, bool autoPlay, ChartData chart)
    {
        return new InGameEntryData
        {
            songId = Song, chartType = ChartType.Custom, mode = InGameMode.TestPlay, scrollMultiplier = 1.5f,
            testPlay = new TestPlayData { songId = Song, chart = chart, startBeat = startBeat, autoPlay = autoPlay, showResult = true }
        };
    }

    /// <summary>인게임을 바로(오버레이 없이) 불러와 OnEnter가 불릴 때까지 기다린다</summary>
    private static IEnumerator LoadInGame(InGameEntryData entry, System.Action<InGameScene> done)
    {
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading) yield return null;
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, entry));
        yield return WaitEntered(null, done);
    }

    /// <summary>previous가 아닌 새 인게임이 OnEnter될 때까지 기다린다</summary>
    private static IEnumerator WaitEntered(InGameScene previous, System.Action<InGameScene> done)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
            if (scene != null && scene != previous && scene.IsEntered && !GameManager.Scene.IsLoading)
            {
                done(scene);
                yield break;
            }
            yield return null;
        }
    }

    private static IEnumerator WaitBegun(InGameScene scene)
    {
        float deadline = Time.realtimeSinceStartup + 5f;
        while (!scene.IsPlayBegun)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "판 시작 대기 시간 초과");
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

    // ───── 값 읽기 ─────

    private static double IntroElapsed(InGameScene scene) => Time.unscaledTimeAsDouble - Get<double>(scene, "introStartRealtime");

    /// <summary>한 순간의 요소 값 (최종 상태 대비 비율로 읽는다)</summary>
    private static string Row(InGameScene scene, GearView gear, Canvas_InGame canvas, float judgeWidth, float plateTopY, float frameHeight, float diamondScale)
    {
        SpriteRenderer back = Get<SpriteRenderer>(gear, "laneBackground");
        SpriteRenderer frame = gear.GetSideFrame(0);
        SpriteRenderer diamond = gear.GetJudgeDiamond(0);
        float unit = gear.UnitsPerReferencePx;
        StringBuilder row = new StringBuilder();
        row.Append($"| {IntroElapsed(scene):0.000} | {back.transform.localScale.y:0.000}·{back.color.a:0.00} | {gear.JudgeLineRenderer.size.x / judgeWidth:0.00} | ");
        row.Append($"{frame.transform.localScale.y * frame.sprite.bounds.size.y / frameHeight:0.00} | ");
        row.Append($"{(gear.KeyCellsRoot.localPosition.y - plateTopY) / unit:0.0}px·{gear.KeyPlate.color.a:0.00} | ");
        for (int lane = 0; lane < 4; lane++) row.Append($"{gear.GetKeyDiamondLine(lane).color.a / UITheme.Current.NoteColor(lane).a:0.00} ");
        row.Append($"| {diamond.transform.localScale.x / diamondScale:0.00}·{diamond.color.a:0.00} | ");
        for (int card = 0; card < 3; card++) row.Append($"{canvas.GetCardGroup(card).alpha:0.00} ");
        row.Append($"| {canvas.TicksFill:0.000} | {canvas.ProgressHandAngle:0.0}° | ");
        row.Append($"{Get<NoteLayer>(scene, "noteLayer").ActiveCount}/{Get<MeasureLineLayer>(scene, "measureLineLayer").ActiveCount} |");
        return row.ToString();
    }

    /// <summary>끝 상태 비교용: 기어 그림(노트 · 마디선 · 판정 이펙트 제외) · 카드 · 시계의 위치 · 크기 · 색 · 켜짐</summary>
    private static Dictionary<string, string> Snapshot(GearView gear, Canvas_InGame canvas)
    {
        Dictionary<string, string> map = new Dictionary<string, string>();
        foreach (SpriteRenderer r in gear.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.GetComponentInParent<NoteLayer>(true) != null || r.GetComponentInParent<MeasureLineLayer>(true) != null || r.GetComponentInParent<HitFxPool>(true) != null) continue;
            Transform t = r.transform;
            map[Path(t, gear.transform)] = $"pos {t.position.x:0.0000},{t.position.y:0.0000} scale {t.lossyScale.x:0.0000},{t.lossyScale.y:0.0000} " +
                                           $"size {r.size.x:0.0000},{r.size.y:0.0000} color {ColorUtility.ToHtmlStringRGBA(r.color)} on {r.enabled}";
        }
        foreach (TMPro.TMP_Text label in gear.GetComponentsInChildren<TMPro.TMP_Text>(true))
            map[Path(label.transform, gear.transform)] = $"pos {label.transform.position.x:0.0000},{label.transform.position.y:0.0000} color {ColorUtility.ToHtmlStringRGBA(label.color)}";
        for (int card = 0; card < 3; card++)
        {
            CanvasGroup group = canvas.GetCardGroup(card);
            RectTransform rect = (RectTransform)group.transform;
            map["card" + card] = $"pos {rect.anchoredPosition.x:0.00},{rect.anchoredPosition.y:0.00} alpha {group.alpha:0.00}";
        }
        map["layout"] = canvas.IsCardLayoutEnabled.ToString();
        map["ticks"] = $"{canvas.TicksFill:0.000} start {canvas.TicksStartHalf.enabled}";
        map["hand"] = $"{Mathf.DeltaAngle(0f, canvas.ProgressHandAngle):0.00}";
        return map;
    }

    private static string Path(Transform t, Transform root)
    {
        string path = t.name;
        while (t.parent != null && t.parent != root) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }

    // ───── I1 일반 플레이 ─────

    [UnityTest]
    public IEnumerator I1_Normal_TimelineHiddenEndStateSchedulePulse()
    {
        StringBuilder log = new StringBuilder("[InGameIntroPlayTest] I1 일반 플레이\n");
        InGameScene scene = null;
        yield return LoadInGame(NormalEntry(), s => scene = s);
        GearView gear = scene.Gear;
        Canvas_InGame canvas = Get<Canvas_InGame>(scene, "canvas");
        Assert.IsTrue(scene.IsIntroPlaying, "OnEnter 뒤 입장 연출 중");

        // 최종 값 (비율 계산용): 판정선 폭 · 키 칸 묶음 위치 · 틀 높이 · 마름모 크기 (저장한 최종 상태)
        float judgeWidth = GearLayoutRules.JudgeLineSize(gear.LaneWidth, 4, GameConstants.Play.JudgeLineThicknessPx, gear.UnitsPerReferencePx).x;
        float plateY = Get<Vector3>(gear, "introKeyRootPosition").y;
        float frameHeight = gear.ScreenTopY - gear.ScreenBottomY;
        float diamondScale = JudgeDiamondBaseScale(gear);

        // 0초 (OnEnter 직후 첫 프레임): 모두 숨김
        SpriteRenderer back = Get<SpriteRenderer>(gear, "laneBackground");
        Assert.AreEqual(0f, back.color.a, 0.05f, "기어 바탕 알파 0");
        Assert.AreEqual(0f, canvas.GetCardGroup(0).alpha, 1e-3f, "카드 알파 0");
        Assert.AreEqual(0f, gear.KeyPlate.color.a, 1e-3f, "키 받침 알파 0");
        Assert.AreEqual(0f, canvas.TicksFill, 1e-3f, "눈금 0");
        Assert.IsFalse(GameManager.Sound.IsMusicScheduledOrPlaying, "연출 중 노래 예약 없음");

        log.Append("| 초 | 기어 세로·알파 | 판정선 폭 | 틀 세로 | 키 오프셋·알파 | 키 마름모 0~3 | 판정선 마름모 크기·알파 | 카드 0~2 | 눈금 fill | 바늘 | 노트/마디선 |\n|---|---|---|---|---|---|---|---|---|---|---|\n");
        log.AppendLine(Row(scene, gear, canvas, judgeWidth, plateY, frameHeight, diamondScale));

        // 연출 중: 입력 무시 (실제 키 + 테스트 경로 + 포커스 잃음), 노트 · 마디선 0개
        int brightnessBefore = scene.BackgroundBrightness;
        float speedBefore = Get<NoteLayer>(scene, "noteLayer").ScrollMultiplier;
        foreach (Key key in BlockedKeys) yield return Tap(key);
        scene.TestPress(0, 0.0);
        scene.TestTapSpeedKey(true);
        scene.TestTapBrightnessKey(true);
        Assert.IsFalse(scene.TestPressRestartKey(), "연출 중 F5 무시");
        // 테스트 실행 중에는 포커스 자동 일시정지를 끄므로(IgnoreFocusPauseForTests) 이 호출 동안만 켠다
        bool savedIgnoreFocus = InGameScene.IgnoreFocusPauseForTests;
        InGameScene.IgnoreFocusPauseForTests = false;
        try { Call(scene, "OnApplicationFocus", false); }
        finally { InGameScene.IgnoreFocusPauseForTests = savedIgnoreFocus; }
        Assert.IsFalse(GameManager.UI.HasOpenPopup, "연출 중 ESC · 포커스 잃음으로 일시정지 없음");
        log.AppendLine($"연출 중 막은 입력: {string.Join(", ", scene.IntroBlockedInputs)}");
        CollectionAssert.Contains(scene.IntroBlockedInputs, "ESC");
        CollectionAssert.Contains(scene.IntroBlockedInputs, "창 포커스 잃음");
        CollectionAssert.Contains(scene.IntroBlockedInputs, "라인 키 0");
        CollectionAssert.Contains(scene.IntroBlockedInputs, "배속 올림");
        CollectionAssert.Contains(scene.IntroBlockedInputs, "밝기 올림");
        CollectionAssert.Contains(scene.IntroBlockedInputs, "테스트", "F5 (TestPressRestartKey 경로)");
        Assert.AreEqual(brightnessBefore, scene.BackgroundBrightness, "연출 중 밝기 그대로");
        Assert.AreEqual(speedBefore, Get<NoteLayer>(scene, "noteLayer").ScrollMultiplier, "연출 중 배속 그대로");
        Assert.IsTrue(scene.IsIntroPlaying, "입력 뒤에도 연출 중 (F5 재시작 없음)");

        int maxNotes = 0;
        int maxLines = 0;
        foreach (float mark in new[] { 0.3f, 0.6f, 0.9f })
        {
            while (IntroElapsed(scene) < mark && scene.IsIntroPlaying)
            {
                maxNotes = Mathf.Max(maxNotes, Get<NoteLayer>(scene, "noteLayer").ActiveCount);
                maxLines = Mathf.Max(maxLines, Get<MeasureLineLayer>(scene, "measureLineLayer").ActiveCount);
                yield return null;
            }
            log.AppendLine(Row(scene, gear, canvas, judgeWidth, plateY, frameHeight, diamondScale));
        }
        while (scene.IsIntroPlaying)
        {
            maxNotes = Mathf.Max(maxNotes, Get<NoteLayer>(scene, "noteLayer").ActiveCount);
            maxLines = Mathf.Max(maxLines, Get<MeasureLineLayer>(scene, "measureLineLayer").ActiveCount);
            Assert.IsFalse(GameManager.Sound.IsMusicScheduledOrPlaying, "연출 중 노래 예약 없음");
            yield return null;
        }
        Assert.AreEqual(0, maxNotes, "연출 중 노트 0개");
        Assert.AreEqual(0, maxLines, "연출 중 마디선 0개");

        // 1.3초: 판 시작 프레임 (펄스 전) → 끝 상태
        Assert.IsTrue(scene.IsPlayBegun);
        log.AppendLine(Row(scene, gear, canvas, judgeWidth, plateY, frameHeight, diamondScale) + " ← 판 시작");
        Dictionary<string, string> introEnd = Snapshot(gear, canvas);
        Assert.GreaterOrEqual(scene.IntroElapsedAtBegin, GameConstants.InGameIntro.TotalSeconds - 1e-4, "1.3초 뒤 판 시작");
        Assert.Less(scene.IntroElapsedAtBegin, GameConstants.InGameIntro.TotalSeconds + 0.1, "1.3초 직후");
        Assert.IsTrue(GameManager.Sound.IsMusicScheduledOrPlaying, "판 시작 때 노래 예약");
        Assert.AreEqual(scene.MusicStartPosition - scene.StartDelaySeconds, scene.BeginPlaySongTime, 0.02, "판 시작 곡 시간 = 음원 시작 위치 − 시작 지연 (−4박 − 0.3초)");
        List<double> introClickOffsets = ClickOffsets(scene);
        double introBeginSong = scene.BeginPlaySongTime;
        List<double> clickSongTimes = new List<double>(scene.CountInClickSongTimes);
        log.AppendLine($"연출 뒤 판 시작: 연출 {scene.IntroElapsedAtBegin:0.000}초, 곡 시간 {scene.BeginPlaySongTime:0.000}초 (시작 지연 {scene.StartDelaySeconds:0.000}), " +
                       $"클릭 곡 시간 {Join(clickSongTimes)} · DSP − 판 시작 {Join(introClickOffsets)}");

        // 메트로놈 펄스: 마지막 클릭 + 0.3초까지 기다려 펄스 시작 곡 시간 = 클릭 곡 시간 (1프레임 안)
        float deadline = TestSpeed.Deadline(3f);
        double lastClick = clickSongTimes[clickSongTimes.Count - 1];
        while (GameManager.Sound.SongTime < lastClick + GameConstants.InGameIntro.PulseDuration + 0.05)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "펄스 대기 시간 초과");
            yield return null;
        }
        Assert.AreEqual(4, scene.PulseStartSongTimes.Count, "클릭 4번 = 펄스 4번");
        log.Append("| 클릭 | 클릭 곡 시간 | 펄스 시작 곡 시간 | 차이 |\n|---|---|---|---|\n");
        for (int i = 0; i < 4; i++)
        {
            double diff = scene.PulseStartSongTimes[i] - clickSongTimes[i];
            log.Append($"| {i + 1} | {clickSongTimes[i]:0.000} | {scene.PulseStartSongTimes[i]:0.000} | {diff * 1000:0.0}ms |\n");
            Assert.GreaterOrEqual(diff, 0, "클릭 시각을 지나는 프레임에 시작");
            Assert.Less(diff, 0.06, "1프레임(배율 2.0) 안");
        }
        Assert.IsFalse(gear.GetJudgeDiamondRing(0).enabled, "펄스가 끝나면 테두리 숨김");
        Assert.AreEqual(diamondScale, gear.GetJudgeDiamond(0).transform.localScale.x, 1e-4f, "펄스가 끝나면 마름모 크기 1");

        // 같은 판을 연출 없이 시작해 끝 상태 · 예약을 비교한다
        InGameScene.SkipInGameIntroForTests = true;
        InGameScene skipScene = null;
        yield return LoadInGame(NormalEntry(), s => skipScene = s);
        Assert.IsFalse(skipScene.IsIntroPlaying);
        Assert.IsTrue(skipScene.IsPlayBegun, "건너뛰기면 OnEnter에서 바로 판 시작");
        Dictionary<string, string> skipEnd = Snapshot(skipScene.Gear, Get<Canvas_InGame>(skipScene, "canvas"));
        List<double> skipClickOffsets = ClickOffsets(skipScene);
        InGameScene.SkipInGameIntroForTests = false;

        log.Append("| 요소 | 연출 끝 | 연출 없이 | 같음 |\n|---|---|---|---|\n");
        int diffCount = 0;
        foreach (KeyValuePair<string, string> pair in skipEnd)
        {
            bool same = introEnd.TryGetValue(pair.Key, out string value) && value == pair.Value;
            if (!same) diffCount++;
            if (!same || pair.Key.StartsWith("card") || pair.Key == "ticks" || pair.Key == "hand" || pair.Key == "LaneBackground" || pair.Key == "JudgeLine" || pair.Key == "KeyCells/KeyPlate")
                log.Append($"| {pair.Key} | {value} | {pair.Value} | {(same ? "O" : "X")} |\n");
        }
        log.AppendLine($"비교한 요소 {skipEnd.Count}개, 다른 요소 {diffCount}개");
        Assert.AreEqual(skipEnd.Count, introEnd.Count, "요소 수");
        Assert.AreEqual(0, diffCount, "끝 상태 = 연출 없이 시작한 상태");

        Assert.AreEqual(introBeginSong, skipScene.BeginPlaySongTime, 0.02, "판 시작 곡 시간 같음");
        Assert.AreEqual(introClickOffsets.Count, skipClickOffsets.Count);
        for (int i = 0; i < introClickOffsets.Count; i++)
            Assert.AreEqual(skipClickOffsets[i], introClickOffsets[i], 0.002, $"클릭 {i + 1} 예약 (판 시작 기준 DSP) 같음");
        log.AppendLine($"연출 없이 판 시작: 곡 시간 {skipScene.BeginPlaySongTime:0.000}초, 클릭 DSP − 판 시작 {Join(skipClickOffsets)}");
        Debug.Log(log.ToString());
    }

    private static float JudgeDiamondBaseScale(GearView gear)
    {
        System.Array bases = (System.Array)Get<object>(gear, "introJudgeDiamonds");
        object first = bases.GetValue(0);
        Vector3 scale = (Vector3)first.GetType().GetField("Scale").GetValue(first);
        return scale.x;
    }

    private static List<double> ClickOffsets(InGameScene scene)
    {
        List<double> offsets = new List<double>();
        foreach (double dsp in scene.CountInClickDspTimes) offsets.Add(dsp - scene.BeginPlayDsp);
        return offsets;
    }

    private static string Join(IEnumerable<double> values)
    {
        List<string> parts = new List<string>();
        foreach (double v in values) parts.Add(v.ToString("0.000"));
        return string.Join("/", parts);
    }

    // ───── I2 다시 하기 3경로 · 이어 하기 ─────

    [UnityTest]
    public IEnumerator I2_RetryPaths_IntroEveryTime_ResumeNone()
    {
        StringBuilder log = new StringBuilder("[InGameIntroPlayTest] I2 다시 하기\n| 경로 | 다시 하기 진입 | 입장 연출 | 판 시작 (연출 초) |\n|---|---|---|---|\n");
        InGameScene scene = null;
        yield return LoadInGame(NormalEntry(), s => scene = s);
        yield return WaitBegun(scene);

        // 1) F5
        InGameScene previous = scene;
        Assert.IsTrue(scene.TestPressRestartKey(), "판 시작 뒤 F5");
        yield return WaitEntered(previous, s => scene = s);
        yield return CheckIntro(scene, "F5", log);

        // 일시정지 → 계속: 연출 없음 (카운트다운 뒤 이어서)
        Call(scene, "RequestPause", "테스트");
        Assert.IsTrue(GameManager.UI.HasOpenPopup, "일시정지");
        Call(scene, "OnClickResume");
        float deadline = Time.realtimeSinceStartup + 5f;
        while (Get<bool>(scene, "isPaused"))
        {
            Assert.IsFalse(scene.IsIntroPlaying, "이어 하기 카운트다운 중 연출 없음");
            Assert.Less(Time.realtimeSinceStartup, deadline, "재개 대기 시간 초과");
            yield return null;
        }
        Assert.IsFalse(scene.IsIntroPlaying, "이어 하기 뒤 연출 없음");
        log.Append("| 일시정지 → 계속 | - | 없음 | (이어서) |\n");

        // 2) 일시정지 → 재시작 (확인 팝업의 확인 콜백 = Restart)
        Call(scene, "RequestPause", "테스트");
        previous = scene;
        Call(scene, "Restart");
        yield return WaitEntered(previous, s => scene = s);
        yield return CheckIntro(scene, "일시정지 재시작", log);

        // 3) 결과 다시 하기: 자동 테스트 플레이(노트 2개)로 결과까지 간 뒤 ResultScene.Retry
        previous = scene;
        yield return LoadInGame(TestPlayEntry(0f, true, Chart(1f, 2)), s => scene = s);
        yield return WaitBegun(scene);
        deadline = TestSpeed.Deadline(12f);
        ResultScene result = null;
        while (result == null || !result.IsEntered || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "결과 대기 시간 초과");
            result = Object.FindFirstObjectByType<ResultScene>();
            yield return null;
        }
        Call(result, "Retry");
        yield return WaitEntered(null, s => scene = s);
        yield return CheckIntro(scene, "결과 다시 하기", log);
        Debug.Log(log.ToString());
    }

    private static IEnumerator CheckIntro(InGameScene scene, string path, StringBuilder log)
    {
        Assert.IsTrue(scene.IsRetryEntry, $"{path}: 다시 하기 진입");
        Assert.IsTrue(scene.IsIntroPlaying, $"{path}: 입장 연출");
        Assert.IsFalse(scene.IsPlayBegun);
        yield return WaitBegun(scene);
        Assert.GreaterOrEqual(scene.IntroElapsedAtBegin, GameConstants.InGameIntro.TotalSeconds - 1e-4, $"{path}: 1.3초 뒤 시작");
        log.Append($"| {path} | {scene.IsRetryEntry} | 있음 | {scene.IntroElapsedAtBegin:0.000} |\n");
    }

    // ───── I3 테스트 플레이 ─────

    [UnityTest]
    public IEnumerator I3_TestPlay_ZeroAndMidStart_IntroThenBegin()
    {
        StringBuilder log = new StringBuilder("[InGameIntroPlayTest] I3 테스트 플레이\n| 시작 | 메트로놈 | 입장 연출 | 판 시작 (연출 초) | 판 시작 곡 시간 | 펄스 |\n|---|---|---|---|---|---|\n");
        foreach (float startBeat in new[] { 0f, 8f })
        {
            InGameScene scene = null;
            yield return LoadInGame(TestPlayEntry(startBeat, false, Chart(4f, 8)), s => scene = s);
            Assert.IsTrue(scene.IsIntroPlaying, $"{startBeat}박 시작: 입장 연출");
            Assert.AreEqual(startBeat == 0f, scene.UsesCountIn, "0박 시작만 메트로놈");
            yield return WaitBegun(scene);
            Assert.GreaterOrEqual(scene.IntroElapsedAtBegin, GameConstants.InGameIntro.TotalSeconds - 1e-4);
            // 중간 시작은 시작 지연이 짧아(0.1초) SoundManager의 최소 예약 지연(실제 0.1초)이 배율 2.0에서 곡 시간 0.2초가 된다 (연출 전과 같은 동작)
            Assert.Less(scene.BeginPlaySongTime, scene.MusicStartPosition, "판 시작은 노래 시작 전");
            Assert.LessOrEqual(scene.BeginPlaySongTime, scene.MusicStartPosition - scene.StartDelaySeconds + 0.02, "시작 지연 이상 앞에서 시작");
            Assert.AreEqual(startBeat == 0f ? 4 : 0, scene.PulseClickSongTimes.Count, "펄스는 예약한 클릭만");
            log.Append($"| {startBeat}박 | {(scene.UsesCountIn ? "있음" : "없음")} | 있음 | {scene.IntroElapsedAtBegin:0.000} | {scene.BeginPlaySongTime:0.000} | {scene.PulseClickSongTimes.Count}개 |\n");
        }
        Debug.Log(log.ToString());
    }
}
