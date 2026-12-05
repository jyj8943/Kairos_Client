using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static PlayTestUtil;

/// <summary>
/// 인게임 시작 상태 실제 씬 확인 (기획서 3-4 인게임 톤 · 배경 · 배치 · 판정 이미지 · 시작 메트로놈). 곡이 시작된 직후 몇 초만 본다.
/// InGameStart_Official_BackgroundToneCountIn (공식 채보 Critical Velocity NORMAL 일반 플레이 한 판, 2.0배 약 6초 예상)
/// - [1 메트로놈 예약] 클릭 4개 예약, DSP 시각 = 곡 시간 변환값, 모두 노래 시작 전, 첫 마디선 = 0박 (옛 CountIn C5)
/// - [2 배경 · 앨범 · 뱃지] 배경 소스 = 곡 일러스트, Img_Album = 곡 앨범, NORMAL 뱃지 #2F7FC8, RATE 0.00% · SCORE 0 (옛 InGameTone T1)
/// - [3 배경 · 카드 · BPM · 판정 패널] 덮개 알파 0, MenuBackground 없음, 카드 x1.0 · 100% · 막대 4칸 · 키 이름, BPM 150.07, 배속 2 → 1,
///   판정 패널 판정 이름 이미지 · 크기, 점수 글꼴, 개수 TMP (옛 InGameBackground B1)
/// - [4 와이어프레임] 기어 바탕 98% · 키 칸 알파 1, 판정 글자 이미지(TMP 없음), Txt_Combo 글꼴 · 크기, 카드 한 줄 (옛 InGameBackground B3)
/// - [5 판정선 · 테두리] JudgeLine 이미지 · 크기 · 그리는 순서 · y 900, 테두리 · 틀 · 마름모 위치 (옛 InGameTone T4. 옛 테스트는 테스트 플레이였지만 기어는 모드와 상관없음)
/// - [6 노래 시작] 노래가 시작되면 클릭 4개가 모두 지나감 (옛 CountIn C5)
/// InGameStart_TestPlay_HudJudgeImageBrightness (테스트 플레이, 2.0배 약 12초 예상)
/// - [1 자동 테스트 플레이 HUD] 라인 빛 기둥, CUSTOM · 채보 이름 · Lv.7 · 자동 테스트 플레이 표시, 키 칸 밝아짐, 진행 시계 · 일시정지 멈춤,
///   정보 카드(진행 호 · 바늘 · 퍼센트, FAST/SLOW 막대, 큰 숫자 넘침, 카드 3장 위치) (옛 InGameHud H1)
/// - [2 수동 테스트 플레이 뱃지] CUSTOM 뱃지 #8B7FD1 · 채보 이름 · 테스트 플레이 뱃지 (옛 InGameTone T2)
/// - [3 판정 이미지] 판정별 이미지 · 크기, FAST/SLOW 규칙, 등장 · 퇴장 애니메이션 (옛 JudgeImage J1)
/// - [4 밝기 키] 실제 PgDn(InputSystem 가상 키보드) + 테스트 경로 → 50% · 막대 2칸 · 덮개 0.5 · 저장 (옛 InGameBackground B2)
/// - [5 F5 재시작] 같은 일러스트 텍스처 (옛 T2), 밝기 50% 유지 (옛 B2)
/// - [6 FAST/SLOW · 판정 패널] 일찍 쳐 GREAT → FAST · 패널 개수 · 정확도, 다음 PERFECT에도 FAST 남음 (옛 InGameHud H2)
/// - [7 일시정지 중 밝기 키] 팝업이 열린 동안 PgDn 무시 (옛 InGameBackground B2)
/// 지운 확인: 옛 B1의 "Txt_SpeedChange 오브젝트 없음"은 이미 지운 오브젝트라 지웠다 (사용자 결정).
/// </summary>
[PlayerDataGuard]
public class InGameStartPlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    private const float Tolerance = 1.5f / 255f;
    private const string KartFontName = "NEXON Kart Gothic ExtraBold SDF";
    /// <summary>같은 DSP 시각으로 볼 차이 (초)</summary>
    private const double DspTolerance = 1e-6;
    private const string HudChartName = "배치 확인용 나만의 채보";
    private const string ManualChartName = "톤 확인용 채보";

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return new ExitPlayMode();
    }

    // ───── 준비 ─────

    private static void AssertHex(string hex, Color actual, string message)
    {
        Assert.IsTrue(ColorUtility.TryParseHtmlString("#" + hex, out Color expected));
        Assert.AreEqual(expected.r, actual.r, Tolerance, message + " (r)");
        Assert.AreEqual(expected.g, actual.g, Tolerance, message + " (g)");
        Assert.AreEqual(expected.b, actual.b, Tolerance, message + " (b)");
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    private static TMP_Text FindText(Transform root, string name)
    {
        Transform t = FindDeep(root, name);
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    /// <summary>인게임을 불러와 플레이가 시작될 때까지 기다린다 (OnEnter 뒤 isPlaying)</summary>
    private static IEnumerator LoadPlaying(InGameEntryData entry, string step, System.Action<InGameScene> done)
    {
        yield return WaitManagers();
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, entry), step + "인게임 불러오기 시작");
        yield return WaitNewPlaying(null, step, done);
    }

    /// <summary>previous가 아닌 새 InGameScene이 플레이를 시작할 때까지 기다린다</summary>
    private static IEnumerator WaitNewPlaying(InGameScene previous, string step, System.Action<InGameScene> done)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, step + "인게임 시작 대기 시간 초과");
            if (!GameManager.Scene.IsLoading && SceneManager.GetActiveScene().name == GameConstants.Scenes.InGame)
            {
                InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
                if (scene != null && scene != previous && Get<bool>(scene, "isPlaying"))
                {
                    done(scene);
                    yield break;
                }
            }
            yield return null;
        }
    }

    private static InGameEntryData OfficialEntry()
    {
        return new InGameEntryData
        {
            songId = Song,
            chartId = TestCharts.OfficialChartId,
            chartType = ChartType.Official,
            mode = InGameMode.Normal,
            scrollMultiplier = 1f
        };
    }

    /// <summary>firstBeat부터 1/2박마다 숏노트 count개 (라인 0 → 3 반복)인 나만의 채보</summary>
    private static ChartData CustomChart(string chartName, int level, float firstBeat, int count)
    {
        List<NoteData> notes = new List<NoteData>();
        for (int i = 0; i < count; i++) notes.Add(new NoteData { beat = firstBeat + i * 0.5f, lane = i % 4, type = NoteData.TypeShort });
        return new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            songId = Song,
            type = ChartData.TypeCustom,
            chartName = chartName,
            keyCount = GameConstants.Editor.LaneCount,
            level = level,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = notes
        };
    }

    private static InGameEntryData TestPlayEntry(ChartData chart, bool autoPlay)
    {
        return new InGameEntryData
        {
            songId = Song,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            scrollMultiplier = 1f,
            testPlay = new TestPlayData { songId = Song, chart = chart, startBeat = 0f, autoPlay = autoPlay }
        };
    }

    /// <summary>예약한 클릭 4개: 각 DSP 시각 = 곡 시간 변환값, 예약 효과음 소스 4개</summary>
    private static void AssertFourClicksScheduled(InGameScene scene, string step)
    {
        Assert.IsTrue(scene.UsesCountIn, step + "시작 메트로놈 씀");
        IReadOnlyList<double> songTimes = scene.CountInClickSongTimes;
        IReadOnlyList<double> dspTimes = scene.CountInClickDspTimes;
        Assert.AreEqual(4, songTimes.Count, step + "클릭 곡 시간 4개");
        Assert.AreEqual(4, dspTimes.Count, step + "예약한 클릭 4개");
        for (int i = 0; i < 4; i++)
            Assert.AreEqual(GameManager.Sound.GetDspTimeOfSongTime(songTimes[i]), dspTimes[i], DspTolerance, $"{step}{i + 1}번째 클릭 DSP 시각");
        Assert.AreEqual(4, GameManager.Sound.ActiveScheduledSfxCount, step + "예약 중인 효과음 소스");
    }

    // ───── 공식 채보 시작 ─────

    [UnityTest]
    public IEnumerator InGameStart_Official_BackgroundToneCountIn()
    {
        yield return WaitManagers();
        GameManager.PlayerData.SetLastBackgroundBrightness(100);
        InGameScene scene = null;
        yield return LoadPlaying(OfficialEntry(), "[0 공식 채보 시작] ", s => scene = s);
        Canvas_InGame canvas = Get<Canvas_InGame>(scene, "canvas");
        GearView gear = Get<GearView>(scene, "gear");
        SongData song = GameManager.Songs.Find(Song);

        // ── [1 메트로놈 예약] (옛 C5) ──
        string S = "[1 메트로놈 예약] ";
        AssertFourClicksScheduled(scene, S);
        double[] dsp = new double[4];
        for (int i = 0; i < 4; i++) dsp[i] = scene.CountInClickDspTimes[i];
        double musicStartDsp = GameManager.Sound.GetDspTimeOfSongTime(0);
        double initialSongTime = -scene.StartDelaySeconds;
        for (int i = 0; i < 4; i++) Assert.Less(dsp[i], musicStartDsp, $"{S}{i + 1}번째 클릭이 노래 시작 전");
        // −1마디에는 마디선이 없다: 첫 선 = 0박
        TimingMap timing = Get<TimingMap>(scene, "timing");
        MeasureLineLayer lines = Get<MeasureLineLayer>(scene, "measureLineLayer");
        Assert.AreEqual(timing.BeatToSeconds(0), lines.GetTime(0), 1e-9, S + "첫 마디선 = 0박 (−1마디 선 없음)");

        // ── [2 배경 · 앨범 · 뱃지] (옛 T1) ──
        S = "[2 배경 · 앨범 · 뱃지] ";
        Assert.IsNotNull(scene.Background, S + "배경 연결");
        RawImage sourceImage = scene.Background.SourceImage;
        Assert.IsTrue(sourceImage.gameObject.activeInHierarchy && sourceImage.color.a > 0.99f, S + "배경 보임");
        Assert.AreSame(song.Background.texture, sourceImage.texture, S + "곡 일러스트(SongData.Background) 그대로");
        Assert.IsNotNull(song.Cover, S + "곡 앨범 에셋");
        Assert.AreSame(song.Cover, canvas.AlbumSprite, S + "Img_Album = 곡 앨범");
        AssertHex("2F7FC8", canvas.ChartBadgeColor, S + "NORMAL 뱃지 = 메뉴용 #2F7FC8");
        Assert.AreEqual("0.00%", canvas.JudgePanel.RateText, S + "판정 전 RATE 0.00%");
        Assert.AreEqual("0", canvas.ScoreText, S + "SCORE 0 (쉼표 없음)");
        Debug.Log($"[InGameStartPlayTest] Official T1: 배경 {sourceImage.texture.name} {sourceImage.texture.width}×{sourceImage.texture.height}, " +
                  $"앨범 {canvas.AlbumSprite.name}, 뱃지 #{ColorUtility.ToHtmlStringRGB(canvas.ChartBadgeColor)}, RATE {canvas.JudgePanel.RateText}, SCORE {canvas.ScoreText}");

        // ── [3 배경 · 카드 · BPM · 판정 패널] (옛 B1) ──
        S = "[3 배경 · 카드 · BPM · 판정 패널] ";
        Canvas_InGameBackground background = scene.Background;
        Assert.AreEqual(InGameBackgroundSource.Illustration, background.SourceKind, S + "배경 소스 종류 = 일러스트");
        Assert.AreSame(song.Background.texture, background.SourceImage.texture, S + "배경 소스 = SongData.Background 텍스처 (흐린 RenderTexture 아님)");
        Assert.AreEqual(0f, background.DimImage.color.a, 1e-4f, S + "100% → 덮개 알파 0");
        Assert.IsNull(Object.FindFirstObjectByType<Canvas_InGame>().GetComponentInChildren<MenuBackground>(true), S + "인게임에 MenuBackground 없음 (곡 로딩 오버레이의 배경은 Managers_DontDestroy 쪽)");
        Assert.IsNull(Object.FindFirstObjectByType<Canvas_InGameBackground>().GetComponentInChildren<MenuBackground>(true), S + "인게임 배경 Canvas에도 없음");

        Img_SpeedBrightnessCard card = canvas.SpeedBrightnessCard;
        Assert.IsNotNull(card, S + "배속·밝기 카드");
        Assert.AreEqual("x1.0", card.SpeedText, S + "카드 배속");
        Assert.AreEqual("100%", card.BrightnessText, S + "카드 밝기");
        Assert.AreEqual(4, card.FilledBarCount, S + "100% → 막대 4칸");
        CollectionAssert.AreEqual(new[] { "1", "2", "PgDn", "PgUp" }, card.KeyTexts, S + "키 이름은 바인딩에서");
        // 공식 채보는 BPM 구간이 있다 (0박 150.07 → 150박 150.68 → 280박 151.2). 시작 위치(곡 시간 앞부분)는 첫 구간
        Assert.AreEqual("BPM 150.07", canvas.BpmLine, S + "곡 정보 3줄 = 지금 위치 BPM");

        // 배속 2 → 1: 카드 값만 바뀐다 (Txt_SpeedChange 없음 확인은 지움: 사용자 결정)
        scene.TestTapSpeedKey(true);
        string afterUp = card.SpeedText;
        scene.TestTapSpeedKey(false);
        Assert.AreEqual("x1.1", afterUp, S + "2 → x1.1");
        Assert.AreEqual("x1.0", card.SpeedText, S + "1 → x1.0");

        // 판정 패널 판정 이름 = 밝은 바탕용 JudgeMenu 이미지 (11/20), 크기 = 원본 × 배율, 개수 숫자는 TMP 그대로
        Img_JudgePanel panel = canvas.JudgePanel;
        foreach (JudgeType judgeType in System.Enum.GetValues(typeof(JudgeType)))
        {
            Image title = panel.GetJudgeTitle(judgeType);
            Assert.IsNotNull(title, S + judgeType + " 이름 이미지");
            Assert.AreSame(JudgeSprites.Get(judgeType, JudgeSpriteSet.Menu), title.sprite, S + judgeType + " 이미지");
            Assert.AreEqual(JudgeSprites.DisplaySize(title.sprite, GameConstants.Play.PanelJudgeImageScale), title.rectTransform.sizeDelta, S + judgeType + " 크기 = 원본 × 판정 배율");
            Assert.IsTrue(title.preserveAspect && !title.raycastTarget, S + judgeType + " Preserve Aspect 켬 · Raycast 끔");
            Assert.AreEqual(Color.white, title.color, S + judgeType + " 색 흰색 (색은 이미지 안)");
        }
        foreach (FastSlow dir in new[] { FastSlow.Fast, FastSlow.Slow })
        {
            Image title = panel.GetFastSlowTitle(dir);
            Assert.AreSame(JudgeSprites.Get(dir, JudgeSpriteSet.Menu), title.sprite, S + dir + " 이미지");
            Assert.AreEqual(JudgeSprites.DisplaySize(title.sprite, GameConstants.Play.PanelFastSlowImageScale), title.rectTransform.sizeDelta, S + dir + " 크기 = 원본 × FAST·SLOW 배율");
        }
        Assert.AreNotEqual(KartFontName, Get<TMP_Text>(canvas, "scoreText").font.name, S + "점수 숫자는 NEXON Lv2 그대로");

        // 판정 패널 값을 바꾸므로 RATE 확인([2]) 뒤에 한다
        ScoreCalculator sample = new ScoreCalculator(10);
        sample.Add(JudgeType.Great);
        sample.Add(JudgeType.Miss);
        canvas.RefreshJudgePanel(sample);
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "greatCount").text, S + "개수 TMP는 그대로 바뀜");
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "missCount").text, S + "MISS 개수");
        Debug.Log($"[InGameStartPlayTest] Official B1: 배경 {background.SourceImage.texture.name}, 덮개 {background.DimImage.color.a:0.##}, 카드 {card.SpeedText} · {card.BrightnessText} · 막대 {card.FilledBarCount}칸, " +
                  $"키 {string.Join("/", card.KeyTexts)}, {canvas.BpmLine}, PERFECT 이름 {panel.GetJudgeTitle(JudgeType.Perfect).rectTransform.sizeDelta}");

        // ── [4 와이어프레임] (옛 B3) ──
        S = "[4 와이어프레임] ";
        // 기어 바탕 98% (12/3 리디자인 G1: 배경이 아주 살짝만 비친다) · 키 칸 불투명
        SpriteRenderer lane = Get<SpriteRenderer>(gear, "laneBackground");
        Assert.AreEqual(UITheme.Current.gearBackground.a, lane.color.a, 1e-4f, S + "기어 바탕 알파 = UITheme (98%)");
        Assert.AreEqual(0.98f, lane.color.a, 1e-4f, S + "기어 바탕 알파 98%");
        for (int i = 0; i < 4; i++) Assert.AreEqual(1f, gear.GetKeyCellColor(i).a, 1e-4f, $"{S}키 칸 {i} 알파 1");
        // 기어 판정 글자는 이미지 (11/19): TMP 글자 없음
        Assert.IsNotNull(canvas.Judge.ImageComponent, S + "Img_Judge Image");
        Assert.IsNull(canvas.Judge.GetComponent<TMP_Text>(), S + "판정 글자에 TMP 없음");
        Assert.IsNull(canvas.FastSlowImage.GetComponent<TMP_Text>(), S + "FAST/SLOW에 TMP 없음");
        // 콤보 숫자: NEXON Lv2 Bold 72
        TMP_Text combo = canvas.Combo.GetComponent<TMP_Text>();
        Assert.AreEqual("NEXON Lv2 Gothic Bold SDF", combo.font.name, S + "Txt_Combo 글꼴");
        Assert.AreEqual(72f, combo.fontSize, S + "Txt_Combo 크기");
        // 카드: 모든 요소의 세로 중심이 같다
        RectTransform cardRect = (RectTransform)card.transform;
        float? centerY = null;
        foreach (RectTransform item in card.RowItems)
        {
            Assert.IsNotNull(item, S + "카드 한 줄 요소");
            float y = cardRect.InverseTransformPoint(item.TransformPoint(item.rect.center)).y;
            if (centerY == null) centerY = y;
            Assert.AreEqual(centerY.Value, y, 0.5f, S + item.name + " 세로 중심");
        }
        Assert.AreEqual(-cardRect.rect.height / 2f, centerY.Value, 0.5f, S + "카드 세로 가운데");
        Debug.Log($"[InGameStartPlayTest] Official B3: 기어 알파 {lane.color.a}, 판정 글자 이미지, 콤보 {combo.font.name} {combo.fontSize}, 카드 중심 {centerY:0.#}");

        // ── [5 판정선 · 테두리] (옛 T4) ──
        S = "[5 판정선 · 테두리] ";
        SpriteRenderer line = gear.JudgeLineRenderer;
        Assert.IsNotNull(line, S + "판정선 SpriteRenderer");
        Assert.IsNotNull(line.sprite, S + "판정선 스프라이트");
        Assert.AreEqual("JudgeLine", line.sprite.name, S + "판정선 이미지");
        Assert.AreEqual(Color.white, line.color, S + "색 덧칠 없음 (흰색)");
        Assert.AreEqual(SpriteDrawMode.Sliced, line.drawMode, S + "Sliced");
        Assert.AreEqual(Vector3.one, line.transform.localScale, S + "크기는 scale이 아니라 size");
        float px = gear.UnitsPerReferencePx;
        Assert.AreEqual(gear.LaneWidth * GameConstants.Editor.LaneCount, line.size.x, 1e-4f, S + "폭 = 기어 폭");
        Assert.AreEqual(GameConstants.Play.JudgeLineThicknessPx * px, line.size.y, 1e-4f, S + "두께 = JudgeLineThicknessPx");
        Assert.AreEqual(3, line.sortingOrder, S + "판정선 3: 라인 빛 위, 판정선 마름모 · 펄스 링 · 노트 빛 · 노트 · 판정 이펙트보다 뒤 (GameConstants.InGameSort)");
        Assert.AreEqual(GameConstants.InGameSort.JudgeLine, line.sortingOrder, S + "InGameSort.JudgeLine");
        Assert.Less(line.sortingOrder, GameConstants.InGameSort.NoteGlow, S + "판정선 < 노트 빛");
        Assert.Less(GameConstants.InGameSort.NoteShine, GameConstants.InGameSort.HitFx, S + "판정 이펙트는 노트 위");
        Assert.Less(GameConstants.InGameSort.HitFx, GameConstants.InGameSort.KeyPlate, S + "키 칸 받침 · 칸 · 테두리는 판정 이펙트 위");

        // 세로 중심 = 화면 위에서 900px (이전 JudgeLineY 그대로), 렌더러 중심도 같은 높이
        float expectedY = gear.ScreenTopY - 900f * px;
        Assert.AreEqual(expectedY, gear.JudgeLineY, 1e-3f, S + "JudgeLineY = y 900");
        Assert.AreEqual(gear.transform.position.y + gear.JudgeLineY, line.bounds.center.y, 1e-3f, S + "그림 세로 중심 = JudgeLineY");
        float topPx = (gear.ScreenTopY - (line.bounds.max.y - gear.transform.position.y)) / px;
        float bottomPx = (gear.ScreenTopY - (line.bounds.min.y - gear.transform.position.y)) / px;
        float keyTopPx = (gear.ScreenTopY - gear.KeyCellTopY) / px;

        // 12/3: 양옆 테두리는 라인 바깥 끝에 딱 붙는다 (±2.009259), 테두리 안쪽 끝 = 판정선 끝 (빈 칸 없음)
        float edge = gear.LaneWidth * GameConstants.Editor.LaneCount * 0.5f;
        SpriteRenderer left = gear.GetBorder(0), right = gear.GetBorder(1);
        Assert.AreEqual(-2.009259f, left.transform.localPosition.x, 1e-5f, S + "왼쪽 테두리 x");
        Assert.AreEqual(2.009259f, right.transform.localPosition.x, 1e-5f, S + "오른쪽 테두리 x");
        Assert.AreEqual(2f, left.bounds.size.x / px, 1e-3f, S + "테두리 폭 2px");
        Assert.AreEqual(line.bounds.max.x, right.bounds.min.x, 1e-5f, S + "판정선 오른쪽 끝 = 오른쪽 테두리 안쪽 끝");
        Assert.AreEqual(line.bounds.min.x, left.bounds.max.x, 1e-5f, S + "판정선 왼쪽 끝 = 왼쪽 테두리 안쪽 끝");
        SpriteRenderer frameL = gear.GetSideFrame(0), frameR = gear.GetSideFrame(1);
        Assert.AreEqual("Gear_SideFrame", frameL.sprite.name, S + "틀 이미지");
        Assert.IsFalse(frameL.flipX, S + "왼쪽 틀 flipX 끔");
        Assert.IsTrue(frameR.flipX, S + "오른쪽 틀 flipX");
        Assert.AreEqual(18f, frameL.bounds.size.x / px, 1e-3f, S + "틀 폭 18px");
        Assert.AreEqual(1080f, frameL.bounds.size.y / px, 1e-2f, S + "틀 높이 = 화면 높이");
        Assert.AreEqual(left.bounds.min.x, frameL.bounds.max.x, 1e-5f, S + "왼쪽 틀은 테두리 바깥에 붙는다");
        SpriteRenderer diamondL = gear.GetJudgeDiamond(0), diamondR = gear.GetJudgeDiamond(1);
        Assert.AreEqual(-(2.009259f + 10f * px), diamondL.transform.localPosition.x, 1e-4f, S + "왼쪽 마름모 x = 테두리 − 10px");
        Assert.AreEqual(2.009259f + 10f * px, diamondR.transform.localPosition.x, 1e-4f, S + "오른쪽 마름모 x = 테두리 + 10px");
        Assert.AreEqual(gear.JudgeLineY, diamondL.transform.localPosition.y, 1e-5f, S + "마름모 = 판정선 높이");
        Debug.Log($"[InGameStartPlayTest] Official T4: 테두리 x {left.transform.localPosition.x:0.000000} / {right.transform.localPosition.x:0.000000} (폭 {left.bounds.size.x / px:0.00}px), " +
                  $"판정선 x {line.bounds.min.x:0.000000}~{line.bounds.max.x:0.000000} (라인 끝 ±{edge:0.000000}), 틀 폭 {frameL.bounds.size.x / px:0.0}px, " +
                  $"마름모 x ±{diamondR.transform.localPosition.x:0.0000} 반대각 {diamondR.bounds.extents.y / px * 32f / 40f:0.0}px, JudgeLineY {gear.JudgeLineY:0.0000}");
        Debug.Log($"[InGameStartPlayTest] Official T4: 판정선 y {topPx:0.0}~{bottomPx:0.0}px (두께 {line.size.y / px:0.0}px = {line.size.y:0.####}유닛), 폭 {line.size.x:0.###}유닛, 키 칸 위 끝 {keyTopPx:0.0}px");

        // ── [6 노래 시작] (옛 C5): 노래가 시작되면 클릭 4개가 모두 지나감 ──
        S = "[6 노래 시작] ";
        float deadline = TestSpeed.Deadline(10f);
        while (GameManager.Sound.SongTime < 0.05)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "노래 시작 대기 시간 초과");
            yield return null;
        }
        double dspNow = AudioSettings.dspTime;
        for (int i = 0; i < 4; i++) Assert.Less(dsp[i], dspNow, $"{S}노래 시작 뒤 {i + 1}번째 클릭이 이미 지나감");

        double oldDelay = CountInRules.GetNormalStartDelay(Get<NoteJudge>(scene, "judge").Notes[0].Time);
        Debug.Log($"[InGameStartPlayTest] Official C5: 시작 지연 {oldDelay:0.###} → {scene.StartDelaySeconds:0.###}초,판 시작 곡 시간 ≈ {initialSongTime:0.###}초, " +
                  $"클릭 곡 시간 {scene.CountInClickSongTimes[0]:0.###}/{scene.CountInClickSongTimes[1]:0.###}/{scene.CountInClickSongTimes[2]:0.###}/{scene.CountInClickSongTimes[3]:0.###}초, " +
                  $"클릭 간격(DSP) {(dsp[1] - dsp[0]) * 1000:0.#}ms (배율 x{TestSpeed.CurrentRate}), 노래 시작 DSP − 마지막 클릭 {(musicStartDsp - dsp[3]) * 1000:0.#}ms");
    }

    // ───── 테스트 플레이 시작 ─────

    /// <summary>라인 빛 기둥 4개: 아래 끝 = 받침 위 끝 − 1px(받침이 위에 그려져 덮음), 위 끝 = 판정선 + 324px (실제 씬, 1080 기준 px로 보고)</summary>
    private static void AssertLaneGlowSpan(GearView gear, string step)
    {
        float unit = gear.UnitsPerReferencePx;
        float plateTop = gear.KeyPlate.bounds.max.y - gear.transform.position.y;
        System.Text.StringBuilder sb = new System.Text.StringBuilder($"[InGameStartPlayTest] H1 라인 빛 기둥 (화면 {Screen.width}×{Screen.height}, 1080 기준 위에서 px): ");
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
        {
            SpriteRenderer glow = gear.GetLaneGlow(lane);
            float bottom = glow.transform.localPosition.y;
            float top = bottom + glow.transform.localScale.y * glow.sprite.bounds.size.y;
            Assert.AreEqual(gear.KeyPlateTopY, plateTop, 1e-4f, step + "받침 위 끝 = GearView.KeyPlateTopY");
            Assert.AreEqual(-GameConstants.Play.LaneGlowPlateOverlapPx, (bottom - plateTop) / unit, 1e-2f, $"{step}라인 {lane} 아래 끝 = 받침 위 끝 − 1px");
            Assert.AreEqual(GameConstants.Play.LaneGlowAboveJudgePx, (top - gear.JudgeLineY) / unit, 1e-2f, $"{step}라인 {lane} 위 끝 = 판정선 + 324px");
            Assert.Less(glow.sortingOrder, gear.KeyPlate.sortingOrder, step + "받침이 빛 기둥 위에 그려진다");
            if (lane == 0)
                sb.Append($"아래 끝 {540f - bottom / unit:0.##} · 위 끝 {540f - top / unit:0.##} · 판정선 {540f - gear.JudgeLineY / unit:0.##} · 받침 위 끝 {540f - plateTop / unit:0.##} · 틈 {(bottom - plateTop) / unit:0.##}px · 그리는 순서 빛 {glow.sortingOrder} < 받침 {gear.KeyPlate.sortingOrder}");
        }
        Debug.Log(sb.ToString());
    }

    [UnityTest]
    public IEnumerator InGameStart_TestPlay_HudJudgeImageBrightness()
    {
        PrepareInput();
        yield return WaitManagers();
        GameManager.PlayerData.SetLastBackgroundBrightness(100);

        // ── [1 자동 테스트 플레이 HUD] (옛 H1): 6박부터 숏노트 24개, 자동 플레이 ──
        string S = "[1 자동 테스트 플레이 HUD] ";
        InGameScene scene = null;
        yield return LoadPlaying(TestPlayEntry(CustomChart(HudChartName, 7, 6f, 24), true), S, s => scene = s);
        Canvas_InGame canvas = Get<Canvas_InGame>(scene, "canvas");
        GearView gear = Get<GearView>(scene, "gear");
        AssertLaneGlowSpan(gear, S);

        Assert.AreEqual("CUSTOM", Get<TMP_Text>(canvas, "chartBadgeText").text, S + "CUSTOM 뱃지");
        TMP_Text hudChartName = Get<TMP_Text>(canvas, "chartNameText");
        Assert.IsTrue(hudChartName.gameObject.activeInHierarchy, S + "나만의 채보 이름 보임");
        Assert.AreEqual(HudChartName, hudChartName.text, S + "채보 이름");
        Assert.AreEqual("Lv.7", Get<TMP_Text>(canvas, "levelText").text, S + "Lv.");
        Assert.IsTrue(Get<GameObject>(canvas, "testPlayBadge").activeInHierarchy, S + "테스트 플레이 표시 켜짐");
        Assert.AreEqual(GameConstants.Play.AutoTestPlayLabel, Get<TMP_Text>(canvas, "testPlayText").text, S + "자동 테스트 플레이 글자");
        Assert.AreEqual("x1.0", canvas.SpeedBrightnessCard.SpeedText, S + "배속·밝기 카드 배속");

        // 첫 노트(약 2.4초) 뒤까지 기다리며 키 칸이 밝아지는지 본다
        NoteJudge hudJudge = Get<NoteJudge>(scene, "judge");
        bool sawPressed = false;
        float deadline = TestSpeed.Deadline(15f);
        while (hudJudge.JudgedCount < 8)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "자동 플레이 대기 시간 초과");
            for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++) sawPressed |= gear.IsKeyCellPressed(lane);
            yield return null;
        }
        Assert.IsTrue(sawPressed, S + "자동 플레이가 칠 때 키 칸이 밝아짐");
        float progress = canvas.Progress;
        Assert.Greater(progress, 0f, S + "진행 시계가 오름");
        Assert.Less(progress, 1f, S + "진행 시계 1 전");

        Call(scene, "RequestPause", "배치 테스트");
        Assert.IsTrue(Get<bool>(scene, "isPaused"), S + "일시정지");
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
            Assert.IsFalse(gear.IsKeyCellPressed(lane), $"{S}일시정지하면 키 칸 꺼짐 (라인 {lane})");
        float pausedProgress = canvas.Progress;
        yield return WaitRealtime(1f);
        Assert.AreEqual(pausedProgress, canvas.Progress, 1e-6f, S + "일시정지 중 진행 시계 멈춤");

        // 12/3 정보 카드 확인 (일시정지 중이라 Update가 값을 덮어쓰지 않는다)
        System.Text.StringBuilder cardLog = new System.Text.StringBuilder();
        foreach (float ratio in new[] { 0f, 0.37f, 1f })
        {
            canvas.SetProgress(ratio);
            Assert.AreEqual(InGameHudRules.ClockFill(ratio), canvas.ProgressArc.fillAmount, 1e-6f, S + ratio + " fillAmount");
            Assert.AreEqual(Mathf.DeltaAngle(0f, InGameHudRules.ClockHandAngle(ratio)), Mathf.DeltaAngle(0f, canvas.ProgressHandAngle), 1e-3f, S + ratio + " 바늘 각도");
            Assert.AreEqual(InGameHudRules.ClockPercent(ratio) + "%", canvas.ProgressText, S + ratio + " 퍼센트");
            cardLog.Append($"진행 {ratio}: fill {canvas.ProgressArc.fillAmount:0.000}, 바늘 z {canvas.ProgressHandAngle:0.0}° ({InGameHudRules.ClockHandAngle(ratio):0.0}), \"{canvas.ProgressText}\" / ");
        }
        Assert.AreEqual(Image.Type.Filled, canvas.ProgressArc.type, S + "진행 호 Filled");
        Assert.AreEqual(Image.FillMethod.Radial360, canvas.ProgressArc.fillMethod, S + "진행 호 Radial360");
        Assert.AreEqual((int)Image.Origin360.Top, canvas.ProgressArc.fillOrigin, S + "진행 호 위에서 시작");
        Assert.IsTrue(canvas.ProgressArc.fillClockwise, S + "진행 호 시계 방향");
        Assert.Greater(canvas.ProgressHand.transform.GetSiblingIndex(), canvas.ProgressLabel.transform.GetSiblingIndex(), S + "바늘이 퍼센트 글자 위");

        Img_JudgePanel hudPanel = canvas.JudgePanel;
        int[,] fastSlow = { { 0, 0 }, { 1, 0 }, { 31, 24 } };
        for (int i = 0; i < 3; i++)
        {
            hudPanel.SetFastSlowGauge(fastSlow[i, 0], fastSlow[i, 1]);
            bool has = ResultFormat.TryGetFastRatio(fastSlow[i, 0], fastSlow[i, 1], out float fr);
            Assert.AreEqual(has ? fr : 0f, hudPanel.FastFillRatio, 1e-6f, S + "FAST 채움");
            Assert.AreEqual(has ? 1f - fr : 0f, hudPanel.SlowFillRatio, 1e-6f, S + "SLOW 채움");
            cardLog.Append($"FAST/SLOW {fastSlow[i, 0]}/{fastSlow[i, 1]}: FAST {hudPanel.FastFillRatio:0.0000} · SLOW {hudPanel.SlowFillRatio:0.0000} / ");
        }
        Assert.AreEqual(UITheme.Current.judgeFast, hudPanel.FastCountText.color, S + "FAST 개수 글자색");
        Assert.AreEqual(UITheme.Current.judgeSlow, hudPanel.SlowCountText.color, S + "SLOW 개수 글자색");

        // 큰 숫자 넘침 (100.00% · 1000000 · 9999)
        string[] overflowNames = { "Txt_Rate", "Txt_Score", "Txt_PerfectCount", "Txt_GreatCount", "Txt_GoodCount", "Txt_MissCount", "Txt_FastCount", "Txt_SlowCount", "Txt_Progress" };
        string[] overflowTexts = { "100.00%", "1000000", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "100%" };
        for (int i = 0; i < overflowNames.Length; i++)
        {
            TMP_Text t = FindText(canvas.transform, overflowNames[i]);
            Assert.IsNotNull(t, S + overflowNames[i]);
            t.text = overflowTexts[i];
            t.ForceMeshUpdate();
            Assert.IsFalse(t.isTextOverflowing, S + overflowNames[i] + " 넘침");
            Assert.LessOrEqual(t.preferredWidth, t.rectTransform.rect.width + 0.5f, S + overflowNames[i] + " 글자 폭 ≤ 칸 폭");
            cardLog.Append($"{overflowNames[i]} {t.preferredWidth:0.0}/{t.rectTransform.rect.width:0}px / ");
        }

        // 카드 3장 위치 (1920×1080 기준, 화면 세로 가운데)
        RectTransform canvasRect = (RectTransform)canvas.transform;
        string[] cards = { "Img_SongInfo", "Img_JudgePanel", "Img_SpeedBrightnessCard" };
        float[] tops = { 189f, 357f, 819f }, bottoms = { 339f, 801f, 891f };
        Vector3[] corners = new Vector3[4];
        for (int i = 0; i < cards.Length; i++)
        {
            RectTransform rt = (RectTransform)FindDeep(canvas.transform, cards[i]);
            rt.GetWorldCorners(corners);
            Vector3 min = canvasRect.InverseTransformPoint(corners[0]), max = canvasRect.InverseTransformPoint(corners[2]);
            float scale = 1080f / canvasRect.rect.height;
            float x0 = (min.x - canvasRect.rect.xMin) * scale, x1 = (max.x - canvasRect.rect.xMin) * scale;
            float y0 = (canvasRect.rect.yMax - max.y) * scale, y1 = (canvasRect.rect.yMax - min.y) * scale;
            Assert.AreEqual(60f, x0, 0.5f, S + cards[i] + " 왼쪽");
            Assert.AreEqual(680f, x1, 0.5f, S + cards[i] + " 오른쪽");
            Assert.AreEqual(tops[i], y0, 0.5f, S + cards[i] + " 위");
            Assert.AreEqual(bottoms[i], y1, 0.5f, S + cards[i] + " 아래");
            cardLog.Append($"{cards[i]} ({x0:0},{y0:0})~({x1:0},{y1:0}) / ");
        }
        Debug.Log("[InGameStartPlayTest] H1 정보 카드: " + cardLog);
        Debug.Log($"[InGameStartPlayTest] H1: 뱃지 CUSTOM, 채보 이름 보임, 진행 시계 {progress:0.000} ({canvas.ProgressText}, 바늘 {canvas.ProgressHandAngle:0.0}°) → 일시정지 1초 뒤 {canvas.Progress:0.000}, 키 칸 눌림 봄 {sawPressed}");

        // ── [2 수동 테스트 플레이 뱃지] (옛 T2): 8박부터 숏노트 8개, 직접 친다 ──
        S = "[2 수동 테스트 플레이 뱃지] ";
        yield return LoadPlaying(TestPlayEntry(CustomChart(ManualChartName, 1, 8f, 8), false), S, s => scene = s);
        canvas = Get<Canvas_InGame>(scene, "canvas");
        Assert.AreEqual(GameConstants.Play.ChartBadgeCustomText, Get<TMP_Text>(canvas, "chartBadgeText").text, S + "CUSTOM 뱃지 글자");
        AssertHex("8B7FD1", canvas.ChartBadgeColor, S + "CUSTOM 뱃지 = #8B7FD1");
        TMP_Text chartName = Get<TMP_Text>(canvas, "chartNameText");
        Assert.IsTrue(chartName.gameObject.activeInHierarchy, S + "채보 이름 보임");
        Assert.AreEqual(ManualChartName, chartName.text, S + "채보 이름");
        GameObject testPlay = Get<GameObject>(canvas, "testPlayBadge");
        Assert.IsTrue(testPlay.activeInHierarchy, S + "테스트 플레이 뱃지 보임");
        Assert.AreEqual(GameConstants.Play.TestPlayLabel, Get<TMP_Text>(canvas, "testPlayText").text, S + "테스트 플레이 글자");
        AssertHex("3E9BE0", testPlay.GetComponent<Image>().color, S + "테스트 플레이 뱃지 = 포인트색");
        string badgeLog = $"뱃지 {Get<TMP_Text>(canvas, "chartBadgeText").text} #{ColorUtility.ToHtmlStringRGB(canvas.ChartBadgeColor)}, 이름 '{chartName.text}', 테스트 플레이 뱃지 켜짐";

        // ── [3 판정 이미지] (옛 J1): 첫 노트(8박) 판정 전에 Canvas_InGame.ShowJudge를 불러 본다 ──
        S = "[3 판정 이미지] ";
        deadline = TestSpeed.Deadline(20f);
        Img_Judge judgeView = canvas.Judge;
        Img_FastSlow fastSlowView = canvas.FastSlowImage;
        Image judgeImage = judgeView.ImageComponent;
        Image fastSlowImage = fastSlowView.ImageComponent;
        Assert.IsFalse(judgeImage.raycastTarget, S + "판정 이미지 Raycast Target 끔");
        Assert.IsTrue(judgeImage.preserveAspect, S + "Preserve Aspect 켬");
        // 판정마다 이미지 · PERFECT·MISS는 FAST/SLOW 없음 (FastSlowRules가 None을 넘김) · GREAT·GOOD은 FAST/SLOW 이미지
        (JudgeType judgeType, FastSlow dir)[] cases =
        {
            (JudgeType.Perfect, FastSlow.None), (JudgeType.Great, FastSlow.Fast), (JudgeType.Good, FastSlow.Slow), (JudgeType.Miss, FastSlow.None)
        };
        foreach ((JudgeType judgeType, FastSlow dir) in cases)
        {
            fastSlowView.ResetView();
            canvas.ShowJudge(judgeType, dir, 0, 0);
            Sprite expected = JudgeSprites.Get(judgeType);
            Assert.AreSame(expected, judgeImage.sprite, S + judgeType + " 이미지");
            Assert.AreEqual(JudgeSprites.DisplaySize(expected), judgeImage.rectTransform.sizeDelta, S + judgeType + " 크기 = 원본 × 0.5");
            if (dir == FastSlow.None)
            {
                Assert.IsFalse(fastSlowImage.enabled, S + judgeType + "에는 FAST/SLOW 없음");
            }
            else
            {
                Assert.IsTrue(fastSlowImage.enabled, S + judgeType + " " + dir + " 보임");
                Assert.AreSame(JudgeSprites.Get(dir), fastSlowImage.sprite, S + dir + " 이미지");
                Assert.AreEqual(JudgeSprites.DisplaySize(fastSlowImage.sprite), fastSlowImage.rectTransform.sizeDelta, S + dir + " 크기");
            }
        }
        // 애니메이션: 표시 직후 0.7 → 0.08초 뒤 1, 유지 뒤 사라져 Image 꺼짐
        canvas.ShowJudge(JudgeType.Great, FastSlow.None, 0, 0);
        Assert.AreEqual(0.7f, judgeImage.rectTransform.localScale.x, 1e-4f, S + "표시 직후 0.7배");
        Assert.AreEqual(0f, judgeImage.color.a, 1e-4f, S + "표시 직후 투명");
        while (judgeView.Animation.Elapsed < 0.08f)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "등장 대기 시간 초과");
            yield return null;
        }
        Assert.AreEqual(1f, judgeImage.rectTransform.localScale.x, 1e-4f, S + "0.08초 뒤 1배");
        Assert.AreEqual(1f, judgeImage.color.a, 1e-4f, S + "불투명");
        float lastAlpha = 1f;
        bool faded = false;
        while (judgeView.IsVisible)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "퇴장 대기 시간 초과");
            if (judgeView.Animation.Elapsed > judgeView.Animation.HoldSeconds && judgeImage.color.a < lastAlpha) faded = true;
            lastAlpha = judgeImage.color.a;
            yield return null;
        }
        Assert.IsTrue(faded, S + "유지 뒤 알파가 줄어듦");
        Assert.IsFalse(judgeImage.enabled, S + "퇴장 뒤 Image 꺼짐");
        Assert.AreEqual(0, Get<ScoreCalculator>(scene, "score").JudgedCount, S + "첫 노트 판정 전에 끝남");
        fastSlowView.ResetView();
        Debug.Log($"[InGameStartPlayTest] J1: PERFECT {JudgeSprites.DisplaySize(JudgeSprites.Get(JudgeType.Perfect))}, 애니메이션 0.7 → 1 → 퇴장 (경과 {judgeView.Animation.Elapsed:0.00}초)");

        // ── [4 밝기 키] (옛 B2): 한 번은 실제 키 입력 (입력 에셋 Gameplay/BackgroundDarker = Page Down → InGameScene 구독), 한 번은 테스트 경로 ──
        S = "[4 밝기 키] ";
        yield return Tap(Key.PageDown);
        Assert.AreEqual(75, scene.BackgroundBrightness, S + "실제 PgDn(InputSystem 가상 키보드) → 75% (InputSystem 설정이 바뀐 뒤 무더기로 깨지면 스크립트 리로드 뒤 다시 돌린다)");
        scene.TestTapBrightnessKey(false);
        Assert.AreEqual(50, scene.BackgroundBrightness, S + "PgDn 두 번 → 50%");
        Assert.AreEqual("50%", canvas.SpeedBrightnessCard.BrightnessText, S + "카드 50%");
        Assert.AreEqual(2, canvas.SpeedBrightnessCard.FilledBarCount, S + "50% → 막대 2칸");
        Assert.AreEqual(0.5f, scene.Background.DimImage.color.a, 1e-4f, S + "덮개 알파 0.5");
        Assert.AreEqual(50, GameManager.PlayerData.LastBackgroundBrightness, S + "테스트 플레이도 저장");

        // ── [5 F5 재시작] (옛 T2 · B2): 같은 곡 일러스트, 저장한 밝기로 다시 시작 ──
        S = "[5 F5 재시작] ";
        Texture firstTexture = scene.Background.SourceImage.texture;
        Assert.IsNotNull(firstTexture, S + "배경 텍스처");
        InGameScene before = scene;
        Assert.IsTrue(scene.TestPressRestartKey(), S + "F5 재시작");
        yield return WaitNewPlaying(before, S, s => scene = s);
        canvas = Get<Canvas_InGame>(scene, "canvas");
        Assert.AreSame(firstTexture, scene.Background.SourceImage.texture, S + "재시작 뒤 같은 일러스트 텍스처");
        Assert.AreEqual(50, scene.BackgroundBrightness, S + "재시작 뒤 50%");
        Assert.AreEqual(0.5f, scene.Background.DimImage.color.a, 1e-4f, S + "재시작 뒤 덮개 0.5");
        Assert.AreEqual("50%", canvas.SpeedBrightnessCard.BrightnessText, S + "재시작 뒤 카드 50%");
        Debug.Log($"[InGameStartPlayTest] T2: {badgeLog} → 재시작 뒤 같은 배경 {firstTexture.name}");

        // ── [6 FAST/SLOW · 판정 패널] (옛 H2): 일찍 쳐 GREAT → FAST · 패널, 0.5박 뒤 PERFECT → FAST 그대로 ──
        S = "[6 FAST/SLOW · 판정 패널] ";
        NoteJudge judge = Get<NoteJudge>(scene, "judge");
        Img_JudgePanel panel = Get<Img_JudgePanel>(canvas, "judgePanel");
        Assert.AreEqual(FastSlow.None, canvas.FastSlowShown, S + "시작: FAST/SLOW 없음");
        Assert.AreEqual("0.00%", Get<TMP_Text>(panel, "rate").text, S + "판정 전 RATE 0% (기획서 3-4, 11/14)");
        double greatEarly = (GameConstants.Play.DefaultPerfectMs + GameConstants.Play.DefaultGreatMs) * 0.5 / 1000.0;
        PlayNote first = judge.Notes[0];
        PlayNote second = judge.Notes[1];
        deadline = TestSpeed.Deadline(15f);
        while (GameManager.Sound.SongTime < first.Time - greatEarly)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "첫 노트 대기 시간 초과");
            yield return null;
        }
        Assert.IsFalse(Get<bool>(scene, "isPaused"), S + "에디터 포커스를 잃어 일시정지되면 안 된다");
        scene.TestPress(first.Lane, first.Time - greatEarly);
        Assert.AreEqual(FastSlow.Fast, canvas.FastSlowShown, S + "GREAT 일찍 → FAST");
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "greatCount").text, S + "GREAT 1");
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "fastCount").text, S + "FAST 1");
        StringAssert.Contains(">0<", Get<TMP_Text>(panel, "slowCount").text, S + "SLOW 0");
        Assert.AreEqual("70.00%", Get<TMP_Text>(panel, "rate").text, S + "GREAT 1개 → 70%");
        while (GameManager.Sound.SongTime < second.Time)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "둘째 노트 대기 시간 초과");
            yield return null;
        }
        float fastElapsedBefore = canvas.FastSlowImage.Animation.Elapsed;
        scene.TestPress(second.Lane, second.Time);
        Assert.AreEqual(FastSlow.Fast, canvas.FastSlowShown, S + "다음 PERFECT가 나도 FAST는 남음");
        Assert.AreEqual(fastElapsedBefore, canvas.FastSlowImage.Animation.Elapsed, 1e-6f, S + "FAST 시간은 다시 세지 않음");
        Assert.AreEqual(JudgeType.Perfect, canvas.JudgeShown, S + "판정 글자 PERFECT");
        Assert.AreSame(JudgeSprites.Get(JudgeType.Perfect), canvas.Judge.ShownSprite, S + "PERFECT 이미지");
        Assert.AreEqual(0f, canvas.Judge.Animation.Elapsed, 1e-6f, S + "판정 글자는 처음부터 다시");
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "perfectCount").text, S + "PERFECT 1");
        Assert.AreEqual("85.00%", Get<TMP_Text>(panel, "rate").text, S + "(100 + 70) ÷ 2");
        Debug.Log($"[InGameStartPlayTest] H2: GREAT FAST → 패널 {Get<TMP_Text>(panel, "greatCount").text} / {Get<TMP_Text>(panel, "fastCount").text}, PERFECT 뒤 FAST/SLOW '{canvas.FastSlowShown}' (경과 {canvas.FastSlowImage.Animation.Elapsed:0.000}초), RATE {Get<TMP_Text>(panel, "rate").text}");

        // ── [7 일시정지 중 밝기 키] (옛 B2): 일시정지 팝업이 열린 동안 PgDn 무시 ──
        S = "[7 일시정지 중 밝기 키] ";
        scene.OnBack();
        yield return null;
        Assert.IsTrue(GameManager.UI.HasOpenPopup, S + "일시정지 팝업 열림");
        scene.TestTapBrightnessKey(false);
        Assert.AreEqual(50, scene.BackgroundBrightness, S + "팝업 중 PgDn 무시");
        Assert.AreEqual(50, GameManager.PlayerData.LastBackgroundBrightness, S + "저장값 그대로");
        Debug.Log($"[InGameStartPlayTest] B2: PgDn 두 번 → {canvas.SpeedBrightnessCard.BrightnessText} · 막대 {canvas.SpeedBrightnessCard.FilledBarCount}칸 · 덮개 {scene.Background.DimImage.color.a:0.##}, 재시작 뒤 그대로, 일시정지 중 무시");
    }
}
