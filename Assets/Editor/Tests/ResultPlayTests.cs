using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 결과 화면 실제 씬 확인 (기획서 3-5 결과 11/17 · 3-3 랭크·FC 표시 11/18, EnterPlayMode 방식). 결과 씬에 ResultData를 직접 넣는다.
/// 다시 하기·돌아가기 데이터는 테스트 플레이(기록을 남기지 않음)로 만든다. 표시 확인은 들어온 뒤 Canvas_Result.Init을 원하는 결과로 다시 부른다
/// (결과 씬은 들어올 때 기록을 갱신하며 신기록 여부를 덮어쓰므로).
/// 한 테스트(Result_BadgeNewRecordRank_KeysToInGameSongSelectEditor) 안에서 단계별로 확인한다:
/// - [1 뱃지] 나만의 채보 결과 → CUSTOM 뱃지 + 채보 이름 · 배경 일러스트, 공식 결과 → 난이도 뱃지(메뉴용 색), 채보 이름 숨김,
///   판정 · FAST/SLOW 이름 이미지 · 개수 글자 · 색 · 막대 비율 (옛 R1)
/// - [2 NEW RECORD] 정확도만 신기록인 결과 → RATE 옆에만 NEW RECORD, 테스트 플레이는 띄우지 않음 (옛 R2)
/// - [3 랭크 · FC] AP → Rank_AP (높이 150) + FC(폭 78) + 곡 끝 연출 ALL PERFECT / S·FC → Rank_S 150×150 + FC + FULL COMBO / FC 아님 → FC 숨김 (옛 RankDisplayPlayTests K2)
/// - [4 키] F5 → 곡 선택 시작과 같은 경로(InGameLauncher.Start)로 인게임, 다시 들어와 Enter → 곡 선택, 테스트 플레이 결과 Enter → 에디터 (옛 R3)
/// </summary>
[PlayerDataGuard]
public class ResultPlayTests
{
    private const float SizeTolerance = 0.05f;

    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    [SetUp]
    public void SetUp()
    {
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
    }

    [TearDown]
    public void TearDown()
    {
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
    }

    [UnityTest]
    public IEnumerator Result_BadgeNewRecordRank_KeysToInGameSongSelectEditor()
    {
        yield return new EnterPlayMode();
        PrepareInput();
        try
        {
            // ───── [1 뱃지] 옛 R1: 나만의 채보 결과로 들어와 CUSTOM 뱃지 → 공식 결과로 Init ─────
            const string S1 = "[1 뱃지] ";
            yield return LoadAndWait(GameConstants.Scenes.Result, CreateResult(true));
            Canvas_Result canvas = Object.FindFirstObjectByType<Canvas_Result>();
            UITheme theme = UITheme.Current;

            Assert.AreEqual(GameConstants.Play.ChartBadgeCustomText, canvas.ChartBadgeLabel, S1 + "나만의 채보 → CUSTOM 뱃지");
            Assert.AreEqual((Color32)theme.difficultyCustom, (Color32)canvas.ChartBadgeColor, S1 + "CUSTOM #8B7FD1");
            Assert.IsTrue(canvas.IsChartNameShown, S1 + "채보 이름 표시");
            Assert.AreEqual("결과 확인용 채보", canvas.ChartNameLabel, S1 + "채보 이름");
            Assert.IsNotNull(canvas.GetComponentInChildren<MenuBackground>(true).Blur.FrontImage.texture, S1 + "배경 일러스트 (곡 로딩 오버레이 것 말고 결과 화면 것)");

            ResultData official = CreateResult(false);
            official.chartType = ChartType.Official;
            official.difficulty = GameConstants.Chart.DifficultyNormal;
            canvas.Init(official, null, null);
            Assert.AreEqual(GameConstants.Chart.DifficultyNormal, canvas.ChartBadgeLabel, S1 + "공식 → 난이도 뱃지");
            Assert.AreEqual((Color32)theme.difficultyNormal, (Color32)canvas.ChartBadgeColor, S1 + "메뉴용 NORMAL #2F7FC8");
            Assert.IsFalse(canvas.IsChartNameShown, S1 + "공식 채보는 채보 이름 숨김");
            Assert.AreEqual(0.75f, canvas.FastRatio, 1e-5f, S1 + "FAST 30 : SLOW 10");

            // 판정 이름 · FAST/SLOW 이름 = 인게임과 같은 판정 이미지 (11/19), 개수는 따로 된 글자
            official.fastCount = 9;
            official.slowCount = 6;
            canvas.Init(official, null, null);
            UnityEngine.UI.Image[] titles = canvas.JudgeTitles;
            Sprite[] expected =
            {
                JudgeSprites.Get(JudgeType.Perfect, JudgeSpriteSet.Menu), JudgeSprites.Get(JudgeType.Great, JudgeSpriteSet.Menu), JudgeSprites.Get(JudgeType.Good, JudgeSpriteSet.Menu), JudgeSprites.Get(JudgeType.Miss, JudgeSpriteSet.Menu),
                JudgeSprites.Get(FastSlow.Fast, JudgeSpriteSet.Menu), JudgeSprites.Get(FastSlow.Slow, JudgeSpriteSet.Menu)
            };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.IsNotNull(titles[i], $"{S1}이름 이미지 {i}");
                Assert.AreSame(expected[i], titles[i].sprite, S1 + titles[i].name + " 이미지");
                float scale = expected[i] == JudgeSprites.Get(FastSlow.Fast, JudgeSpriteSet.Menu) || expected[i] == JudgeSprites.Get(FastSlow.Slow, JudgeSpriteSet.Menu)
                    ? GameConstants.Result.FastSlowImageScale : GameConstants.Result.JudgeImageScale;
                Assert.AreEqual(JudgeSprites.DisplaySize(expected[i], scale), titles[i].rectTransform.sizeDelta, S1 + titles[i].name + " 크기 = 원본 × 배율");
                Assert.IsTrue(titles[i].preserveAspect && !titles[i].raycastTarget, S1 + titles[i].name + " Preserve Aspect 켬 · Raycast 끔");
            }
            TMPro.TMP_Text[] counts = canvas.JudgeCountTexts;
            Assert.AreEqual("9", counts[4].text, S1 + "FAST 개수만");
            Assert.AreEqual("6", counts[5].text, S1 + "SLOW 개수만");
            Assert.AreEqual((Color32)theme.judgeFast, (Color32)counts[4].color, S1 + "FAST 개수 색");
            Assert.AreEqual((Color32)theme.judgeSlow, (Color32)counts[5].color, S1 + "SLOW 개수 색");
            Assert.AreEqual(0.6f, canvas.FastRatio, 1e-5f, S1 + "막대 비율 9 : 6");

            // ───── [2 NEW RECORD] 옛 R2: 정확도만 신기록 → RATE 옆에만 ─────
            const string S2 = "[2 NEW RECORD] ";
            ResultData result = CreateResult(false);
            result.hadPreviousRecord = true;
            result.previousBestScore = 960000;
            result.isNewBestScore = false;
            result.isNewBestAccuracy = true;
            result.isNewMaxCombo = false;
            canvas.Init(result, null, null);
            Assert.IsFalse(canvas.IsNewScoreShown, S2 + "점수 옆 NEW RECORD 없음");
            Assert.IsTrue(canvas.IsNewRateShown, S2 + "RATE 옆에만 NEW RECORD");
            Assert.IsFalse(canvas.IsNewComboShown, S2 + "MAX COMBO 옆 NEW RECORD 없음");

            result.isTestPlay = true;
            canvas.Init(result, null, null);
            Assert.IsFalse(canvas.IsNewRateShown, S2 + "테스트 플레이는 NEW RECORD를 띄우지 않음");

            // ───── [3 랭크 · FC] 옛 RankDisplayPlayTests K2 ─────
            const string S3 = "[3 랭크 · FC] ";
            // AP: 모두 PERFECT → Rank_AP (높이 150, 가로로 김) + FC, 곡 끝 연출은 ALL PERFECT
            ScoreCalculator ap = Judges(4, 0, 0, 0);
            canvas.Init(CreateRankResult(ap), null, null);
            Assert.AreEqual(PlayRank.AP, ap.Rank, S3 + "모두 PERFECT = AP");
            Assert.AreEqual("Rank_AP", canvas.RankImage.Sprite.name, S3 + "AP 이미지");
            Assert.AreEqual(150f, canvas.RankImage.Size.y, SizeTolerance, S3 + "높이 150");
            Assert.Greater(canvas.RankImage.Size.x, 200f, S3 + "AP는 가로로 김");
            Assert.LessOrEqual(canvas.RankImage.Size.x, 240f + SizeTolerance, S3 + "랭크 칸 240 안");
            Assert.IsTrue(canvas.FullComboImage.IsShown, S3 + "AP면 FC도");
            Assert.AreEqual(78f, canvas.FullComboImage.Size.x, SizeTolerance, S3 + "FC 폭 78");
            Assert.AreEqual(ClearType.AllPerfect, ClearBannerRules.Select(false, false, ap.PerfectCount, ap.MissCount, ap.JudgedCount, ap.TotalNotes), S3 + "곡 끝 연출 ALL PERFECT");
            string apLog = $"AP {canvas.RankImage.Size.x:0.0}×{canvas.RankImage.Size.y:0.0}, FC {canvas.FullComboImage.Size.x:0.0}×{canvas.FullComboImage.Size.y:0.0}";

            // S · FC: 7개 중 GREAT 1개 = 957142 → Rank_S 150×150 + FC, 곡 끝 연출 FULL COMBO
            ScoreCalculator s = Judges(6, 1, 0, 0);
            canvas.Init(CreateRankResult(s), null, null);
            Assert.AreEqual(PlayRank.S, s.Rank, S3 + "GREAT 1개 = S");
            Assert.AreEqual("Rank_S", canvas.RankImage.Sprite.name, S3 + "S 이미지");
            Assert.AreEqual(150f, canvas.RankImage.Size.x, SizeTolerance, S3 + "S는 정사각형");
            Assert.AreEqual(150f, canvas.RankImage.Size.y, SizeTolerance, S3 + "S 높이 150");
            Assert.IsTrue(canvas.FullComboImage.IsShown, S3 + "S · FC → FC 보임");
            Assert.AreEqual(ClearType.FullCombo, ClearBannerRules.Select(false, false, s.PerfectCount, s.MissCount, s.JudgedCount, s.TotalNotes), S3 + "곡 끝 연출 FULL COMBO");

            // FC 아님 (MISS 1개) → FC 숨김
            ScoreCalculator miss = Judges(3, 0, 0, 1);
            canvas.Init(CreateRankResult(miss), null, null);
            Assert.AreEqual("Rank_" + miss.Rank, canvas.RankImage.Sprite.name, S3 + "MISS 판 랭크 이미지");
            Assert.IsFalse(canvas.FullComboImage.IsShown, S3 + "FC 아님 → FC 숨김");
            Debug.Log($"[ResultPlayTest] [3 랭크 · FC] 결과 {apLog}, S {canvas.RankImage.Size.x:0.0}, MISS → {miss.Rank} FC 숨김");

            // ───── [4 키] 옛 R3: F5 → 곡 선택 시작과 같은 경로 ─────
            const string S4 = "[4 키] ";
            ResultData retryResult = CreateResult(false);
            yield return LoadAndWait(GameConstants.Scenes.Result, retryResult);
            canvas = Object.FindFirstObjectByType<Canvas_Result>();
            CollectionAssert.AreEqual(new[] { "F5 다시 하기", "Enter ESC 곡 선택으로" }, canvas.KeyGuide.Describe(), S4 + "키 안내 (곡 선택으로)");
            Assert.AreEqual(GameConstants.KeyGuide.ToSongSelect, canvas.ReturnLabel, S4 + "돌아가기 글자");
            int starts = InGameLauncher.StartCount;
            yield return Tap(Key.F5);
            Assert.AreEqual(starts + 1, InGameLauncher.StartCount, S4 + "다시 하기 = InGameLauncher.Start (곡 선택 시작과 같은 함수)");
            Assert.AreSame(retryResult.retryEntry.testPlay.chart, InGameLauncher.LastStartedEntry.testPlay.chart, S4 + "같은 채보로 다시 하기");
            Assert.AreNotSame(retryResult.retryEntry, InGameLauncher.LastStartedEntry, S4 + "다시 하기 데이터의 복사본으로 시작");
            yield return WaitScene(GameConstants.Scenes.InGame);

            // Enter → 곡 선택
            yield return LoadAndWait(GameConstants.Scenes.Result, CreateResult(false));
            yield return Tap(Key.Enter);
            yield return WaitScene(GameConstants.Scenes.SongSelect);

            // 테스트 플레이 결과 Enter → 에디터
            yield return LoadAndWait(GameConstants.Scenes.Result, CreateResult(true));
            canvas = Object.FindFirstObjectByType<Canvas_Result>();
            Assert.AreEqual(GameConstants.KeyGuide.ToEditor, canvas.ReturnLabel, S4 + "테스트 플레이 → 에디터로");
            CollectionAssert.AreEqual(new[] { "F5 다시 하기", "Enter ESC 에디터로" }, canvas.KeyGuide.Describe(), S4 + "키 안내 (에디터로)");
            yield return Tap(Key.Enter);
            yield return WaitScene(GameConstants.Scenes.Editor);
        }
        finally
        {
            ReleaseAll();
        }
        yield return new ExitPlayMode();
    }

    // ───── 결과 데이터 ─────

    /// <summary>
    /// 결과 데이터. 다시 하기는 테스트 플레이(기록 안 남김). testPlayResult면 테스트 플레이 결과(돌아가기 = 에디터), 아니면 돌아가기 = 곡 선택.
    /// </summary>
    private static ResultData CreateResult(bool testPlayResult)
    {
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            songId = TestCharts.OfficialSongId,
            type = ChartData.TypeCustom,
            chartName = "결과 확인용 채보",
            difficulty = string.Empty,
            level = 3,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData> { new NoteData { beat = 4f, lane = 0, type = NoteData.TypeShort } }
        };
        TestPlayData testPlay = new TestPlayData { songId = chart.songId, chart = chart, startBeat = 0f };
        InGameEntryData retry = new InGameEntryData
        {
            songId = chart.songId,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            testPlay = testPlay
        };

        SongData song = null;
        foreach (SongData candidate in GameManager.Songs.Songs) if (candidate.SongId == TestCharts.OfficialSongId) song = candidate;

        ScoreCalculator score = new ScoreCalculator(1);
        score.Add(JudgeType.Perfect);
        ResultData data = ResultData.FromScore(score);
        data.songId = chart.songId;
        data.songTitle = song != null ? song.Title : "Critical Velocity";
        data.artist = song != null ? song.Artist : string.Empty;
        data.cover = song != null ? song.Cover : null;
        data.background = song != null ? song.Background : null;
        data.chartType = ChartType.Custom;
        data.chartName = chart.chartName;
        data.level = chart.level;
        data.scrollMultiplier = 5.5f;
        data.fastCount = 30;
        data.slowCount = 10;
        data.isTestPlay = testPlayResult;
        data.retryEntry = retry;
        data.returnTarget = testPlayResult
            ? new ResultReturnTarget { sceneName = GameConstants.Scenes.Editor, sceneData = testPlay.CreateEditorEntry(1f), buttonLabel = GameConstants.Play.ReturnToEditorLabel }
            : new ResultReturnTarget
            {
                sceneName = GameConstants.Scenes.SongSelect,
                sceneData = new SongSelectEntryData { songId = TestCharts.OfficialSongId },
                buttonLabel = GameConstants.Play.ReturnToSongSelectLabel
            };
        return data;
    }

    /// <summary>판정 개수로 만든 점수 (옛 RankDisplayPlayTests)</summary>
    private static ScoreCalculator Judges(int perfect, int great, int good, int miss)
    {
        ScoreCalculator score = new ScoreCalculator(perfect + great + good + miss);
        for (int i = 0; i < perfect; i++) score.Add(JudgeType.Perfect);
        for (int i = 0; i < great; i++) score.Add(JudgeType.Great);
        for (int i = 0; i < good; i++) score.Add(JudgeType.Good);
        for (int i = 0; i < miss; i++) score.Add(JudgeType.Miss);
        return score;
    }

    /// <summary>랭크 · FC 확인용 공식 채보 테스트 플레이 결과 (기록을 남기지 않음, 옛 RankDisplayPlayTests.CreateResult). Init에만 쓴다</summary>
    private static ResultData CreateRankResult(ScoreCalculator score)
    {
        SongData song = GameManager.Songs.Find(TestCharts.OfficialSongId);
        ResultData data = ResultData.FromScore(score);
        data.songId = TestCharts.OfficialSongId;
        data.songTitle = song != null ? song.Title : "Critical Velocity";
        data.artist = song != null ? song.Artist : string.Empty;
        data.cover = song != null ? song.Cover : null;
        data.background = song != null ? song.Background : null;
        data.chartType = ChartType.Official;
        data.difficulty = GameConstants.Chart.DifficultyNormal;
        data.level = 7;
        data.isTestPlay = true;
        data.returnTarget = new ResultReturnTarget
        {
            sceneName = GameConstants.Scenes.SongSelect,
            sceneData = new SongSelectEntryData { songId = TestCharts.OfficialSongId },
            buttonLabel = GameConstants.Play.ReturnToSongSelectLabel
        };
        return data;
    }
}
