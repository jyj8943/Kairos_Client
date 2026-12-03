using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 곡 끝 → 결과 (12/3, 기획서 3-4 「곡 끝 → 결과」) 실제 씬 확인 (EnterPlayMode, 재생 배율 TestSpeed.PlaybackRate, 오버레이 건너뛰기라 결과 시각에 바로 Load).
/// 테스트 안에서 만든 노트 5개짜리 채보를 끝까지 친다. 시각은 모두 판정 뒤 곡 시간(Canvas_InGame.EndWaited = InGameScene 결과 대기 시간).
/// - E1 일반 (마지막 롱노트를 놓침): 진행률 기준 = 롱노트 끝 시각, 판정 전 단조 증가 · 판정 순간 1, 일시정지 진행 바 = 진행 시계, 반짝 0 ~ 0.4초 값,
///   반짝 중 ESC 무시, 배너 · 소리 없음, 암전 시도 2.5초 · 결과 3.0초
/// - E2 FULL COMBO (마지막 노트를 60ms 일찍 쳐 GREAT): 일찍 쳐도 판정 순간 진행률 1, 반짝 0 ~ 0.4초(배너 뒤), 배너 · 소리 판정 순간(0초) 같은 프레임,
///   파문 고리 한 줄 · 두께 3 → 1, 3.1초 뒤 고리 0개, 배너 2.4 · 3.0 · 3.5초 알파 1 · 점선 원만 회전, 암전 시도 3.5초 · 결과 4.0초
/// - E3 ALL PERFECT: E2와 같은 흐름 (AP 소리). 그리고
///   · 처음 판에서 F5 다시 하기(QuickRestart) 직후 ESC → 팝업 없음 · 이동 · 클릭 · 일시정지 · 랭크 소리 0, 새 판으로 계속 (옛 PauseResultSound P2)
///   · 시작 배너 None · 안 돎, 판정 순간 배너 AllPerfect · 돎 · IsClearPlaying (옛 ClearBanner B1 · P2)
///   · 판정 뒤 1.0초: 배너 시간 1.0 ~ 1.2초, 분침 · 시침 12시, 개수 = 전체, 콤보 알파 1 → ESC 무시(일시정지 안 됨 · 팝업 없음 · 소리 0) (옛 B1 · P2)
///   · 판정 뒤 3.3초: 배너 보임 · 고리 0 · 전체 알파 1 · 콤보 알파 1 · 결과 전 (옛 B1)
/// - E4 자동 플레이(테스트 플레이): 반짝은 하고 배너 · 소리 없이 일반 시간 (3.0초). 판정 순간 전부 PERFECT여도 배너 None · 안 돎 · 알파 0 (옛 ClearBanner B2.
///   옛 B2는 직접 쳐서 전부 PERFECT인 테스트 플레이였다. 테스트 플레이 제외 규칙 자체는 EditMode ClearBannerTests가 본다)
/// - 모든 종류: 시작 배너 None, 판정 순간 배너 종류 = 곡 끝 연출 종류, 배너가 도는지 = 배너 있는 종류인지
/// </summary>
[PlayerDataGuard]
public class InGameEndPlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const float EarlyHitSeconds = 0.06f;
    /// <summary>연출이 멈춘(3.1초) 뒤 · 암전(3.5초) 전에 남은 모습을 보는 판정 뒤 곡 시간 (초, 옛 ClearBanner B1)</summary>
    private const float HeldCheckSeconds = 3.3f;

    private SoundManager sound;
    private int move0, click0, pause0, rank0;

    private static readonly float[] FlashReportTimes = { 0f, 0.1f, 0.2f, 0.4f };
    private static readonly float[] BannerReportTimes = { 2.4f, 3.0f, 3.5f };
    /// <summary>시간의 파문 로그 시각 (배너 시간: 고리 시작 1.1 · 1.6 · 2.1, 끝 2.6 · 3.1)</summary>
    private static readonly float[] RippleReportTimes = { 1.1f, 1.6f, 2.1f, 2.6f, 3.1f };

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        InGameScene.TestNormalChart = null;
        yield return new ExitPlayMode();
    }

    // ───── 준비 ─────

    /// <summary>메뉴 소리 카운터를 지금 값으로 기억한다 (옛 PauseResultSound P2)</summary>
    private void MarkSounds()
    {
        sound = GameManager.Sound;
        move0 = sound.UiMovePlayCount;
        click0 = sound.UiClickPlayCount;
        pause0 = sound.PausePlayCount;
        rank0 = sound.RankBadgePlayCount;
    }

    /// <summary>MarkSounds 뒤 이동 · 클릭 · 일시정지 · 랭크 도장 소리가 하나도 없다</summary>
    private void AssertNoMenuSounds(string what)
    {
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
        Assert.AreEqual(0, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
        Assert.AreEqual(0, sound.PausePlayCount - pause0, $"{what}: 일시정지 소리");
        Assert.AreEqual(0, sound.RankBadgePlayCount - rank0, $"{what}: 랭크 도장 소리");
    }

    /// <summary>숏노트 4개 + 마지막 롱노트 1개 (withLongLast) 또는 숏노트 5개</summary>
    private static ChartData Chart(bool withLongLast)
    {
        List<NoteData> notes = new List<NoteData>();
        for (int i = 0; i < 4; i++) notes.Add(new NoteData { beat = 4f + i * 0.5f, lane = i, type = NoteData.TypeShort });
        if (withLongLast) notes.Add(new NoteData { beat = 6.5f, lane = 0, type = NoteData.TypeLong, endBeat = 7.5f });
        else notes.Add(new NoteData { beat = 6.5f, lane = 0, type = NoteData.TypeShort });
        return new ChartData
        {
            version = GameConstants.Chart.CurrentVersion, songId = Song, type = ChartData.TypeCustom, chartName = "곡 끝 확인용",
            keyCount = GameConstants.Editor.LaneCount, level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = notes
        };
    }

    private static IEnumerator Load(InGameEntryData entry, System.Action<InGameScene> done)
    {
        yield return WaitManagers();
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, entry));
        yield return WaitNewPlaying(null, done);
    }

    /// <summary>previous가 아닌 새 InGameScene이 플레이를 시작할 때까지 기다린다</summary>
    private static IEnumerator WaitNewPlaying(InGameScene previous, System.Action<InGameScene> done)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
            if (scene != null && scene != previous && !GameManager.Scene.IsLoading && Get<bool>(scene, "isPlaying"))
            {
                done(scene);
                yield break;
            }
            yield return null;
        }
    }

    private enum Case { Normal, FullCombo, AllPerfect, AutoPlay }

    /// <summary>판정 뒤 한 프레임 모습 (테스트 코루틴은 Update 뒤에 돌아 그 프레임에 적용된 값을 읽는다)</summary>
    private struct Sample
    {
        public float Waited;
        public InGameEndFlashFrame Flash;
        public float RingSize;
        public float StarLength;
        public float DotAlpha;
        public float PercentScale;
        public float Progress;
        public string PercentText;
        public bool BannerVisible;
        public float BannerTime;
        public float BannerAlpha;
        public float LogoAlpha;
        public float ClockAlpha;
        public float CapsuleAlpha;
        public float DashesAngle;
        public int Ripples;
        public float RippleRadius;
        public float RippleThickness;
        public float RippleAlpha;
        public int ClearSounds;
    }

    /// <summary>켜진 첫 고리의 반지름 (px)과 두께 · 알파 (없으면 0)</summary>
    private static float FirstOn(UIRingGraphic[] rings, out float thickness, out float alpha)
    {
        thickness = 0f;
        alpha = 0f;
        if (rings == null) return 0f;
        foreach (UIRingGraphic ring in rings)
        {
            if (ring == null || !ring.enabled) continue;
            thickness = ring.Thickness;
            alpha = ring.color.a;
            return ring.Radius;
        }
        return 0f;
    }

    private static Sample Nearest(List<Sample> samples, float waited)
    {
        Sample best = samples[0];
        foreach (Sample s in samples) if (Mathf.Abs(s.Waited - waited) < Mathf.Abs(best.Waited - waited)) best = s;
        return best;
    }

    private static Sample NearestBanner(List<Sample> samples, float bannerTime)
    {
        Sample best = samples[0];
        foreach (Sample s in samples) if (s.BannerVisible && (!best.BannerVisible || Mathf.Abs(s.BannerTime - bannerTime) < Mathf.Abs(best.BannerTime - bannerTime))) best = s;
        return best;
    }

    private IEnumerator RunCase(Case kind)
    {
        InGameEntryData entry;
        if (kind == Case.AutoPlay)
        {
            entry = new InGameEntryData
            {
                songId = Song, chartType = ChartType.Custom, mode = InGameMode.TestPlay, scrollMultiplier = 1f,
                testPlay = new TestPlayData { songId = Song, chart = Chart(false), startBeat = 0f, autoPlay = true, showResult = true }
            };
        }
        else
        {
            InGameScene.TestNormalChart = Chart(kind == Case.Normal);
            float speed = PlayerDataManager.HasInstance ? GameManager.PlayerData.LastScrollMultiplier : 1f;
            entry = new InGameEntryData { songId = Song, chartType = ChartType.Custom, mode = InGameMode.Normal, scrollMultiplier = speed };
        }

        InGameScene scene = null;
        yield return Load(entry, s => scene = s);

        // F5 다시 하기 직후 (로딩 중): ESC → 팝업 · 소리 0, 새 판으로 계속 (E3, 옛 P2)
        if (kind == Case.AllPerfect)
        {
            const string P2 = "[다시 하기 중 ESC] ";
            MarkSounds();
            Assert.IsTrue((bool)Call(scene, "QuickRestart", "테스트"), P2 + "F5 다시 하기 시작");
            scene.OnBack();
            yield return null;
            Assert.IsFalse(GameManager.UI.HasOpenPopup, P2 + "다시 하기 중 ESC → 팝업 없음");
            AssertNoMenuSounds(P2 + "다시 하기 중 ESC");
            InGameScene.TestNormalChart = Chart(false);
            InGameScene old = scene;
            yield return WaitNewPlaying(old, s => scene = s);
        }

        NoteJudge judge = Get<NoteJudge>(scene, "judge");
        Canvas_InGame canvas = Get<Canvas_InGame>(scene, "canvas");
        Popup_Pause pause = Get<Popup_Pause>(scene, "pausePopup");
        ClearBanner banner = canvas.Banner;
        StringBuilder log = new StringBuilder($"[InGameEndPlayTest] {kind} (재생 배율 x{TestSpeed.CurrentRate})\n");
        Assert.AreEqual(ClearType.None, banner.Type, "[시작] 연출 없음");
        Assert.IsFalse(banner.IsPlaying, "[시작] 배너 안 돎");

        // 진행률 기준 = 마지막 노트 끝 시각 (롱노트는 끝)
        double lastEnd = 0;
        foreach (PlayNote n in judge.Notes) lastEnd = System.Math.Max(lastEnd, n.EndTime);
        Assert.AreEqual(lastEnd, scene.LastNoteTime, 1e-9, "진행률 기준 = 판정 노트의 마지막 끝 시각");
        if (kind == Case.Normal) Assert.Greater(lastEnd, judge.Notes[judge.Notes.Count - 1].Time, "마지막이 롱노트면 끝 시각");
        log.AppendLine($"마지막 노트 시각 {scene.LastNoteTime:0.000}초 (마지막 노트 시작 {judge.Notes[judge.Notes.Count - 1].Time:0.000}초)");

        // 노트 치기 · 진행률 단조 증가
        float deadline = TestSpeed.Deadline(30f);
        int soundsBefore = GameManager.Sound.ClearPlayCount;
        float lastRatio = -1f;
        bool pauseChecked = kind != Case.Normal;
        int noteIndex = 0;
        double judgedFrameSongTime = -1;
        float ratioAtJudge = -1f;
        while (!judge.AllJudged)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "판정 대기 시간 초과");
            double now = GameManager.Sound.SongTime;
            float ratio = scene.CurrentProgressRatio;
            Assert.GreaterOrEqual(ratio, lastRatio - 1e-6f, $"곡 시간 {now:0.000}초 진행률 단조 증가");
            lastRatio = ratio;

            // 일시정지 진행 바 = 진행 시계 (E1, 두 번째 노트 무렵 한 번)
            if (!pauseChecked && noteIndex == 2)
            {
                pauseChecked = true;
                Call(scene, "RequestPause", "테스트");
                Assert.IsTrue(Get<bool>(scene, "isPaused"), "일시정지");
                float clock = scene.CurrentProgressRatio;
                Assert.AreEqual(clock, pause.ProgressRatio, 1e-5f, "일시정지 진행 바 = 진행 시계 진행률");
                Assert.AreEqual(InGameHudRules.ProgressRatio(GameManager.Sound.SongTime, scene.LastNoteTime, false), pause.ProgressRatio, 1e-5f, "곡 시간 ÷ 마지막 노트 시각");
                Assert.AreEqual(clock, canvas.Progress, 0.01f, "진행 시계 호 fill (1px 단위 갱신)");
                log.AppendLine($"일시정지: 곡 시간 {GameManager.Sound.SongTime:0.000}초, 진행 시계 {clock:0.0000} (호 {canvas.Progress:0.0000} · {canvas.ProgressText}), 일시정지 진행 바 {pause.ProgressRatio:0.0000}");
                Call(scene, "OnClickResume");
                float resumeDeadline = Time.realtimeSinceStartup + GameConstants.Pause.CountdownSeconds + 3f;
                while (Get<bool>(scene, "isPaused"))
                {
                    Assert.Less(Time.realtimeSinceStartup, resumeDeadline, "재개 대기 시간 초과");
                    yield return null;
                }
                continue;
            }

            if (kind != Case.AutoPlay && noteIndex < judge.Notes.Count)
            {
                PlayNote note = judge.Notes[noteIndex];
                bool lastNote = noteIndex == judge.Notes.Count - 1;
                if (kind == Case.Normal && lastNote) { noteIndex++; }  // 마지막 롱노트는 놓친다 (MISS)
                else
                {
                    double at = note.Time - (kind == Case.FullCombo && lastNote ? EarlyHitSeconds : 0);
                    if (now >= at)
                    {
                        Assert.IsFalse(Get<bool>(scene, "isPaused"), "[노트 치기] 포커스를 잃어 일시정지되면 안 된다 (옛 ClearBanner B1)");
                        scene.TestPress(note.Lane, at);
                        noteIndex++;
                        if (judge.AllJudged)
                        {
                            judgedFrameSongTime = at;
                            ratioAtJudge = scene.CurrentProgressRatio;
                            if (kind == Case.FullCombo)
                            {
                                Assert.Less(at, scene.LastNoteTime, "마지막 노트를 일찍 쳤다");
                                Assert.AreEqual(1f, ratioAtJudge, "일찍 쳐도 판정 순간 진행률 1");
                            }
                            break;
                        }
                        continue;
                    }
                }
            }
            yield return null;
        }

        // 마지막 노트를 누른 직후(씬의 판정 처리 전): 아직 소리 없음. FC/AP 소리는 씬이 모든 판정을 처리하는 프레임(판정 뒤 0초)에 난다
        Assert.AreEqual(soundsBefore, GameManager.Sound.ClearPlayCount, "씬 판정 처리 전 FC/AP 소리 없음");
        ClearType expected = kind == Case.AllPerfect ? ClearType.AllPerfect : kind == Case.FullCombo ? ClearType.FullCombo : ClearType.None;
        if (kind != Case.FullCombo && kind != Case.AllPerfect)
            log.AppendLine($"판정 순간 진행률 1 (판정 곡 시간 {GameManager.Sound.SongTime:0.000}초)");
        else
            log.AppendLine($"판정 순간 진행률 {ratioAtJudge:0.000} (판정 곡 시간 {judgedFrameSongTime:0.000}초, 마지막 노트 {scene.LastNoteTime:0.000}초{(kind == Case.FullCombo ? $", {EarlyHitSeconds * 1000:0}ms 일찍" : "")})");

        // 판정 뒤 프레임마다 기록
        List<Sample> samples = new List<Sample>();
        bool noonChecked = false, apEscPending = false, apEscChecked = false, heldChecked = false;
        bool escChecked = false;
        double fadeTriedAt = -1;
        int soundCount = 0;
        float soundAt = -1f;
        bool bannerHiddenBeforeSound = true;
        while (!Get<bool>(scene, "isFinished"))
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "결과 대기 시간 초과");
            yield return null;
            if (scene == null || Get<bool>(scene, "isFinished")) break;
            if (canvas.EndWaited < 0f) continue;
            Assert.AreEqual(expected, scene.EndClearType, "곡 끝 연출 종류");
            Assert.AreEqual(1f, scene.CurrentProgressRatio, "판정 뒤 진행률 계속 1");

            Sample s = new Sample
            {
                Waited = canvas.EndWaited,
                Flash = canvas.EndFlash,
                RingSize = canvas.EndFlashRing.rectTransform.sizeDelta.x,
                StarLength = canvas.EndFlashStarVertical.rectTransform.sizeDelta.y,
                DotAlpha = canvas.EndFlashDot.enabled ? canvas.EndFlashDot.color.a : 0f,
                PercentScale = canvas.ProgressLabel.rectTransform.localScale.x,
                Progress = canvas.Progress,
                PercentText = canvas.ProgressText,
                BannerVisible = banner.Frame.Visible,
                BannerTime = banner.Elapsed,
                BannerAlpha = banner.GetComponent<CanvasGroup>().alpha,
                LogoAlpha = banner.Logo.color.a,
                ClockAlpha = banner.Frame.ClockAlpha,
                CapsuleAlpha = banner.Frame.CapsuleAlpha,
                DashesAngle = banner.Frame.DashesAngle,
                Ripples = banner.ActiveRippleCount,
                RippleRadius = FirstOn(banner.Ripples, out float rippleThickness, out float rippleAlpha),
                RippleThickness = rippleThickness,
                RippleAlpha = rippleAlpha,
                ClearSounds = GameManager.Sound.ClearPlayCount - soundsBefore
            };
            samples.Add(s);

            // 판정 순간 첫 프레임: 배너 종류 · 돎 (옛 ClearBanner B1 · B2, PauseResultSound P2)
            if (samples.Count == 1)
            {
                const string J = "[판정 순간] ";
                Assert.AreEqual(expected, banner.Type, J + "배너 종류 = 곡 끝 연출 종류");
                Assert.AreEqual(InGameEndTimeline.HasBanner(expected), banner.IsPlaying, J + "배너 있는 종류만 연출이 돈다");
                if (kind == Case.AllPerfect) Assert.IsTrue(canvas.IsClearPlaying, J + "ALL PERFECT 연출 중");
                if (kind == Case.AutoPlay)
                {
                    Assert.IsTrue(Get<ScoreCalculator>(scene, "score").IsAllPerfect, J + "전부 PERFECT");
                    Assert.AreEqual(ClearType.None, banner.Type, J + "테스트 플레이는 연출 없음");
                    Assert.IsFalse(banner.IsPlaying, J + "테스트 플레이 배너 안 돎");
                    Assert.AreEqual(0f, banner.GetComponent<CanvasGroup>().alpha, J + "테스트 플레이 배너 숨김");
                }
            }

            // ALL PERFECT 연출 1.0초 · ESC · 3.3초 (E3, 옛 ClearBanner B1 · PauseResultSound P2)
            if (kind == Case.AllPerfect)
            {
                if (apEscPending)
                {
                    const string E = "[AP 연출 중 ESC] ";
                    apEscPending = false;
                    apEscChecked = true;
                    Assert.IsFalse(Get<bool>(scene, "isPaused"), E + "ESC로 일시정지되지 않음");
                    Assert.IsFalse(GameManager.UI.HasOpenPopup, E + "일시정지 팝업 안 열림");
                    AssertNoMenuSounds(E + "ALL PERFECT 연출 중 ESC");
                }
                if (!noonChecked && s.Waited >= 1.0f)
                {
                    const string N = "[AP 연출 1.0초] ";
                    noonChecked = true;
                    float atNoon = banner.Elapsed;
                    Assert.That(atNoon, Is.InRange(1.0f, 1.2f), N + "연출 시작(판정 순간)부터 곡 시간으로 1.0초 뒤");
                    Assert.AreEqual(0f, Mathf.DeltaAngle(0f, banner.MinuteHand.rectTransform.localEulerAngles.z), 1e-3f, N + "분침 12시");
                    Assert.AreEqual(0f, Mathf.DeltaAngle(0f, banner.HourHand.rectTransform.localEulerAngles.z), 1e-3f, N + "시침 12시");
                    banner.CountText.ForceMeshUpdate();
                    Assert.AreEqual(judge.Notes.Count.ToString(), banner.CountText.GetParsedText(), N + "개수 = 전체");
                    Assert.AreEqual("/ " + judge.Notes.Count, banner.CountTotal.text, N + "전체 개수");
                    Assert.AreEqual(1f, canvas.Combo.Group.alpha, 1e-4f, N + "연출 중 콤보는 쉬어도 숨지 않음");
                    log.AppendLine($"AP 연출 1.0초 확인 시각 {atNoon:0.000}초 (분침 · 시침 0°, 개수 {banner.CountText.GetParsedText()} {banner.CountTotal.text})");

                    // 연출 중 ESC → 무시 (일시정지 팝업 안 열림, 소리 없음). 결과는 다음 프레임에 본다
                    Assert.IsTrue(canvas.IsClearPlaying, "[AP 연출 중 ESC] ALL PERFECT 연출 중");
                    MarkSounds();
                    LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("곡 끝 연출 중 ESC 무시"));
                    scene.OnBack();
                    apEscPending = true;
                }
                if (!heldChecked && s.Waited >= HeldCheckSeconds)
                {
                    const string H = "[AP 연출 3.3초] ";
                    heldChecked = true;
                    ClearBannerFrame held = banner.Frame;
                    Assert.IsTrue(held.Visible, H + "연출 3.3초 보임");
                    Assert.AreEqual(0, banner.ActiveRippleCount, H + "연출 3.1초 뒤 고리 모두 꺼짐");
                    Assert.AreEqual(1f, held.RootAlpha, 1e-4f, H + "사라지지 않음");
                    Assert.AreEqual(1f, canvas.Combo.Group.alpha, 1e-4f, H + "콤보 숫자 흐려지지 않음");
                    Assert.IsFalse(Get<bool>(scene, "isFinished"), H + "4초 전에는 결과 전");
                    log.AppendLine($"AP 연출 {HeldCheckSeconds}초: 전체 알파 {held.RootAlpha:0.00} · 콤보 알파 {canvas.Combo.Group.alpha:0.00} · 고리 {banner.ActiveRippleCount}");
                }
            }

            // 이미지에 적용된 값 = 순수 함수 값
            InGameEndFlashFrame f = InGameEndTimeline.EvaluateFlash(s.Waited);
            Assert.AreEqual(f.Visible && f.RingAlpha > 0f, canvas.EndFlashRing.enabled, $"{s.Waited:0.000}초 링 켜짐");
            if (f.Visible)
            {
                Assert.AreEqual(InGameEndTimeline.RingImageSize(f.RingRadius), s.RingSize, 1e-3f, "링 크기");
                Assert.AreEqual(f.PercentScale, s.PercentScale, 1e-5f, "100% 크기");
                Assert.AreEqual("100%", s.PercentText, "판정 뒤 100%");
            }
            else Assert.AreEqual(1f, s.PercentScale, 1e-6f, "반짝 밖 100% 원래 크기");

            // 시간의 파문: 켜진 고리 수 = 순수 함수 (배너 시간 기준), 배너 없으면 0
            Assert.AreEqual(s.BannerVisible ? ClearBannerTimeline.ActiveRippleCount(s.BannerTime) : 0, s.Ripples, $"배너 {s.BannerTime:0.000}초 고리 수");
            if (s.Ripples > 0) Assert.That(s.RippleThickness, Is.InRange(ClearBannerTimeline.RippleEndThickness, ClearBannerTimeline.RippleStartThickness), "고리 두께 3 → 1");

            if (s.ClearSounds > soundCount)
            {
                soundCount = s.ClearSounds;
                if (soundAt < 0f) soundAt = s.Waited;
            }
            if (soundCount == 0 && s.BannerVisible) bannerHiddenBeforeSound = false;

            // 반짝 중 ESC 무시 (E1)
            if (kind == Case.Normal && !escChecked && s.Waited >= 0.2f)
            {
                escChecked = true;
                LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex("곡 끝 연출 중 ESC 무시"));
                scene.OnBack();
                Assert.IsFalse(GameManager.UI.HasOpenPopup, "반짝 중 ESC → 일시정지 팝업 안 열림");
                Assert.IsFalse(Get<bool>(scene, "isPaused"), "일시정지 안 됨");
            }
            if (fadeTriedAt < 0 && Get<bool>(scene, "isFadeTried")) fadeTriedAt = s.Waited;
        }
        double finishedAfter = Get<double>(scene, "finishedAfterJudged");
        if (kind == Case.AllPerfect)
        {
            Assert.IsTrue(noonChecked, "[AP 연출 1.0초] 확인한 프레임이 있다");
            Assert.IsTrue(apEscChecked, "[AP 연출 중 ESC] 다음 프레임을 확인했다");
            Assert.IsTrue(heldChecked, "[AP 연출 3.3초] 확인한 프레임이 있다");
        }

        // 반짝 시각별 값
        Assert.Greater(samples.Count, 10, "판정 뒤 프레임 기록");
        log.AppendLine("반짝 (판정 뒤 곡 시간 가장 가까운 프레임): 목표 | 프레임 | p | 호 빛 알파 | 링 반지름 · 알파 · 이미지 | 별 크기 · 이미지 길이 | 점 알파 | 100% 크기 · 글자");
        foreach (float t in FlashReportTimes)
        {
            Sample s = Nearest(samples, t);
            log.AppendLine($"{t:0.0} | {s.Waited:0.000} | {s.Flash.Pulse:0.000} | {s.Flash.GlowAlpha:0.000} | {s.Flash.RingRadius:0.0} · {s.Flash.RingAlpha:0.000} · {s.RingSize:0.0}px | " +
                           $"{s.Flash.StarSize:0.0} · {s.StarLength:0.0}px | {s.DotAlpha:0.000} | {s.PercentScale:0.000} · {s.PercentText}{(s.Flash.Visible ? "" : " (끝)")}");
        }
        Assert.IsTrue(samples.Exists(x => x.Flash.Visible && x.Flash.Pulse > 0.9f), "반짝 최고점 근처 프레임 (모든 종류)");
        Assert.IsFalse(Nearest(samples, 0.45f).Flash.Visible, "0.4초 뒤 반짝 끝");
        if (InGameEndTimeline.HasBanner(expected))
        {
            // FC/AP: 반짝과 배너가 같은 프레임에 같이 보이고, 배너가 시계 카드보다 나중(위)에 그려져 반짝은 배너 뒤
            int together = samples.FindAll(x => x.Flash.Visible && x.BannerVisible).Count;
            Assert.Greater(together, 0, "FC/AP 반짝 중 배너도 보임");
            Assert.IsTrue(samples[0].Flash.Visible && samples[0].BannerVisible, "판정 순간 첫 프레임에 반짝 · 배너 같이 시작");
            Transform bannerT = banner.transform, clockT = canvas.EndFlashRing.transform;
            while (clockT.parent != bannerT.parent) clockT = clockT.parent;
            Assert.Greater(bannerT.GetSiblingIndex(), clockT.GetSiblingIndex(), "배너가 시계 카드 위 (반짝은 배너 뒤)");
            log.AppendLine($"FC/AP: 반짝 · 배너 같이 보인 프레임 {together}개, 그리는 순서 {clockT.name}[{clockT.GetSiblingIndex()}] → ClearBanner[{bannerT.GetSiblingIndex()}] (반짝은 배너 뒤)");
        }

        // 배너 · 소리 · 암전 · 결과
        double fadeAt = InGameEndTimeline.FadeStartSeconds(expected);
        double resultAt = InGameEndTimeline.ResultDelaySeconds(expected);
        Assert.AreEqual(fadeAt, fadeTriedAt, 0.05, $"암전 시도 {fadeAt}초 (테스트는 오버레이를 건너뛰어 결과 시각에 바로 Load)");
        Assert.GreaterOrEqual(finishedAfter, resultAt - 1e-6, $"결과 {resultAt}초");
        Assert.Less(finishedAfter, resultAt + 0.05, $"결과 {resultAt}초에 바로");
        if (InGameEndTimeline.HasBanner(expected))
        {
            Assert.AreEqual(1, soundCount, "FC/AP 소리 한 번");
            Assert.AreEqual(expected, GameManager.Sound.LastClearSfxType);
            Assert.AreEqual(0.0, scene.ClearBannerStartedAfter, 1e-9, "배너 · 소리 = 판정 순간 프레임 (판정 뒤 0초)");
            Assert.AreEqual((float)scene.ClearBannerStartedAfter, soundAt, 1e-4f, "소리와 배너 시작이 같은 프레임");
            Assert.IsTrue(bannerHiddenBeforeSound, "소리 전에는 배너 숨김");
            Sample first = samples.Find(x => x.BannerVisible);
            Assert.AreEqual(first.Waited, first.BannerTime, 1e-4f, "배너 시간 = 판정 뒤 곡 시간 그대로");
            Assert.AreEqual(0f, first.Waited, 1e-6f, "배너가 처음 보인 프레임 = 판정 뒤 0초");
            log.AppendLine($"배너 · 소리 시작: 판정 뒤 {scene.ClearBannerStartedAfter:0.000}초 (배너 처음 보인 프레임 {first.Waited:0.000}초, 배너 시간 {first.BannerTime:0.000}초), 소리 {soundCount}번 ({GameManager.Sound.LastClearSfxType})");

            log.AppendLine("시간의 파문 (배너 시간 가장 가까운 프레임): 목표 | 프레임 (판정 뒤) | 켜진 고리 | 맨 앞 켜진 고리 반지름 · 두께 · 알파");
            foreach (float t in RippleReportTimes)
            {
                Sample s = NearestBanner(samples, t);
                log.AppendLine($"{t:0.0} | {s.BannerTime:0.000} ({s.Waited:0.000}) | {s.Ripples} | {(s.Ripples > 0 ? $"{s.RippleRadius:0.0} · {s.RippleThickness:0.00}px · {s.RippleAlpha:0.000}" : "없음")}");
            }
            Assert.IsTrue(samples.Exists(x => x.BannerVisible && x.Ripples > 0), "고리가 켜진 프레임");
            List<Sample> settled = samples.FindAll(x => x.BannerVisible && x.BannerTime >= ClearBannerTimeline.SettleSeconds);
            Assert.Greater(settled.Count, 0, "3.1초 뒤 프레임");
            Assert.IsTrue(settled.TrueForAll(x => x.Ripples == 0), "연출 3.1초 뒤 고리 모두 꺼짐 (암전 3.5초까지 멈춘 채)");
            List<Sample> gap = settled.FindAll(x => x.Waited < fadeAt);
            log.AppendLine($"연출 멈춤 {ClearBannerTimeline.SettleSeconds:0.0}초 ~ 암전 {fadeAt}초 (멈춘 채 {fadeAt - ClearBannerTimeline.SettleSeconds:0.0}초): 프레임 {gap.Count}개, 켜진 고리 0, 점선 원만 회전");

            log.AppendLine("배너 남음: 배너 시간 목표 | 프레임 (판정 뒤) | 전체 알파 | 글자 · 시계 · 캡슐 알파 | 점선 원 각도");
            float lastDashes = -1f;
            foreach (float t in BannerReportTimes)
            {
                Sample s = NearestBanner(samples, t);
                Assert.AreEqual(t, s.BannerTime, 0.05f, $"배너 {t}초 근처 프레임");
                Assert.AreEqual(1f, s.BannerAlpha, 1e-5f, $"배너 {t}초 전체 알파 1");
                Assert.AreEqual(1f, s.LogoAlpha, 1e-5f, $"배너 {t}초 글자 알파 1");
                Assert.AreEqual(1f, s.ClockAlpha, 1e-5f);
                Assert.AreEqual(1f, s.CapsuleAlpha, 1e-5f);
                Assert.Greater(s.DashesAngle, lastDashes, "점선 원 계속 돎");
                lastDashes = s.DashesAngle;
                log.AppendLine($"{t:0.0} | {s.BannerTime:0.000} ({s.Waited:0.000}) | {s.BannerAlpha:0.00} | {s.LogoAlpha:0.00} · {s.ClockAlpha:0.00} · {s.CapsuleAlpha:0.00} | {s.DashesAngle:0.0}°");
            }
        }
        else
        {
            Assert.AreEqual(0, soundCount, "배너 없는 종류는 소리 없음");
            Assert.IsFalse(samples.Exists(x => x.BannerVisible), "배너 없음");
            Assert.Less(scene.ClearBannerStartedAfter, 0, "배너 시작 없음");
        }
        log.AppendLine($"암전 시도 판정 뒤 {fadeTriedAt:0.000}초 · 결과 진입 {finishedAfter:0.000}초 (기대 {fadeAt} · {resultAt})");
        Debug.Log(log.ToString());

        // 결과 씬까지 넘어가기
        float sceneDeadline = Time.realtimeSinceStartup + 10f;
        while (GameManager.Scene.IsLoading || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameConstants.Scenes.InGame)
        {
            Assert.Less(Time.realtimeSinceStartup, sceneDeadline, "결과 씬 전환 대기 시간 초과");
            yield return null;
        }
        Assert.AreEqual(GameConstants.Scenes.Result, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "결과 씬");
    }

    [UnityTest]
    public IEnumerator E1_Normal_ProgressPauseBar_Flash_ResultAt3()
    {
        yield return RunCase(Case.Normal);
    }

    [UnityTest]
    public IEnumerator E2_FullCombo_EarlyLastHit_BannerSoundAt04_HoldUntilFade_ResultAt4()
    {
        yield return RunCase(Case.FullCombo);
    }

    [UnityTest]
    public IEnumerator E3_AllPerfect_RestartEsc_BannerNoonEscHeld_ResultAt4()
    {
        yield return RunCase(Case.AllPerfect);
    }

    [UnityTest]
    public IEnumerator E4_AutoPlayTestPlay_AllPerfectNoBanner_ResultAt3()
    {
        yield return RunCase(Case.AutoPlay);
    }
}
