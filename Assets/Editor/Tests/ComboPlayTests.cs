using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 인게임 콤보 애니메이션 실제 씬 확인 (ScrollSpeedPlayTests와 같은 방식: EnterPlayMode + Bootstrapper, 코드로 만든 채보, 자동 플레이).
/// Combo_RestartPauseFreezeIdleHide (한 테스트, 2.0배 약 15초 예상)
/// - [1 재시작] 콤보 3 뒤 재시작하면 처음 상태 (콤보 0, 숨김, 숫자 제자리) (옛 C2)
/// - [2 일시정지] 재시작한 판에서 콤보가 오르면 보이고, 일시정지·재개 카운트다운 중에는 애니메이션·쉬는 시간이 멈춘다 (콤보가 사라지지 않는다) (옛 C1)
/// - [3 결과 대기] 모든 노트를 판정한 뒤 결과 대기 중에도 Tick이 흘러 쉬면 숨기기로 사라진다 (옛 C1)
/// </summary>
[PlayerDataGuard]
public class ComboPlayTests
{
    private const string Song = TestCharts.OfficialSongId;

    private InGameScene scene;
    private NoteJudge judge;
    private ScoreCalculator score;
    private Txt_Combo combo;
    private Canvas_InGame canvas;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        scene = null;
        yield return new ExitPlayMode();
    }

    private static NoteData Short(float beat, int lane) => new NoteData { beat = beat, lane = lane, type = NoteData.TypeShort };

    /// <summary>6박부터 1/2박마다 숏노트 16개 (약 3.2초)</summary>
    private static ChartData Chart()
    {
        List<NoteData> notes = new List<NoteData>();
        for (int i = 0; i < 16; i++) notes.Add(Short(6f + i * 0.5f, i % 4));
        return new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            songId = Song,
            type = ChartData.TypeCustom,
            chartName = "콤보 확인",
            keyCount = GameConstants.Editor.LaneCount,
            level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = notes
        };
    }

    private static InGameEntryData Entry()
    {
        return new InGameEntryData
        {
            songId = Song,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            scrollMultiplier = 1f,
            testPlay = new TestPlayData { songId = Song, chart = Chart(), startBeat = 0f, autoPlay = true }
        };
    }

    private IEnumerator LoadInGame()
    {
        yield return WaitManagers();
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, Entry()));
        yield return WaitStarted();
    }

    private IEnumerator WaitStarted()
    {
        yield return WaitManagers();
        float deadline = TestSpeed.Deadline(20f);
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            scene = Object.FindFirstObjectByType<InGameScene>();
            if (scene != null && !GameManager.Scene.IsLoading && Get<bool>(scene, "isPlaying")) break;
            yield return null;
        }
        judge = Get<NoteJudge>(scene, "judge");
        score = Get<ScoreCalculator>(scene, "score");
        canvas = Get<Canvas_InGame>(scene, "canvas");
        combo = canvas.Combo;
    }

    private IEnumerator WaitCombo(int target)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (score.Combo < target)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"콤보 {target} 대기 시간 초과");
            yield return null;
        }
    }

    /// <summary>콤보 3 뒤 재시작 → 처음 상태 (옛 C2) → 오르면 보임 → 일시정지 1.5초 동안 그대로 → 재개 카운트다운 동안도 그대로 → 결과 대기 중 쉬면 숨김 (옛 C1)</summary>
    [UnityTest]
    public IEnumerator Combo_RestartPauseFreezeIdleHide()
    {
        yield return LoadInGame();

        // ── [1 재시작] (옛 C2): 재시작하면 처음 상태 (콤보 0, 숨김, 숫자 제자리) ──
        const string R = "[1 재시작] ";
        Assert.AreEqual(0, combo.Motion.Combo, R + "시작: 콤보 0");
        Assert.AreEqual(0f, combo.Group.alpha, 1e-4f, R + "시작: 숨김");
        yield return WaitCombo(3);
        Assert.Greater(combo.Motion.Combo, 0, R + "재시작 전 콤보가 오름");
        Call(scene, "Restart");
        scene = null;
        yield return null;
        yield return WaitStarted();
        Assert.AreEqual(0, combo.Motion.Combo, R + "재시작: 콤보 0");
        Assert.AreEqual(0f, combo.Group.alpha, 1e-4f, R + "재시작: 숨김");
        Assert.AreEqual(0f, ((RectTransform)combo.transform).anchoredPosition.y, 1e-3f, R + "재시작: 숫자 제자리");
        Debug.Log("[ComboPlayTest] C2: 재시작 뒤 콤보 0 · 숨김");

        // ── [2 일시정지] (옛 C1) ──
        const string P = "[2 일시정지] ";
        yield return WaitCombo(4);
        Assert.AreEqual(score.Combo, combo.Motion.Combo, P + "화면 콤보 = 점수 콤보");
        Assert.AreEqual(1f, combo.Group.alpha, 1e-4f, P + "오르면 보임");

        // 오름 애니메이션 도중에 멈추게 몇 프레임 흘린다
        yield return WaitRealtime(0.03f);
        Assert.Greater(combo.Motion.Elapsed, 0f, P + "Tick이 흐른다");
        Call(scene, "RequestPause", "콤보 테스트");
        Assert.IsTrue(Get<bool>(scene, "isPaused"), P + "일시정지됨");
        float pausedElapsed = combo.Motion.Elapsed;
        float pausedJudgeElapsed = canvas.Judge.Animation.Elapsed;
        int pausedCombo = combo.Motion.Combo;
        yield return WaitRealtime(1.5f);
        Assert.AreEqual(pausedElapsed, combo.Motion.Elapsed, 1e-6f, P + "일시정지 중 시간이 흐르지 않음");
        Assert.AreEqual(pausedJudgeElapsed, canvas.Judge.Animation.Elapsed, 1e-6f, P + "판정 글자 애니메이션도 멈춤");
        Assert.IsTrue(canvas.Judge.IsVisible, P + "일시정지 1.5초 동안 판정 글자가 사라지지 않음");
        Assert.AreEqual(pausedCombo, combo.Motion.Combo, P + "일시정지 중 화면 콤보 그대로");
        Assert.AreEqual(1f, combo.Group.alpha, 1e-4f, P + "일시정지 중 콤보가 사라지지 않음");

        Call(scene, "OnClickResume");
        yield return WaitRealtime(GameConstants.Pause.CountdownSeconds - 0.5f);
        Assert.IsTrue(Get<bool>(scene, "isPaused"), P + "아직 카운트다운 중");
        Assert.AreEqual(pausedElapsed, combo.Motion.Elapsed, 1e-6f, P + "카운트다운 중에도 멈춤");
        Assert.AreEqual(pausedJudgeElapsed, canvas.Judge.Animation.Elapsed, 1e-6f, P + "카운트다운 중 판정 글자도 멈춤");
        Assert.AreEqual(1f, combo.Group.alpha, 1e-4f, P + "카운트다운 중 콤보 보임");

        // ── [3 결과 대기] (옛 C1) ──
        const string W = "[3 결과 대기] ";
        float deadline = TestSpeed.Deadline(20f);
        while (!judge.AllJudged)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, W + "자동 플레이 대기 시간 초과");
            yield return null;
        }
        Assert.AreEqual(judge.TotalCount, combo.Motion.Combo, W + "마지막 콤보 표시");
        Assert.IsTrue(score.IsAllPerfect, W + "자동 플레이는 전부 PERFECT");
        Assert.AreEqual(ClearType.None, canvas.Banner.Type, W + "자동 플레이는 ALL PERFECT여도 연출 없음");
        Assert.AreEqual(1f, combo.Group.alpha, 1e-4f, W + "마지막 판정 직후에는 보임");

        // 결과로 가기 전 3초(곡 시간) 동안 Tick이 계속 흐른다 → 0.74초(실제 시간) 뒤 숨김.
        // 결과 대기는 곡 시간이라 재생 배율만큼 짧아진다 (x3.0이면 실제 1.0초). 0.74초 ~ 1.0초 사이인 0.85초만 기다린다
        yield return WaitRealtime(0.85f);
        Assert.IsFalse(Get<bool>(scene, "isFinished"), W + "아직 결과 대기 중");
        Assert.AreEqual(0f, combo.Group.alpha, 1e-4f, W + "결과 대기 중 쉬면 숨김");
        Debug.Log($"[ComboPlayTest] C1: 일시정지 때 콤보 {pausedCombo} · 경과 {pausedElapsed:0.000}초 유지, 마지막 콤보 {combo.Motion.Combo}, 결과 대기 0.85초 뒤 그룹 알파 {combo.Group.alpha:0.00}");
    }
}
