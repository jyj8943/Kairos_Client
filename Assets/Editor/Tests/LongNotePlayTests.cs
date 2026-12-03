using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 롱노트 인게임 동작 자동 확인 (롱노트 판정 세부 규칙 11/10, 기획서 2-1). 실제 InGameScene을 테스트 플레이로 돌린다.
/// - EditMode 테스트에서 EnterPlayMode로 들어가 Bootstrapper가 실제 게임과 같게 전역 매니저를 만든다.
/// - 채보는 파일을 만들지 않고 코드로 만든 ChartData를 InGameEntryData.testPlay로 넘긴다 (곡: Critical Velocity, 150.61 BPM).
///   한 채보에 여러 패턴을 넣을 때는 서로 간섭하지 않게 레인·박을 띄운다 (패턴 사이 1박 이상).
/// - 입력은 InGameScene.TestPress / TestRelease (사용자 입력과 같은 OnUserLanePressed / OnUserLaneReleased 경로)로 넣는다.
///   곡 시간이 목표 시각 바로 앞(InjectLeadSeconds 전)에 오면 목표 시각을 입력 시각으로 넘긴다.
/// - 판정 결과는 InGameScene.TestJudgeObserver로 받아 기록한다.
/// 확인하는 것
/// - LongNote_JudgePathAndViews: 정확히 누르고 떼기·누르는 동안 막대 위치 (옛 P1·P11), 끝 범위 안 뗌은 시작 판정 그대로 (옛 P2),
///   일찍 뗌 (옛 P3), 늦게 누름의 지난 틱 (옛 P5), 떼지 않음 → 자동 GOOD (옛 P4), 시작 놓침·회색 (옛 P6·P11),
///   누르는 중 같은 라인 누름 (옛 P9), 롱노트 끝 뒤 같은 라인 숏노트 기록 (옛 P13)
/// - LongNote_PauseResume: 누르는 중 일시정지 → 눌린 채 재개 (옛 P7), 뗀 채 재개 (옛 P8)
/// - LongNote_AutoPlay: 숏·롱 섞인 채보 (옛 P10)와 이어지는 노트 패턴 (옛 P16)을 한 채보로 자동 플레이 → 결과 씬
/// - LongNote_TouchingNotes: 앞 롱노트 끝 = 다음 노트 시작 판정 (옛 P14), 그 롱노트 그림 (옛 P15)
/// - P12 (Slow): 숏노트만 있는 채보 자동 플레이
/// </summary>
[PlayerDataGuard]
public class LongNotePlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const int T = GameConstants.Editor.TicksPerBeat;

    /// <summary>목표 시각보다 이만큼 먼저(곡 시간) 입력을 넣는다 (프레임이 늦어 목표 시각을 지나치지 않게)</summary>
    private const double InjectLeadSeconds = 0.05;

    private InGameScene scene;
    private NoteJudge judge;
    private ScoreCalculator score;
    private readonly List<JudgeResult> results = new List<JudgeResult>();

    // ───── 준비 ─────

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        results.Clear();
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (scene != null) scene.TestJudgeObserver = null;
        scene = null;
        yield return new ExitPlayMode();
    }

    private static NoteData Short(float beat, int lane) => new NoteData { beat = beat, lane = lane, type = NoteData.TypeShort };
    private static NoteData Long(float beat, float endBeat, int lane) => new NoteData { beat = beat, endBeat = endBeat, lane = lane, type = NoteData.TypeLong };

    private static ChartData Chart(params NoteData[] notes)
    {
        return new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            chartId = null,
            songId = Song,
            type = ChartData.TypeCustom,
            chartName = "롱노트 자동 확인",
            keyCount = GameConstants.Editor.LaneCount,
            level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData>(notes)
        };
    }

    /// <summary>테스트 플레이로 인게임에 들어가 재생이 시작될 때까지 기다린다 (OnEnter 뒤 isPlaying까지 보므로 LoadAndWait 대신 쓴다).</summary>
    private IEnumerator StartPlay(ChartData chart, bool autoPlay = false, string songId = Song)
    {
        yield return WaitManagers();
        float deadline = TestSpeed.Deadline(20f);

        InGameEntryData entry = new InGameEntryData
        {
            songId = songId,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            testPlay = new TestPlayData { songId = songId, chart = chart, startBeat = 0f, autoPlay = autoPlay }
        };
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, entry), "인게임 씬 로드 요청 실패");

        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            scene = UnityEngine.Object.FindFirstObjectByType<InGameScene>();
            if (scene != null && Get<bool>(scene, "isPlaying")) break;
            yield return null;
        }

        judge = Get<NoteJudge>(scene, "judge");
        score = Get<ScoreCalculator>(scene, "score");
        scene.TestJudgeObserver = r => results.Add(r);
    }

    private static double SongTime => GameManager.Sound.SongTime;

    /// <summary>곡 시간이 time이 될 때까지 기다린다 (일시정지 중에는 곡 시간이 멈춘다).</summary>
    private static IEnumerator WaitSongTime(double time, float timeoutSeconds = 30f)
    {
        float deadline = TestSpeed.Deadline(timeoutSeconds);
        while (SongTime < time)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"곡 시간 {time:0.000}초 대기 시간 초과 (지금 {SongTime:0.000}초)");
            yield return null;
        }
    }

    /// <summary>목표 시각 바로 앞까지 기다렸다가 목표 시각으로 누른다.</summary>
    private IEnumerator PressAt(int lane, double time)
    {
        yield return WaitSongTime(time - InjectLeadSeconds);
        Assert.Less(SongTime, time + 0.03, $"누를 시각 {time:0.000}초를 이미 지났습니다 (지금 {SongTime:0.000}초)");
        scene.TestPress(lane, time);
    }

    private IEnumerator ReleaseAt(int lane, double time)
    {
        yield return WaitSongTime(time - InjectLeadSeconds);
        Assert.Less(SongTime, time + 0.03, $"뗄 시각 {time:0.000}초를 이미 지났습니다 (지금 {SongTime:0.000}초)");
        scene.TestRelease(lane, time);
    }

    /// <summary>노트가 판정될 때까지 기다린다.</summary>
    private IEnumerator WaitJudged(int noteIndex, float timeoutSeconds = 15f)
    {
        float deadline = TestSpeed.Deadline(timeoutSeconds);
        while (!judge.IsJudged(noteIndex))
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"노트 {noteIndex} 판정 대기 시간 초과");
            yield return null;
        }
    }

    /// <summary>라인의 nth번째 롱노트 번호 (라인 안에서 시간 순)</summary>
    private int LongIndex(int lane, int nth = 0)
    {
        for (int i = 0; i < judge.TotalCount; i++)
        {
            if (judge.Notes[i].Lane == lane && judge.Notes[i].IsLong && nth-- == 0) return i;
        }
        Assert.Fail($"라인 {lane}에 롱노트가 없습니다");
        return -1;
    }

    private int ShortIndex(int lane, int nth = 0)
    {
        for (int i = 0; i < judge.TotalCount; i++)
        {
            if (judge.Notes[i].Lane == lane && !judge.Notes[i].IsLong && nth-- == 0) return i;
        }
        Assert.Fail($"라인 {lane}에 숏노트가 없습니다");
        return -1;
    }

    private int CountTicks(int noteIndex) => results.FindAll(r => r.NoteIndex == noteIndex && r.Kind == JudgeKind.Tick).Count;
    private JudgeResult Final(int noteIndex) => results.Find(r => r.NoteIndex == noteIndex && (r.Kind == JudgeKind.LongFinal || r.Kind == JudgeKind.Short));
    private bool HasStart(int noteIndex, out JudgeResult start)
    {
        start = results.Find(r => r.NoteIndex == noteIndex && r.Kind == JudgeKind.LongStart);
        return results.Exists(r => r.NoteIndex == noteIndex && r.Kind == JudgeKind.LongStart);
    }

    /// <summary>지금까지 낸 롱노트 끝 키음 수 (씬 전체 누적이라 단계마다 시작 값을 빼서 본다)</summary>
    private int EndKeySounds => Get<int>(scene, "longEndKeySoundCount");

    private string Describe(string label, int noteIndex)
    {
        JudgeResult final = Final(noteIndex);
        string start = HasStart(noteIndex, out JudgeResult s) ? $"{s.Type}({s.DeltaMs:+0.0;-0.0}ms)" : "없음";
        return $"[LongNoteTest] {label}: 시작 {start}, 끝 {final.EndType}({final.DeltaMs:+0.0;-0.0}ms), 종합 {final.Type}, 틱 {CountTicks(noteIndex)}/{judge.Notes[noteIndex].TickCount}, " +
               $"콤보 {score.Combo} (최대 {score.MaxCombo}), 끝 키음 {EndKeySounds}, 점수 {score.Score}";
    }

    /// <summary>계속 버튼과 같은 경로로 재개하고 카운트다운이 끝날 때까지 기다린다.</summary>
    private IEnumerator Resume()
    {
        Call(scene, "OnClickResume");
        float deadline = TestSpeed.Deadline(GameConstants.Pause.CountdownSeconds + 3f);
        while (Get<bool>(scene, "isPaused"))
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "재개 대기 시간 초과");
            yield return null;
        }
    }

    // ───── 인게임 항목 ─────

    /// <summary>
    /// 판정 경로(TestPress/TestRelease → 판정 → 점수·콤보·끝 키음)와 노트 뷰를 한 채보로 한 번 플레이해 확인한다. 곡 시간 약 18초.
    /// 레인·박: P1 L0 6~8 · P2① L1 9.5~11.5 · P2② L2 12.5~14.5 · P3 L3 15.5~17.5 · P5 L1 19~21 · P4 L0 22.5~24.5 · P6 L2 26~28 ·
    /// P9 L3 29.5~31.5 + 숏 31.75 · P13 L1·L2 33.5/37.5/41.5부터.
    /// 콤보를 절대값으로 보는 단계(P1 첫 패턴, P3·P6 MISS, P5는 P3 MISS 바로 뒤)는 그 순서에 맞춰 놓았다.
    /// P4·P6의 "+120ms 전에는 판정 없음"은 배율 2.0에서도 보이도록 판정된 프레임의 오차(DeltaMs = 판정한 곡 시간 − 기준 시각)가 120ms보다 큰지로 본다
    /// (경계 ±0.1ms는 EditMode LongNoteJudgeTests.LateRelease_AutoGoodBoundary · StartMiss_ThenPressIsEmptyHit가 확인).
    /// </summary>
    [UnityTest]
    public IEnumerator LongNote_JudgePathAndViews()
    {
        ChartData chart = Chart(
            Long(6f, 8f, 0),                          // P1·P11
            Long(9.5f, 11.5f, 1),                     // P2①
            Long(12.5f, 14.5f, 2),                    // P2②
            Long(15.5f, 17.5f, 3),                    // P3
            Long(19f, 21f, 1),                        // P5
            Long(22.5f, 24.5f, 0),                    // P4
            Long(26f, 28f, 2),                        // P6
            Long(29.5f, 31.5f, 3), Short(31.75f, 3)); // P9
        // P13: 롱노트 끝 뒤 같은 라인 숏노트 +1/4·+1/2·+1박 (라인 1·2)
        float[] gaps = { 0.25f, 0.5f, 1f };
        const float P13Start = 33.5f;
        for (int i = 0; i < gaps.Length; i++)
        {
            float start = P13Start + i * 4f;
            chart.notes.Add(Long(start, start + 2f, 1));
            chart.notes.Add(Short(start + 2f + gaps[i], 1));
            chart.notes.Add(Long(start, start + 2f, 2));
            chart.notes.Add(Short(start + 2f + gaps[i], 2));
        }
        yield return StartPlay(chart);

        // ── 1. P1·P11: 정확히 누르고 떼기 → 종합 PERFECT, 틱 전부, 콤보 1 + 틱. 누르는 동안 머리(아래 끝 + 숏노트 높이 ÷ 2)가 판정선, 위 끝은 내려온다
        {
            const string S = "[1 P1 정확히 누르고 떼기] ";
            int n = LongIndex(0);
            PlayNote note = judge.Notes[n];
            int keyBase = EndKeySounds;

            yield return PressAt(0, note.Time);

            // P11: 누르는 동안 막대 위치 두 번 샘플
            yield return WaitSongTime(note.Time + 0.2);
            LongNoteView view = Get<LongNoteView[]>(Get<NoteLayer>(scene, "noteLayer"), "longViewByNote")[n];
            GearView gear = Get<GearView>(scene, "gear");
            float bottom1 = view.BottomY, top1 = view.TopY, head1 = view.HeadY;
            yield return WaitSongTime(note.Time + 0.5);
            float bottom2 = view.BottomY, top2 = view.TopY, head2 = view.HeadY;
            Debug.Log($"[LongNoteTest] P11 표시: 판정선 {gear.JudgeLineY:0.000}, 아래 끝 {bottom1:0.000} → {bottom2:0.000} (머리 중심 {head1:0.000} → {head2:0.000}), 위 끝 {top1:0.000} → {top2:0.000}");

            yield return ReleaseAt(0, note.EndTime);
            yield return WaitJudged(n);
            Debug.Log(Describe("P1 정확히 누르고 떼기", n));

            JudgeResult final = Final(n);
            Assert.AreEqual(JudgeType.Perfect, final.Type, S + "종합");
            Assert.AreEqual(note.TickCount, CountTicks(n), S + "틱 전부 인정");
            Assert.AreEqual(7, note.TickCount, S + "2박 롱노트 틱 7개");
            Assert.AreEqual(1 + note.TickCount, score.Combo, S + "콤보 = 1 + 틱 (첫 패턴)");
            Assert.AreEqual(1, EndKeySounds - keyBase, S + "끝 키음");

            // 11/20 정정: 몸통 아래 끝 = 머리 가운데 = 판정선 (누르는 동안 머리 고정)
            Assert.AreEqual(gear.JudgeLineY, head1, 0.01, S + "P11: 누르는 동안 머리 중심이 판정선");
            Assert.AreEqual(gear.JudgeLineY, head2, 0.01, S + "P11: 머리는 판정선에 고정");
            Assert.AreEqual(gear.JudgeLineY, bottom1, 0.01, S + "P11: 몸통 아래 끝 = 머리 가운데");
            Assert.AreEqual(gear.JudgeLineY, bottom2, 0.01, S + "P11: 몸통 아래 끝도 고정");
            Assert.Less(top2, top1, S + "P11: 위 끝은 계속 내려온다");
        }

        // ── 2. P2: 끝 ±120ms 안에서 떼면 시작 판정 그대로 ① 시작 +60 / 끝 +0 → GREAT (끝이 올려 주지 않음) ② 시작 +0 / 끝 −100 → PERFECT (끝이 깎지 않음)
        {
            const string S = "[2 P2 끝 범위 안 뗌] ";
            int a = LongIndex(1), b = LongIndex(2);

            yield return PressAt(1, judge.Notes[a].Time + 0.060);
            yield return ReleaseAt(1, judge.Notes[a].EndTime);
            yield return PressAt(2, judge.Notes[b].Time);
            yield return ReleaseAt(2, judge.Notes[b].EndTime - 0.100);
            yield return WaitJudged(b);

            Debug.Log(Describe("P2① 시작 +60 / 끝 +0", a));
            Debug.Log(Describe("P2② 시작 +0 / 끝 −100", b));
            Assert.AreEqual(JudgeType.Great, Final(a).StartType, S + "① 시작");
            Assert.AreEqual(JudgeType.Great, Final(a).EndType, S + "① 끝 판정 = 시작 판정");
            Assert.AreEqual(JudgeType.Great, Final(a).Type, S + "①");
            Assert.AreEqual(JudgeType.Perfect, Final(b).StartType, S + "② 시작");
            Assert.AreEqual(JudgeType.Perfect, Final(b).EndType, S + "② 끝 판정 = 시작 판정");
            Assert.AreEqual(JudgeType.Perfect, Final(b).Type, S + "②");
        }

        // ── 3. P3: 끝 −130ms에 뗌 → 끝 MISS·종합 MISS, 그 순간 콤보 0, 남은 틱 미인정
        {
            const string S = "[3 P3 일찍 뗌] ";
            int n = LongIndex(3);
            PlayNote note = judge.Notes[n];
            int keyBase = EndKeySounds;

            yield return PressAt(3, note.Time);
            yield return ReleaseAt(3, note.EndTime - 0.130);
            yield return WaitJudged(n);
            int maxComboAtRelease = score.MaxCombo;
            yield return WaitSongTime(note.EndTime + 0.3);
            Debug.Log(Describe("P3 끝 −130ms에 뗌", n));

            int expectedTicks = 0;
            for (int i = 0; i < note.TickCount; i++) if (note.GetTickTime(i) <= note.EndTime - 0.130) expectedTicks++;

            Assert.AreEqual(JudgeType.Miss, Final(n).EndType, S + "끝");
            Assert.AreEqual(JudgeType.Miss, Final(n).Type, S + "종합");
            Assert.AreEqual(0, score.Combo, S + "종합 MISS 순간 콤보 0");
            Assert.AreEqual(expectedTicks, CountTicks(n), S + "뗀 시각까지의 틱만");
            Assert.AreEqual(6, expectedTicks, S + "뗀 시각까지의 틱 수");
            Assert.AreEqual(maxComboAtRelease, score.MaxCombo, S + "뗀 뒤 틱이 더 들어오지 않는다");
            Assert.AreEqual(1, EndKeySounds - keyBase, S + "뗄 때 끝 키음");
        }

        // ── 4. P5: 시작 +110ms에 누름 (첫 틱 +99.6ms 이미 지남) → 시작 GOOD, 지난 틱도 인정, 콤보 1 + 전체 틱 (P3 MISS로 콤보 0에서 시작)
        {
            const string S = "[4 P5 늦게 누름] ";
            int n = LongIndex(1, 1);
            PlayNote note = judge.Notes[n];

            yield return PressAt(1, note.Time + 0.110);
            yield return ReleaseAt(1, note.EndTime);
            yield return WaitJudged(n);
            Debug.Log(Describe("P5 시작 +110ms", n) + $", 첫 틱 시작 +{(note.GetTickTime(0) - note.Time) * 1000:0.0}ms");

            Assert.IsTrue(HasStart(n, out JudgeResult start), S + "시작 판정 있음");
            Assert.AreEqual(JudgeType.Good, start.Type, S + "시작 GOOD");
            Assert.Less(note.GetTickTime(0), note.Time + 0.110, S + "첫 틱은 누르기 전에 지났다");
            Assert.AreEqual(note.TickCount, CountTicks(n), S + "지난 첫 틱 포함 전부");
            Assert.AreEqual(1 + note.TickCount, score.Combo, S + "콤보 = 1 + 전체 틱");
            Assert.AreEqual(JudgeType.Good, Final(n).Type, S + "종합");
        }

        // ── 5. P4: 떼지 않음 → 끝 +120ms 지나 자동 끝 GOOD, 종합 GOOD, 그 순간 끝 키음
        {
            const string S = "[5 P4 끝까지 누름] ";
            int n = LongIndex(0, 1);
            PlayNote note = judge.Notes[n];
            int keyBase = EndKeySounds;

            yield return PressAt(0, note.Time);
            // 판정되기 전 프레임마다 끝 키음이 없는지 본다 (옛 +110ms 한 번 확인 대신, 배율과 상관없이 판정 직전 프레임까지)
            int soundsBeforeJudge = 0;
            float deadline = TestSpeed.Deadline(15f);
            while (!judge.IsJudged(n))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, S + "판정 대기 시간 초과");
                soundsBeforeJudge = Math.Max(soundsBeforeJudge, EndKeySounds - keyBase);
                yield return null;
            }
            double judgedAt = SongTime;
            Debug.Log(Describe("P4 끝까지 누름", n) + $", 판정 전 끝 키음 {soundsBeforeJudge}, 판정된 프레임 곡 시간 끝 +{(judgedAt - note.EndTime) * 1000:0.0}ms");

            Assert.Greater(Final(n).DeltaMs, 120.0, S + "끝 +120ms 전에는 판정 없음 (판정된 프레임 오차 > 120ms)");
            Assert.AreEqual(0, soundsBeforeJudge, S + "판정 전에는 끝 키음 없음");
            Assert.AreEqual(JudgeType.Good, Final(n).EndType, S + "끝 GOOD");
            Assert.AreEqual(JudgeType.Good, Final(n).Type, S + "종합 GOOD");
            Assert.IsFalse(Final(n).IsHit, S + "시간이 지나 낸 판정");
            Assert.AreEqual(1, EndKeySounds - keyBase, S + "자동 GOOD 순간 끝 키음");
            Assert.AreEqual(note.TickCount, CountTicks(n), S + "틱 전부");
        }

        // ── 6. P6·P11: 시작 놓침 → +120ms 지나 바로 종합 MISS, Missed(회색), 몸통 도중 누름은 빈 타격, 콤보 0
        {
            const string S = "[6 P6 시작 놓침] ";
            int n = LongIndex(2, 1);
            PlayNote note = judge.Notes[n];
            int keyBase = EndKeySounds;

            yield return WaitJudged(n);
            double judgedAt = SongTime;
            int countAfterMiss = results.Count;

            yield return PressAt(2, note.Time + 0.4);
            yield return null;
            LongNoteView view = Get<LongNoteView[]>(Get<NoteLayer>(scene, "noteLayer"), "longViewByNote")[n];
            Color bodyColor = view != null ? view.transform.Find("Body").GetComponent<SpriteRenderer>().color : Color.clear;
            Debug.Log(Describe("P6 시작 놓침", n) + $", 판정된 프레임 시작 +{(judgedAt - note.Time) * 1000:0.0}ms, 상태 {judge.GetLongState(n)}, 몸통 색 {bodyColor}, 도중 누름 뒤 결과 수 {results.Count - countAfterMiss}");

            Assert.Greater(Final(n).DeltaMs, 120.0, S + "+120ms 전에는 판정 없음 (판정된 프레임 오차 > 120ms)");
            Assert.AreEqual(JudgeKind.LongFinal, Final(n).Kind, S + "바로 종합 판정");
            Assert.AreEqual(JudgeType.Miss, Final(n).Type, S + "종합 MISS");
            Assert.IsFalse(HasStart(n, out _), S + "시작 판정 없음");
            Assert.AreEqual(LongNoteState.Missed, judge.GetLongState(n), S + "Missed");
            Assert.AreEqual(countAfterMiss, results.Count, S + "도중 누름은 빈 타격");
            Assert.IsFalse(judge.TryGetHeld(2, out _), S + "누르는 롱노트 없음");
            Assert.AreEqual(0, score.Combo, S + "콤보 0");
            Assert.AreEqual(0, CountTicks(n), S + "틱 없음");
            Assert.IsNotNull(view, S + "회색으로 계속 내려가는 중");
            Assert.AreEqual(UITheme.Current.longNoteMissed, bodyColor, S + "P11: 시작 MISS 색 (UITheme)");
            Assert.AreEqual(0, EndKeySounds - keyBase, S + "시작 MISS는 끝 키음 없음");
        }

        // ── 7. P9: 롱노트를 누른 채 같은 라인 누름 → 판정 없음 (다음 노트 미판정)
        {
            const string S = "[7 P9 누르는 중 같은 라인] ";
            int n = LongIndex(3, 1), next = ShortIndex(3);
            PlayNote note = judge.Notes[n];

            yield return PressAt(3, note.Time);
            yield return PressAt(3, note.EndTime - 0.04);
            int countAfterPress = results.FindAll(r => r.NoteIndex == next).Count;
            double deltaToNext = (note.EndTime - 0.04 - judge.Notes[next].Time) * 1000.0;
            yield return ReleaseAt(3, note.EndTime);
            yield return PressAt(3, judge.Notes[next].Time);
            yield return WaitJudged(next);
            Debug.Log(Describe("P9 누르는 중 같은 라인", n) + $", 누른 동안 같은 라인 누름(다음 노트까지 {deltaToNext:0.0}ms) 뒤 다음 노트 결과 {countAfterPress}개, 다음 노트 {Final(next).Type}");

            Assert.AreEqual(0, countAfterPress, S + "누르는 동안 같은 라인 다음 노트는 판정하지 않는다");
            Assert.AreEqual(JudgeType.Perfect, Final(n).Type, S + "롱노트");
            Assert.AreEqual(JudgeType.Perfect, Final(next).Type, S + "뗀 뒤 다음 노트는 판정");
        }

        // ── 8. P13 (기록용, 세부 규칙 7번 미정): 롱노트 끝 뒤 같은 라인 숏노트 +1/4·+1/2·+1박.
        //    ① 라인 1: 롱노트를 끝 +0에 떼고 숏노트를 +0에 누름  ② 라인 2: 롱노트 시작을 놓치고 숏노트를 −60ms에 누름. 통과·실패 없이 판정 결과만 기록한다.
        //    라인 1·2 롱노트는 앞 단계(P2·P5 / P2·P6)에 2개씩 있으므로 2번째부터 센다
        {
            const int LongBase = 2;
            List<(double time, int lane, bool press)> inputs = new List<(double, int, bool)>();
            for (int i = 0; i < gaps.Length; i++)
            {
                int l1 = LongIndex(1, LongBase + i), s1 = ShortIndex(1, i), s2 = ShortIndex(2, i);
                inputs.Add((judge.Notes[l1].Time, 1, true));
                inputs.Add((judge.Notes[l1].EndTime, 1, false));
                inputs.Add((judge.Notes[s1].Time, 1, true));
                inputs.Add((judge.Notes[s2].Time - 0.060, 2, true));
            }
            inputs.Sort((x, y) => x.time.CompareTo(y.time));
            foreach (var input in inputs)
            {
                if (input.press) yield return PressAt(input.lane, input.time);
                else yield return ReleaseAt(input.lane, input.time);
            }
            yield return WaitJudged(ShortIndex(2, gaps.Length - 1));
            yield return WaitSongTime(judge.Notes[ShortIndex(2, gaps.Length - 1)].Time + 0.2);

            StringBuilder table = new StringBuilder("[LongNoteTest] P13 기록 (간격 | ① 롱노트 종합 · 숏노트 | ② 롱노트 종합 · 숏노트)\n");
            for (int i = 0; i < gaps.Length; i++)
            {
                int l1 = LongIndex(1, LongBase + i), s1 = ShortIndex(1, i), l2 = LongIndex(2, LongBase + i), s2 = ShortIndex(2, i);
                string Fmt(int idx) => judge.IsJudged(idx) ? $"{Final(idx).Type}({Final(idx).DeltaMs:+0.0;-0.0}ms{(Final(idx).IsHit ? "" : ", 놓침")})" : "판정 없음";
                double gapMs = (judge.Notes[s1].Time - judge.Notes[l1].EndTime) * 1000.0;
                table.Append($"  +{gaps[i]}박({gapMs:0.0}ms) | ① {Fmt(l1)} · {Fmt(s1)} | ② {Fmt(l2)} · {Fmt(s2)}\n");
            }
            Debug.Log(table.ToString());
            Assert.Pass(table.ToString());
        }
    }

    /// <summary>
    /// 누르는 중 일시정지 두 가지를 한 번 플레이로 차례로 본다 (라인 0: 6~9박, 라인 1: 12~15박).
    /// ① P7: 눌린 채 재개 → 유지 이어짐, 끝 +0 뗌 → PERFECT, 일시정지 동안 틱 안 늘어남
    /// ② P8: 일시정지 중 뗌(무시) → 뗀 채 재개 → 재개 순간 끝 판정 (끝 MISS → 종합 MISS)
    /// </summary>
    [UnityTest]
    public IEnumerator LongNote_PauseResume()
    {
        yield return StartPlay(Chart(Long(6f, 9f, 0), Long(12f, 15f, 1)));

        // ── 1. P7: 눌린 채 재개
        {
            const string S = "[1 P7 눌린 채 재개] ";
            int n = LongIndex(0);
            PlayNote note = judge.Notes[n];

            yield return PressAt(0, note.Time);
            yield return WaitSongTime(note.Time + 0.3);
            scene.OnBack();
            Assert.IsTrue(Get<bool>(scene, "isPaused"), S + "일시정지");
            int ticksAtPause = CountTicks(n);
            double pausedAt = SongTime;
            yield return new WaitForSecondsRealtime(1f);
            int ticksAfterWait = CountTicks(n);
            double songTimeAfterWait = SongTime;

            Set(scene, "isLaneHeldForResume", (Func<int, bool>)(lane => true));
            yield return Resume();
            bool heldAfterResume = judge.TryGetHeld(0, out _);

            yield return ReleaseAt(0, note.EndTime);
            yield return WaitJudged(n);
            Debug.Log(Describe("P7 눌린 채 재개", n) + $", 일시정지 곡 시간 {pausedAt:0.000} → 1초 뒤 {songTimeAfterWait:0.000}, 틱 {ticksAtPause} → {ticksAfterWait}, 재개 뒤 누르는 중 {heldAfterResume}");

            Assert.AreEqual(ticksAtPause, ticksAfterWait, S + "일시정지 동안 틱 안 늘어남");
            Assert.AreEqual(pausedAt, songTimeAfterWait, 1e-6, S + "곡 시간 멈춤");
            Assert.IsTrue(heldAfterResume, S + "재개 뒤 유지 이어짐");
            Assert.AreEqual(JudgeType.Perfect, Final(n).Type, S + "종합");
            Assert.AreEqual(note.TickCount, CountTicks(n), S + "틱 전부");
        }

        // ── 2. P8: 뗀 채 재개
        {
            const string S = "[2 P8 뗀 채 재개] ";
            int n = LongIndex(1);
            PlayNote note = judge.Notes[n];
            int keyBase = EndKeySounds;

            yield return PressAt(1, note.Time);
            yield return WaitSongTime(note.Time + 0.3);
            scene.OnBack();
            Assert.IsTrue(Get<bool>(scene, "isPaused"), S + "일시정지");
            double pausedAt = SongTime;
            scene.TestRelease(1, pausedAt);
            yield return null;
            bool heldAfterPausedRelease = judge.TryGetHeld(1, out _);

            Set(scene, "isLaneHeldForResume", (Func<int, bool>)(lane => false));
            yield return Resume();
            Debug.Log(Describe("P8 뗀 채 재개", n) + $", 일시정지 곡 시간 {pausedAt:0.000}, 일시정지 중 뗀 뒤 누르는 중 {heldAfterPausedRelease}");

            Assert.IsTrue(heldAfterPausedRelease, S + "일시정지 중 뗌은 무시");
            Assert.IsTrue(judge.IsJudged(n), S + "재개 순간 끝 판정");
            Assert.AreEqual(JudgeType.Miss, Final(n).EndType, S + "끝 MISS");
            Assert.AreEqual(JudgeType.Miss, Final(n).Type, S + "종합 MISS");
            Assert.AreEqual((pausedAt - note.EndTime) * 1000.0, Final(n).DeltaMs, 1.0, S + "재개 순간(멈춘 곡 시간)을 뗀 시각으로");
            Assert.AreEqual(0, score.Combo, S + "콤보 0");
            Assert.AreEqual(1, EndKeySounds - keyBase, S + "끝 키음");
        }
    }

    /// <summary>
    /// 자동 플레이 한 번으로 두 채보 패턴을 같이 본다 (P10: 6~12.5박, P16: 14~18박 = 옛 P16을 8박 뒤로).
    /// - P10: 숏·롱 섞인 채보 → 1,000,000점, AP, FC, 최대 콤보 = 노트 + 틱, 끝 키음 = 롱노트 수, 결과 씬
    /// - P16: 이어지는 노트 패턴 → MISS 0, 최대 콤보 = 가능한 최대 콤보 (같은 시각 뗌 먼저, 누름 나중)
    /// 점수·AP·FC·최대 콤보·끝 키음은 두 패턴을 합친 채보 전체로 본다.
    /// </summary>
    [UnityTest]
    public IEnumerator LongNote_AutoPlay()
    {
        const float P16Shift = 8f;
        ChartData chart = Chart(
            // P10
            Short(6f, 0), Short(6.5f, 1), Short(7f, 2),
            Long(7f, 9f, 3), Long(8f, 8.25f, 0), Long(9f, 10f + 1f / 3f, 1),
            Short(9.5f, 2), Short(10f, 0),
            Long(11f, 12f, 0), Long(11f, 12f, 3), Short(11.5f, 1), Short(12.5f, 2),
            // P16 (이어지는 노트)
            Long(6f + P16Shift, 7f + P16Shift, 0), Short(7f + P16Shift, 0), Short(7.5f + P16Shift, 0),
            Long(6f + P16Shift, 7f + P16Shift, 1), Long(7f + P16Shift, 8f + P16Shift, 1), Long(8f + P16Shift, 8.25f + P16Shift, 1),
            Long(8.25f + P16Shift, 8.5f + P16Shift, 1), Short(8.5f + P16Shift, 1),
            Long(6.5f + P16Shift, 7f + 1f / 3f + P16Shift, 2), Long(7f + 1f / 3f + P16Shift, 9f + P16Shift, 2), Short(9f + P16Shift, 2),
            Long(7f + P16Shift, 9f + P16Shift, 3), Long(9f + P16Shift, 10f + P16Shift, 3));
        int longCount = chart.notes.FindAll(x => x.type == NoteData.TypeLong).Count;

        yield return StartPlay(chart, true);
        float deadline = TestSpeed.Deadline(20f);
        while (!judge.AllJudged)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "자동 플레이 대기 시간 초과");
            yield return null;
        }
        yield return null;

        int possible = judge.TotalCount + judge.TotalTicks;
        Debug.Log($"[LongNoteTest] P10·P16 자동 플레이: 노트 {judge.TotalCount}(롱 {longCount}), 틱 {judge.TotalTicks}, 점수 {score.Score}, P/G/Go/M {score.PerfectCount}/{score.GreatCount}/{score.GoodCount}/{score.MissCount}, " +
                  $"최대 콤보 {score.MaxCombo}/{score.MaxPossibleCombo}, AP {score.IsAllPerfect}, FC {score.IsFullCombo}, 끝 키음 {EndKeySounds}");

        // P16
        Assert.AreEqual(0, score.MissCount, "[P16] MISS 0");
        Assert.AreEqual(judge.TotalCount + judge.TotalTicks, score.MaxPossibleCombo, "[P16] 가능한 최대 콤보 = 노트 + 틱");
        Assert.AreEqual(score.MaxPossibleCombo, score.MaxCombo, "[P16] 최대 콤보 = 가능한 최대 콤보");
        // P10
        Assert.AreEqual(1000000, score.Score, "[P10] 점수");
        Assert.IsTrue(score.IsAllPerfect, "[P10] AP");
        Assert.IsTrue(score.IsFullCombo, "[P10] FC");
        Assert.AreEqual(possible, score.MaxCombo, "[P10] 최대 콤보 = 노트 + 틱");
        Assert.AreEqual(possible, score.MaxPossibleCombo, "[P10] 가능한 최대 콤보");
        Assert.AreEqual(longCount, EndKeySounds, "[P10] 끝 키음 = 롱노트 수");

        // 결과 씬으로 넘어가는지 (모든 노트 판정 뒤 3초)
        deadline = TestSpeed.Deadline(8f);
        while (UnityEngine.Object.FindFirstObjectByType<ResultScene>() == null)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "[P10] 결과 씬 대기 시간 초과");
            yield return null;
        }
        scene = null;
    }

    /// <summary>
    /// 앞 롱노트 끝 = 다음 노트 시작(T)을 한 채보로 본다. 배속은 처음에 x1.0으로 맞춘다 (P15 그림 기준).
    /// ① P14 (6~15박, 라인 0~2): 판정 (11/25). 다음 노트가 숏노트(앞 박)·롱노트(뒤 박)인 경우를 같이 본다.
    ///    라인 0: T − 30ms 뗌 · T + 10ms 누름 → PERFECT, 라인 1: T + 50ms 뗌 · T + 70ms 누름 → GREAT, 라인 2: 계속 누름 → 자동 GOOD · 다음 노트 MISS.
    /// ② P15 (18~20박, 라인 0·1 = 옛 P15를 12박 뒤로): 롱노트 그림 (11/25 결정 변경). 내려오는 중 · 누르는 동안 모두 몸통 위 끝 = 끝 시각 T 위치(= T 숏노트 가운데, 1px 이내),
    ///    몸통 위 끝이 판정선에 닿는 곡 시간 = 끝 시각, x1.0에서 1/4박 롱노트 몸통 길이 0 이상, 다음 노트 머리가 앞 몸통보다 앞에 그려진다.
    /// P14의 MISS 수는 P15 노트가 판정되기 전에 본다.
    /// </summary>
    [UnityTest]
    public IEnumerator LongNote_TouchingNotes()
    {
        const float P15Shift = 12f;
        List<NoteData> notes = new List<NoteData>();
        for (int lane = 0; lane < 3; lane++)
        {
            float start = 6f + lane * 0.5f;
            notes.Add(Long(start, start + 2f, lane));
            notes.Add(Short(start + 2f, lane));
            notes.Add(Long(start + 5f, start + 7f, lane));
            notes.Add(Long(start + 7f, start + 8f, lane));
        }
        notes.Add(Long(6f + P15Shift, 8f + P15Shift, 0));
        notes.Add(Short(8f + P15Shift, 0));
        notes.Add(Long(7.5f + P15Shift, 7.75f + P15Shift, 1));
        notes.Add(Short(7.75f + P15Shift, 1));
        yield return StartPlay(Chart(notes.ToArray()));
        NoteLayer layer = Get<NoteLayer>(scene, "noteLayer");
        layer.SetScrollMultiplier(1f);

        // ── 1. P14: 판정
        {
            const string S = "[1 P14 이어지는 노트 판정] ";
            List<(double time, int lane, bool press)> inputs = new List<(double, int, bool)>();
            for (int lane = 0; lane < 3; lane++)
            {
                for (int part = 0; part < 2; part++)
                {
                    PlayNote first = judge.Notes[LongIndex(lane, part)];
                    PlayNote next = judge.Notes[part == 0 ? ShortIndex(lane) : LongIndex(lane, 2)];
                    Assert.AreEqual(first.EndTime, next.Time, 1e-9, S + "앞 롱노트 끝 = 다음 노트 시작");
                    inputs.Add((first.Time, lane, true));
                    if (lane == 2)
                    {
                        inputs.Add((first.EndTime + 0.2, lane, false)); // 자동 GOOD 뒤에 뗌
                        continue;
                    }
                    inputs.Add((first.EndTime + (lane == 0 ? -0.030 : 0.050), lane, false));
                    inputs.Add((next.Time + (lane == 0 ? 0.010 : 0.070), lane, true));
                    if (next.IsLong) inputs.Add((next.EndTime, lane, false));
                    else inputs.Add((next.Time + 0.2, lane, false));
                }
            }
            inputs.Sort((x, y) => x.time.CompareTo(y.time));
            foreach (var input in inputs)
            {
                if (input.press) yield return PressAt(input.lane, input.time);
                else yield return ReleaseAt(input.lane, input.time);
            }
            for (int lane = 0; lane < 3; lane++) yield return WaitJudged(LongIndex(lane, 2));

            StringBuilder table = new StringBuilder("[LongNoteTest] P14 이어지는 노트 (라인 | 다음 노트 | 앞 롱노트 종합 · 틱 | 다음 노트)\n");
            for (int lane = 0; lane < 3; lane++)
            {
                for (int part = 0; part < 2; part++)
                {
                    int a = LongIndex(lane, part), b = part == 0 ? ShortIndex(lane) : LongIndex(lane, 2);
                    table.Append($"  라인 {lane} | {(part == 0 ? "숏" : "롱")} | {Final(a).Type}({Final(a).DeltaMs:+0.0;-0.0}ms) 틱 {CountTicks(a)}/{judge.Notes[a].TickCount} | " +
                                 $"{Final(b).Type}({Final(b).DeltaMs:+0.0;-0.0}ms) 틱 {CountTicks(b)}/{judge.Notes[b].TickCount}\n");
                }
            }
            table.Append($"  최대 콤보 {score.MaxCombo}, P/G/Go/M {score.PerfectCount}/{score.GreatCount}/{score.GoodCount}/{score.MissCount}");
            Debug.Log(table.ToString());

            JudgeType[] expectedFirst = { JudgeType.Perfect, JudgeType.Perfect, JudgeType.Good };
            JudgeType[] expectedNext = { JudgeType.Perfect, JudgeType.Great, JudgeType.Miss };
            for (int lane = 0; lane < 3; lane++)
            {
                for (int part = 0; part < 2; part++)
                {
                    int a = LongIndex(lane, part), b = part == 0 ? ShortIndex(lane) : LongIndex(lane, 2);
                    string label = S + $"라인 {lane} {(part == 0 ? "숏" : "롱")}";
                    Assert.AreEqual(expectedFirst[lane], Final(a).Type, label + " 앞 롱노트");
                    Assert.AreEqual(judge.Notes[a].TickCount, CountTicks(a), label + " 앞 롱노트 틱 전부");
                    Assert.AreEqual(expectedNext[lane], Final(b).Type, label + " 다음 노트");
                    Assert.AreEqual(lane == 2 ? 0 : judge.Notes[b].TickCount, CountTicks(b), label + " 다음 노트 틱");
                    Assert.Less(judge.Notes[a].GetTickTime(judge.Notes[a].TickCount - 1), judge.Notes[b].Time - 0.05, label + " 마지막 틱은 다음 노트와 겹치지 않는다");
                }
            }
            Assert.AreEqual(2, score.MissCount, S + "MISS 수 (P15 노트 판정 전)");
        }

        // ── 2. P15: 그림 (라인 0: 4번째 롱노트 · 2번째 숏노트, 라인 1: 4번째 롱노트 = 1/4박)
        {
            const string S = "[2 P15 이어지는 노트 그림] ";
            int n = LongIndex(0, 3), s = ShortIndex(0, 1), q = LongIndex(1, 3);
            PlayNote note = judge.Notes[n];
            GearView gear = Get<GearView>(scene, "gear");
            LongNoteView[] longViews = Get<LongNoteView[]>(layer, "longViewByNote");
            NoteView[] shortViews = Get<NoteView[]>(layer, "viewByNote");
            yield return WaitSongTime(note.Time - 0.5);
            yield return null;

            float px = gear.UnitsPerReferencePx;
            float GapPx() => (shortViews[s].transform.localPosition.y - longViews[n].TopY) / px;
            float InsetPx() => (gear.JudgeLineY + (float)(note.EndTime - layer.LastRefreshSongTime) * layer.ScrollSpeed - longViews[n].TopY) / px;
            // 몸통 위 끝이 이 속도로 내려와 판정선에 닿는 곡 시간 − 끝 시각 (ms)
            double TouchErrorMs() => (layer.LastRefreshSongTime + (longViews[n].TopY - gear.JudgeLineY) / layer.ScrollSpeed - note.EndTime) * 1000.0;
            float fallingGap = GapPx(), fallingInset = InsetPx();
            double fallingTouchMs = TouchErrorMs();
            float quarterBody = longViews[q].Body.size.y / px;
            int bodyOrder = longViews[n].Body.sortingOrder, headOrder = shortViews[s].GetComponent<SpriteRenderer>().sortingOrder;

            yield return PressAt(0, note.Time);
            yield return WaitSongTime(note.Time + 0.3);
            yield return null;
            float heldGap = GapPx(), heldInset = InsetPx(), heldHead = longViews[n].HeadY, heldBottom = longViews[n].BottomY;
            double heldTouchMs = TouchErrorMs();

            // 끝 시각 앞뒤: 몸통이 보이는 마지막 프레임은 끝 시각 앞, 길이 0인 첫 프레임은 끝 시각 뒤다. 머리는 뗄 때까지 남는다
            yield return WaitSongTime(note.EndTime - 0.1);
            double lastVisible = double.NaN, firstZero = double.NaN;
            float deadline = TestSpeed.Deadline(5f);
            while (double.IsNaN(firstZero))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, S + "몸통 길이 0 대기 시간 초과");
                yield return null;
                if (longViews[n].Body.size.y > 0f) lastVisible = layer.LastRefreshSongTime;
                else firstZero = layer.LastRefreshSongTime;
            }
            bool stillHeld = judge.GetLongState(n) == LongNoteState.Held;
            float endBody = longViews[n] != null ? longViews[n].Body.size.y / px : -1f;
            float endHead = longViews[n] != null ? longViews[n].HeadY : float.NaN;
            scene.TestRelease(0, note.EndTime + 0.05);

            Debug.Log($"[LongNoteTest] P15 그림 (x1.0): T 숏노트 가운데 − 몸통 위 끝 = 내려오는 중 {fallingGap:0.000}px · 누르는 동안 {heldGap:0.000}px, 끝 시각 위치 − 몸통 위 끝 = {fallingInset:0.000}px · {heldInset:0.000}px, " +
                      $"판정선에 닿는 시각 − 끝 시각 = {fallingTouchMs:0.000}ms · {heldTouchMs:0.000}ms (몸통 마지막 프레임 {(lastVisible - note.EndTime) * 1000.0:0.0}ms, 길이 0 첫 프레임 {(firstZero - note.EndTime) * 1000.0:+0.0}ms), " +
                      $"1/4박 롱노트 몸통 {quarterBody:0.00}px, 끝 시각 뒤 몸통 {endBody:0.00}px(누르는 중 {stillHeld}), 순서 몸통 {bodyOrder} < 머리 {headOrder}");

            Assert.AreEqual(0f, fallingGap, 1f, S + "내려오는 중");
            Assert.AreEqual(0f, heldGap, 1f, S + "누르는 동안");
            Assert.AreEqual(0f, fallingInset, 1f, S + "내려오는 중: 몸통 위 끝 = 끝 시각 위치");
            Assert.AreEqual(0f, heldInset, 1f, S + "누르는 동안: 몸통 위 끝 = 끝 시각 위치");
            Assert.AreEqual(0.0, fallingTouchMs, 1.0, S + "판정선에 닿는 시각 = 끝 시각 (내려오는 중)");
            Assert.AreEqual(0.0, heldTouchMs, 1.0, S + "판정선에 닿는 시각 = 끝 시각 (누르는 동안)");
            Assert.LessOrEqual(lastVisible, note.EndTime, S + "몸통은 끝 시각까지 보인다");
            Assert.GreaterOrEqual(firstZero, note.EndTime - 0.001, S + "끝 시각 전에 몸통이 사라지지 않는다");
            Assert.GreaterOrEqual(quarterBody, 0f, S + "1/4박 롱노트 몸통 길이");
            Assert.AreEqual(gear.JudgeLineY, heldHead, 0.001f, S + "누르는 동안 머리 = 판정선");
            Assert.AreEqual(gear.JudgeLineY, heldBottom, 0.001f, S + "누르는 동안 몸통 아래 끝 = 판정선");
            Assert.IsTrue(stillHeld, S + "늦게 떼는 중");
            Assert.AreEqual(0f, endBody, 0.001f, S + "몸통 길이 0");
            Assert.AreEqual(gear.JudgeLineY, endHead, 0.001f, S + "머리는 뗄 때까지 판정선");
            Assert.Less(bodyOrder, headOrder, S + "다음 노트 머리가 앞 몸통보다 앞");
        }
    }

    /// <summary>
    /// P12: 숏노트만 있는 채보 자동 플레이 (롱노트 작업 전 숏노트 동작과 같은지).
    /// 공식 채보는 Critical Velocity EASY 하나뿐이고 롱노트가 있으므로, 그 채보를 불러와 롱노트를 뺀 숏노트만의 채보를 테스트 안에서 만든다
    /// (공식 채보 파일은 고치지 않는다). 기대값은 남긴 숏노트 수에서 계산한다: 판정 수 = 최대 콤보 = 숏노트 수, 1,000,000점, ALL PERFECT.
    /// </summary>
    [UnityTest, Category("Slow")]
    public IEnumerator P12_ShortNoteOnlyRegression()
    {
        Assert.IsTrue(ChartRepository.TryLoad(TestCharts.OfficialSongId, TestCharts.OfficialChartId, ChartType.Official, out ChartData official, out string error), error);
        ChartData chart = CreateShortNoteOnlyChart(official);
        int shortCount = chart.notes.Count;
        Assert.Greater(shortCount, 0, "숏노트가 있어야 한다");
        Assert.Less(shortCount, official.notes.Count, "원래 채보에는 롱노트가 있다 (뺀 것이 있어야 숏노트만 조건을 확인한다)");
        yield return StartPlay(chart, true, TestCharts.OfficialSongId);
        Assert.AreEqual(0, judge.TotalTicks, "롱노트 유지 틱 없음");
        Img_JudgePanel panel = Get<Img_JudgePanel>(Get<Canvas_InGame>(scene, "canvas"), "judgePanel");
        Assert.AreEqual("0.00%", Get<TMPro.TMP_Text>(panel, "rate").text, "자동 플레이 시작: 판정 전 RATE 0%");

        float deadline = TestSpeed.Deadline(200f);
        while (!judge.AllJudged)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "자동 플레이 대기 시간 초과");
            yield return null;
        }
        Debug.Log($"[LongNoteTest] P12 Critical Velocity EASY 숏노트만 (원래 노트 {official.notes.Count}개 중 숏노트 {shortCount}개): 판정 {judge.TotalCount}, 점수 {score.Score}, " +
                  $"최대 콤보 {score.MaxCombo}, AP {score.IsAllPerfect}, 노트 풀 추가 생성 {Get<NoteLayer>(scene, "noteLayer").GrowCount}");

        Assert.AreEqual(shortCount, judge.TotalCount);
        Assert.AreEqual(shortCount, score.MaxCombo);
        Assert.AreEqual(1000000, score.Score);
        Assert.IsTrue(score.IsAllPerfect);
        Assert.AreEqual(PlayRank.AP, score.Rank, "전부 PERFECT → 랭크 AP (기획서 2-1 5), 11/18)");
        Assert.AreEqual(PlayRank.AP, ResultData.FromScore(score).rank, "결과로 넘기는 랭크도 AP");
    }

    /// <summary>공식 채보를 복사해 롱노트를 뺀다 (불러온 채보 객체는 고치지 않는다)</summary>
    private static ChartData CreateShortNoteOnlyChart(ChartData source)
    {
        ChartData copy = JsonUtility.FromJson<ChartData>(JsonUtility.ToJson(source));
        copy.type = ChartData.TypeCustom;
        copy.chartName = "숏노트만 (Critical Velocity EASY에서)";
        copy.notes = copy.notes.FindAll(note => note.type == NoteData.TypeShort);
        return copy;
    }
}
