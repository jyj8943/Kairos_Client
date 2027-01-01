using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using static PlayTestUtil;

/// <summary>
/// 곡 선택 공식 채보(Critical Velocity NORMAL) 진입 PlayMode 확인 (EnterPlayMode 방식). 같은 곡 선택 진입을 반복하던 테스트 10개를 3개로 합쳤다.
/// 기록 · 마지막 선택 · 곡 BPM 방식은 메모리에서만 바꾸고 단계가 끝나면 되돌린다. PlayerData.json은 [PlayerDataGuard]가 되돌린다.
/// 마우스 포인터가 Game 뷰의 목록 위에 있으면 hover(UISelectOnHover)로 다른 곡이 골라지므로 테스트 동안 마우스를 끈다.
/// 테스트용 나만의 채보(my_test_songselect_layout, my_0000_testdel_1)는 테스트 곡에 만들고 끝나면 TearDown이 지운다.
/// <para>SongSelect_Official_EntryToneDifficultyRankLayout</para>
/// - 마지막 선택이 Critical Velocity NORMAL이면 들어오자마자 그 곡 · 난이도, 배경 RawImage 텍스처 (처음은 페이드 없이),
///   라벤더 톤(블러 채도 · 밝기, 덮는 색, 고른 목록 항목 = 난이도 색 칠 · 막대, 고른 탭 · 시작 버튼 = 포인트색) (옛 SongSelectPlay S1)
/// - 난이도 카드: NORMAL 위 3px 줄 + 16% 칠 · 레벨 44 난이도 색, 나머지 줄 없음 · 7% 칠 · 레벨 34, 채보 없으면 ― · 랭크 없음 · 못 누름, 기록 패널 16% (옛 DifficultyColor D3)
/// - 기록 없음 → Img_RankEmpty · FC 없음 · 목록 빈칸 · NOT PLAYED / AP 기록 → Rank_AP 116 · FC 30 · 목록 Rank_AP 18 (옛 RankDisplay K1)
/// - 공식(기록 없음 / AP) · 나만의 채보 · 새 채보 생성 세 상태의 카드 자리 · Canvas 안 · 글자 넘침 · 세로 가운데 · 기록 유무 x · BPM 표기 · TIME 위치 · 키 안내 · 1 2 배속 · 목록 숫자 (옛 SongSelectLayout L1)
/// <para>SongSelect_Official_SoundSpeedKeyGuideSettingsEdit</para>
/// - 효과음: 진입 0 · ←→ 1 (끝 0 · 채보 없는 난이도 0) · Tab 1 · ↑↓ 곡 1 (끝 0) · 곡 클릭 1 (같은 곡 0) · 1 2 배속 1 (끝값 0) ·
///   팝업 열림 중 0 · ESC 타이틀 클릭 1 (옛 SongSelectSound S1)
/// - 공식 탭 키 안내, 2 꾹 누르기 → 지연 뒤 계속 오름, 떼면 멈춤 (옛 KeyControl K1, 배율 1.0이던 것을 실제 8초 마감으로 바꿈: 키 반복은 실제 시간이라 배율과 상관없음)
/// - 키 안내 줄 3상태 · 버튼 배치 → F1 설정(미리 듣기 계속) → 열린 동안 곡 선택 키 막힘 → ESC 닫힘 → 톱니 클릭 → 편집 버튼 = E (에디터 진입) (옛 SongSelectDelete D2)
/// <para>SongSelect_Official_MarqueeCrossfadeMaxComboEnter</para>
/// - 긴 제목 전광판: 큰 제목 · 목록 고른 칸 · 나만의 채보 줄, 곡을 바꾸면 처음 상태, 한 바퀴 시간, 칸 크기가 바뀌면 다시 잼 (옛 Marquee M1)
/// - 곡을 바꾸면 크로스페이드가 끝난 뒤 앞 RawImage만 보임, Enter → 인게임 (옛 SongSelectPlay S2)
/// - 곡 선택 최대 콤보 = 인게임 MaxPossibleCombo (옛 SongSelectLayout L2. 따로 들어가던 인게임을 S2의 Enter 진입으로 본다)
/// </summary>
[PlayerDataGuard]
public class SongSelectOfficialPlayTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    /// <summary>배치 확인용 나만의 채보 (긴 이름 · BPM 두 구간)</summary>
    private const string LayoutChartId = "my_test_songselect_layout";
    /// <summary>키 안내 · 편집 버튼 확인용 나만의 채보 (목록 맨 아래)</summary>
    private const string EditChartId = "my_0000_testdel_1";
    private const float Tolerance = 1f;
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;

    private const string LongSongId = "send_my_love_tonight";
    private const string LongTitle = "Send My Love Tonight";
    private const string VeryLongTitle = "Send My Love Tonight (Extended Hyper Midnight Drive Remix for the Endless Night in the City)";
    private const string ShortTitle = "Critical Velocity";

    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;

    private SoundManager sound;
    private int move0;
    private int click0;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
        yield return new EnterPlayMode();
        PrepareInput();
        if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
        yield return WaitManagers();
        sound = GameManager.Sound;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ReleaseAll();
        foreach (InputDevice device in InputSystem.devices)
            if (device is Mouse && !device.enabled) InputSystem.EnableDevice(device);
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
        // 테스트 채보만 지운다 (실패해도 지워지게 TearDown에서)
        foreach (string chartId in new[] { LayoutChartId, EditChartId })
        {
            string path = ChartRepository.GetChartPath(TestCharts.OfficialSongId, chartId, ChartType.Custom);
            if (File.Exists(path)) File.Delete(path);
        }
    }

    // ═════════════ 1. 진입 · 톤 · 난이도 색 · 랭크 · 배치 ═════════════

    /// <summary>1단계 시간: S1 2.1 + D3 2.2 + K1 3.9 + L1 3.8초</summary>
    [UnityTest]
    public IEnumerator SongSelect_Official_EntryToneDifficultyRankLayout()
    {
        yield return EntryAndTone();
        DifficultyColor();
        yield return RankDisplay();
        yield return Layout();
    }

    /// <summary>옛 SongSelectPlay S1: 마지막 선택으로 들어오면 그 곡 · 난이도, 배경 · 라벤더 톤</summary>
    private IEnumerator EntryAndTone()
    {
        const string S = "[1 진입 · 톤] ";
        SetLastOfficial();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect);
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();

        Assert.AreEqual(ChartType.Official, songSelect.CurrentTab, S + "공식 탭");
        Assert.AreEqual(TestCharts.OfficialSongId, songSelect.ChosenSongId, S + "마지막으로 플레이한 곡");
        Assert.AreEqual(TestCharts.OfficialChartId, songSelect.ChosenChart.chartId, S + "마지막으로 플레이한 난이도");

        UIBlurBackground blur = songSelect.BlurBackground;
        Assert.IsNotNull(blur.FrontImage.texture, S + "배경 RawImage에 텍스처");
        Assert.IsTrue(blur.FrontImage.texture is RenderTexture, S + "블러 결과 RenderTexture");
        SongData song = GameManager.Songs.Songs[IndexOfSong(TestCharts.OfficialSongId)];
        Assert.AreSame(song.Background.texture, blur.Source, S + "고른 곡의 1920×1080 일러스트");
        Assert.AreEqual(1f, blur.FrontImage.color.a, 1e-4f, S + "처음은 페이드 없이 바로");
        Assert.IsFalse(blur.IsFading, S + "페이드 중 아님");

        // 결과 손실 흉내 (빌드의 전체 화면 전환 · 해상도 변경): 보이는 중이면 그 프레임에 한 번만 다시 처리
        const string L = "[1 진입 · 블러 손실] ";
        int processed = blur.ProcessCount;
        int reprocessed = blur.ReprocessCount;
        blur.FrontResult.Release();
        yield return null;
        yield return null;
        Assert.AreEqual(processed + 1, blur.ProcessCount, L + "보이는 결과가 날아가면 한 번 다시 처리");
        Assert.AreEqual(reprocessed + 1, blur.ReprocessCount, L + "다시 처리 횟수");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.TextureLost, blur.LastReprocessReason, L + "까닭");
        Assert.IsTrue(blur.FrontResult.IsCreated(), L + "RT 다시 만듦");
        Assert.AreSame(blur.FrontResult, blur.FrontImage.texture, L + "앞 RawImage에 다시 처리한 결과");
        for (int i = 0; i < 5; i++) yield return null;
        Assert.AreEqual(processed + 1, blur.ProcessCount, L + "다시 처리는 한 번만 (매 프레임 반복 안 함)");
        songSelect.GetComponentInChildren<MenuBackground>(true).SetIllustration(song.Background, true);
        Assert.AreEqual(processed + 1, blur.ProcessCount, L + "같은 상태로 다시 열면 처리 안 함");
        Debug.Log($"{L}다시 처리 {blur.LastProcessMilliseconds:0.00}ms");

        // 라벤더 톤 (UITheme): 블러 색 보정, 덮는 색 그라데이션, 고른 목록 항목 = 난이도 색, 고른 탭·시작 버튼 = 포인트색
        UITheme theme = UITheme.Current;
        Assert.AreEqual(new Vector2(theme.illustrationSaturation, theme.illustrationBrightness), blur.ColorGrade, S + "채도·밝기 = UITheme");
        MenuBackground menu = songSelect.GetComponentInChildren<MenuBackground>(true);
        Assert.IsNotNull(menu.Overlay.texture, S + "덮는 색 그라데이션 텍스처");
        Btn_SongItem chosen = null;
        foreach (Btn_SongItem item in songSelect.SongItems)
        {
            if (!item.IsChosen) continue;
            Assert.IsNull(chosen, S + "고른 곡 항목은 하나");
            chosen = item;
        }
        Assert.AreEqual(TestCharts.OfficialSongId, chosen.Song.SongId, S + "고른 항목 = 테스트 곡");
        Image chosenBackground = chosen.GetComponent<Image>();
        Assert.AreEqual((Color32)theme.panel, (Color32)chosenBackground.color, S + "고른 목록 항목 바탕 = 패널 (기록 패널과 같은 칠)");
        Assert.AreEqual((Color32)UITheme.WithAlpha(theme.difficultyNormal, 0.16f), (Color32)chosen.RowTint.color, S + "고른 목록 항목 칠 = 난이도 색 16%");
        Assert.IsTrue(chosen.RowTint.gameObject.activeInHierarchy && chosen.SelectBar.gameObject.activeInHierarchy, S + "고른 항목 칠 · 막대 보임");
        Assert.AreEqual((Color32)theme.difficultyNormal, (Color32)chosen.SelectBar.color, S + "막대 = 난이도 색");
        foreach (Btn_SongItem item in songSelect.SongItems)
        {
            if (item == chosen) continue;
            Assert.IsFalse(item.RowTint.gameObject.activeSelf || item.SelectBar.gameObject.activeSelf, $"{S}{item.Song.SongId}: 칠 · 막대 없음");
            Assert.AreEqual((Color32)theme.panel, (Color32)item.GetComponent<Image>().color, $"{S}{item.Song.SongId}: 패널 바탕");
        }
        Assert.AreEqual((Color32)theme.accent, (Color32)songSelect.StartButtonColor, S + "시작 버튼 = 포인트색");
        Assert.AreEqual((Color32)theme.accent, (Color32)songSelect.GetTabColor(ChartType.Official), S + "고른 탭 = 포인트색");
        Assert.AreEqual((Color32)theme.panel, (Color32)songSelect.GetTabColor(ChartType.Custom), S + "고르지 않은 탭 = 패널색");

        Debug.Log($"[SongSelectOfficialPlayTests] 진입 선택 {songSelect.ChosenSongId}/{songSelect.ChosenChart.chartId}, 블러 {blur.LastProcessMilliseconds:0.00}ms, 결과 {blur.ResultSize.x}×{blur.ResultSize.y}");
    }

    /// <summary>
    /// 옛 DifficultyColor D3 (같은 화면에서 본다): NORMAL 선택 → 위 3px 줄 + 난이도 색 16% 칠, 레벨 숫자 44 난이도 색.
    /// 나머지 난이도는 줄 없음 · 7% 칠 · 레벨 34. 채보가 없으면 레벨 ―(흐린 글자) · 랭크/NOT PLAYED 없음 · 누를 수 없음. 기록 패널 칠 = NORMAL 16%
    /// </summary>
    private void DifficultyColor()
    {
        const string S = "[2 난이도 색] ";
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        Assert.AreEqual(ChartType.Official, songSelect.CurrentTab, S + "공식 탭");
        Assert.AreEqual(TestCharts.OfficialChartId, songSelect.ChosenChart.chartId, S + "NORMAL 채보");

        UITheme theme = UITheme.Current;
        Btn_Difficulty[] buttons = Get<Btn_Difficulty[]>(songSelect, "difficultyButtons");
        List<string> log = new List<string>();
        foreach (Btn_Difficulty button in buttons)
        {
            Image topLine = Get<Image>(button, "topLine");
            TMP_Text level = Get<TMP_Text>(button, "levelText");
            log.Add($"{button.Difficulty}: 채보 {(button.Chart != null ? "있음" : "없음")}, 줄 {(topLine.gameObject.activeSelf ? "켜짐" : "꺼짐")}, 칠 #{ColorUtility.ToHtmlStringRGBA(button.TintColor)}, 레벨 '{level.text}' {level.fontSize}");

            if (button.Difficulty == GameConstants.Chart.DifficultyNormal)
            {
                Assert.IsTrue(button.IsChosen, S + "NORMAL 고름");
                Assert.IsTrue(topLine.gameObject.activeSelf, S + "NORMAL 위 3px 줄");
                Assert.AreEqual(new Color32(47, 127, 200, 255), (Color32)topLine.color, S + "줄 = NORMAL 47,127,200");
                Assert.AreEqual((Color32)UITheme.WithAlpha(theme.difficultyNormal, 0.16f), (Color32)button.TintColor, S + "고른 탭 16%");
                Assert.AreEqual((Color32)UITheme.WithAlpha(theme.difficultyNormal, 0.16f), (Color32)songSelect.RecordTintColor, S + "기록 패널 16%");
                Assert.AreEqual((Color32)theme.difficultyNormal, (Color32)level.color, S + "레벨 = 난이도 색");
                Assert.AreEqual(Btn_Difficulty.ChosenLevelSize, level.fontSize, S + "고름 44");
                continue;
            }

            Assert.IsFalse(button.IsChosen, $"{S}{button.Difficulty}: 고르지 않음");
            Assert.IsFalse(topLine.gameObject.activeSelf, $"{S}{button.Difficulty}: 줄 없음");
            Assert.AreEqual(Btn_Difficulty.NormalLevelSize, level.fontSize, $"{S}{button.Difficulty}: 안 고름 34");

            ChartData official = ChartRepository.GetCharts(TestCharts.OfficialSongId, ChartType.Official).Find(c => c.difficulty == button.Difficulty);
            Assert.AreEqual(official != null, button.Chart != null, $"{S}{button.Difficulty}: 채보 유무 = 공식 채보 파일");
            Color expected = official != null ? theme.GetDifficulty(button.Difficulty) : theme.textMuted;
            Assert.AreEqual((Color32)UITheme.WithAlpha(expected, 0.07f), (Color32)button.TintColor, $"{S}{button.Difficulty}: 7% 칠");
            Assert.AreEqual((Color32)expected, (Color32)level.color, $"{S}{button.Difficulty}: 레벨 색");
            Assert.AreEqual(official != null, button.Button.interactable, $"{S}{button.Difficulty}: 누를 수 있음 = 채보 있음");
            Assert.AreEqual(official != null ? official.level.ToString() : GameConstants.SongSelect.EmptyValue, level.text, $"{S}{button.Difficulty}: 레벨");
            if (official != null) continue;
            Assert.IsFalse(button.NotPlayedText.gameObject.activeSelf, $"{S}{button.Difficulty}: 채보가 없으면 NOT PLAYED 없음");
            Assert.IsFalse(button.RankImage.gameObject.activeSelf, $"{S}{button.Difficulty}: 채보가 없으면 랭크 없음");
        }
        Debug.Log($"[SongSelectOfficialPlayTests] 난이도 카드: {string.Join(" / ", log)}");
    }

    /// <summary>옛 RankDisplay K1: 기록 없음 → 빈 자리, AP 기록 → Rank_AP + FC. 기록은 메모리에서 바꾸고 끝나면 되돌린다</summary>
    private IEnumerator RankDisplay()
    {
        const string S = "[3 랭크 표시] ";
        PlayerRecordBook book = RecordBook();
        List<ChartRecordData> records = book.Records;
        int savedIndex = records.FindIndex(r => r.chartId == TestCharts.OfficialChartId);
        ChartRecordData savedRecord = book.Find(TestCharts.OfficialChartId);
        ChartRecordData apRecord = new ChartRecordData
        {
            chartId = TestCharts.OfficialChartId, songId = TestCharts.OfficialSongId, chartType = ChartType.Official.ToString(),
            bestScore = GameConstants.Play.MaxScore, bestRank = PlayRank.AP.ToString(), bestAccuracy = 100, maxCombo = 1104,
            isFullCombo = true, isAllPerfect = true, playCount = 1
        };

        try
        {
            SetLastOfficial();

            // 기록 없음
            book.Remove(TestCharts.OfficialChartId);
            yield return LoadAndWait(GameConstants.Scenes.SongSelect);
            Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
            Assert.AreEqual(TestCharts.OfficialChartId, songSelect.ChosenChart.chartId, S + "NORMAL 채보");
            Img_Rank cardRank = songSelect.RecordRank;
            Assert.IsFalse(cardRank.gameObject.activeSelf, S + "기록 없음 → Img_Rank 숨김");
            Assert.IsNotNull(cardRank.EmptyMark, S + "빈 자리 연결");
            Assert.AreEqual("Img_RankEmpty", cardRank.EmptyMark.name, S + "빈 자리 이름");
            Assert.IsTrue(cardRank.EmptyMark.activeInHierarchy, S + "기록 없음 → Img_RankEmpty 보임");
            Assert.IsFalse(songSelect.RecordFullCombo.IsShown, S + "기록 없음 → FC 없음");
            Img_Rank listRank = NormalColumnRank(songSelect);
            Assert.IsFalse(listRank.gameObject.activeSelf, S + "목록: 기록 없음 → 랭크 이미지 숨김");
            Assert.IsNull(listRank.EmptyMark, S + "목록: 기록 없음 → 빈칸 (— 없음)");
            Assert.AreEqual(GameConstants.SongSelect.NotPlayed, songSelect.ScoreText, S + "기록 없음 → NOT PLAYED");
            StringAssert.StartsWith(GameConstants.SongSelect.EmptyValue, songSelect.ComboText, S + "MAX COMBO ― / 최대 콤보");
            StringAssert.Contains($"/ {songSelect.ChosenChart.maxCombo}", songSelect.ComboText, S + "최대 콤보 표시");

            // AP 기록
            PutRecord(book, apRecord, records.Count);
            yield return LoadAndWait(GameConstants.Scenes.SongSelect);
            songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
            cardRank = songSelect.RecordRank;
            Assert.IsTrue(cardRank.gameObject.activeInHierarchy, S + "AP 기록 → Img_Rank 보임");
            Assert.IsFalse(cardRank.EmptyMark.activeSelf, S + "AP 기록 → 빈 자리 숨김");
            Assert.AreEqual("Rank_AP", cardRank.Sprite.name, S + "기록 카드 Rank_AP");
            Assert.AreEqual(116f, cardRank.Size.x, 0.05f, S + "AP는 랭크 칸 폭 116에 맞춤");
            Assert.LessOrEqual(cardRank.Size.y, 84f + 0.05f, S + "AP 높이 84 이하");
            Assert.IsTrue(songSelect.RecordFullCombo.IsShown, S + "AP면 FC도 보임");
            Assert.AreEqual(30f, songSelect.RecordFullCombo.Size.x, 0.05f, S + "FC 폭 30");
            listRank = NormalColumnRank(songSelect);
            Assert.IsTrue(listRank.gameObject.activeInHierarchy, S + "목록 AP 랭크 보임");
            Assert.AreEqual("Rank_AP", listRank.Sprite.name, S + "목록 Rank_AP");
            Assert.AreEqual(18f, listRank.Size.y, 0.05f, S + "목록 랭크 높이 18");

            Debug.Log($"[SongSelectOfficialPlayTests] 랭크: 기록 카드 AP {cardRank.Size.x:0.0}×{cardRank.Size.y:0.0}, FC {songSelect.RecordFullCombo.Size.x:0.0}×{songSelect.RecordFullCombo.Size.y:0.0}, 목록 AP {listRank.Size.x:0.0}×{listRank.Size.y:0.0}");
        }
        finally
        {
            // 다음 단계(배치)가 처음 기록 상태에서 시작하도록 메모리 기록을 되돌린다
            if (PlayerDataManager.HasInstance)
            {
                book.Remove(TestCharts.OfficialChartId);
                if (savedRecord != null) PutRecord(book, savedRecord, Mathf.Min(savedIndex, records.Count));
            }
        }
    }

    /// <summary>옛 SongSelectLayout L1: 공식(기록 없음 / AP) · 나만의 채보 · 새 채보 생성 세 상태 배치</summary>
    private IEnumerator Layout()
    {
        const string S = "[4 배치] ";
        SaveLayoutChart();

        PlayerRecordBook book = RecordBook();
        Dictionary<string, ChartRecordData> byId = Get<Dictionary<string, ChartRecordData>>(book, "byChartId");
        byId.TryGetValue(TestCharts.OfficialChartId, out ChartRecordData savedRecord);
        SongData song = GameManager.Songs.Find(TestCharts.OfficialSongId);
        FieldInfo displayField = typeof(SongData).GetField("bpmDisplay", Private);
        object savedDisplay = displayField.GetValue(song);
        ChartData rangeChart = null;
        List<TimingPointData> savedPoints = null;
        StringBuilder log = new StringBuilder("[SongSelectOfficialPlayTests] 배치\n");
        try
        {
            SongSelectEntryData official = OfficialEntry();

            // ── 공식 · 기록 없음
            byId.Remove(TestCharts.OfficialChartId);
            yield return LoadAndWait(GameConstants.Scenes.SongSelect, official);
            yield return null;
            Canvas_SongSelect view = Object.FindFirstObjectByType<Canvas_SongSelect>();
            Assert.AreEqual(GameConstants.SongSelect.NotPlayed, view.ScoreText, S + "기록 없음 → NOT PLAYED");
            Rect tabs = CardRect(view, "DifficultyList", "RecordPanel");
            Dictionary<string, float> emptyX = ValueXs(view);
            CheckAll(view, S + "공식 · 기록 없음", log);

            // ── 공식 · AP 기록
            byId[TestCharts.OfficialChartId] = new ChartRecordData
            {
                chartId = TestCharts.OfficialChartId, songId = TestCharts.OfficialSongId, chartType = ChartType.Official.ToString(),
                bestScore = GameConstants.Play.MaxScore, bestRank = PlayRank.AP.ToString(), bestAccuracy = 100,
                maxCombo = view.ChosenChart.maxCombo, isFullCombo = true, isAllPerfect = true, playCount = 1
            };
            yield return LoadAndWait(GameConstants.Scenes.SongSelect, official);
            yield return null;
            view = Object.FindFirstObjectByType<Canvas_SongSelect>();
            Assert.AreEqual("1000000", view.ScoreText, S + "AP 점수");
            Dictionary<string, float> recordX = ValueXs(view);
            log.Append("| x 위치 | 기록 없음 | 기록 있음 |\n|---|---|---|\n");
            foreach (string key in emptyX.Keys)
            {
                log.Append($"| {key} | {emptyX[key]:0.0} | {recordX[key]:0.0} |\n");
                Assert.AreEqual(emptyX[key], recordX[key], 0.1f, $"{S}{key}: 기록이 있든 없든 같은 x");
            }
            CheckAll(view, S + "공식 · AP 기록", log);

            // 목록: 고른 곡의 고른 난이도만 밑줄 + 난이도 색, 채보 없는 난이도는 빈칸
            foreach (Btn_SongItem item in view.SongItems)
            {
                foreach (Btn_SongItem.DifficultyColumn column in item.DifficultyColumns)
                {
                    ChartData chart = ChartRepository.GetCharts(item.Song.SongId, ChartType.Official).Find(c => c.difficulty == column.difficulty);
                    bool marked = item.IsChosen && column.difficulty == GameConstants.Chart.DifficultyNormal;
                    Assert.AreEqual(chart != null ? chart.level.ToString() : string.Empty, column.levelText.text, S + "채보 없는 난이도는 빈칸");
                    Assert.AreEqual(marked, column.underline.gameObject.activeSelf, $"{S}{item.Song.SongId} {column.difficulty}: 밑줄");
                    Assert.AreEqual(item.IsChosen ? 24f : 20f, column.levelText.fontSize, S + "고른 곡 24, 나머지 20");
                    if (marked) Assert.AreEqual((Color32)UITheme.Current.difficultyNormal, (Color32)column.levelText.color, S + "난이도 색");
                }
            }

            // 난이도 전환: 탭 · 패널 · 목록 줄 막대 · 줄 바탕 · 숫자 밑줄이 한 번에 같은 색 (HARD는 공식 채보가 없어 메모리 채보로 채운다)
            CheckAccents(view, song, log, S);

            // BPM: Main / Range, TIME 위치 고정
            RectTransform time = Find(view, "Txt_Time");
            float timeY = Center(time).y;
            List<string> bpmRows = new List<string>();
            foreach (Btn_SongItem item in view.SongItems)
                bpmRows.Add($"| {item.Song.Title} | {item.Song.BpmDisplay} | {item.Song.DisplayBpm} | {BpmDisplayRules.Format(item.Song, null)} |");
            string main = view.BpmText;
            // 공식 채보는 BPM 구간이 하나(150)라 범위가 안 나온다. 메모리의 채보 구간만 잠깐 두 개로 바꿔 범위 표기를 본다 (파일은 그대로)
            rangeChart = view.ChosenChart;
            savedPoints = rangeChart.timingPoints;
            rangeChart.timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 148.2f }, new TimingPointData { beat = 16f, bpm = 156f } };
            displayField.SetValue(song, SongBpmDisplay.Range);
            Call(view, "RefreshBpm");
            Canvas.ForceUpdateCanvases();
            string range = view.BpmText;
            StringAssert.Contains(">~</color>", range, S + "범위 표기");
            Assert.AreEqual(timeY, Center(time).y, 0.01f, S + "범위 표기여도 TIME 위치 고정");
            CheckAll(view, S + "공식 · BPM 범위", log);
            displayField.SetValue(song, savedDisplay);
            rangeChart.timingPoints = savedPoints;
            Call(view, "RefreshBpm");
            Assert.AreEqual(main, view.BpmText, S + "BPM 방식 되돌림");
            log.Append($"| 곡 | 방식 | displayBpm | 표기 |\n|---|---|---|---|\n{string.Join("\n", bpmRows)}\n| {song.Title} NORMAL 채보 | Main | {song.DisplayBpm} | {main} |\n| {song.Title} NORMAL 채보 (구간 148.2 / 156으로 바꿈) | Range | {song.DisplayBpm} | {range} |\n");

            // 키 안내에 배속이 없고 1 · 2 배속은 그대로
            List<string> guide = view.KeyGuide.Describe();
            Assert.IsFalse(guide.Exists(line => line.Contains(GameConstants.SongSelect.SpeedLabelKo)), S + "키 안내에 배속 없음: " + string.Join(" / ", guide));
            float before = view.ScrollMultiplier;
            yield return Tap(Key.Digit2);
            float up = view.ScrollMultiplier;
            yield return Tap(Key.Digit1);
            float down = view.ScrollMultiplier;
            Assert.AreEqual(before + 0.1f, up, 1e-3f, S + "2 = 배속 올림");
            Assert.AreEqual(before, down, 1e-3f, S + "1 = 배속 내림");
            log.Append($"키 안내: {string.Join(" / ", guide)}\n배속: {before:0.0} → 2 키 {up:0.0} → 1 키 {down:0.0}\n");

            // ── 나만의 채보 · 채보 줄
            yield return LoadAndWait(GameConstants.Scenes.SongSelect,
                new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Custom, chartId = LayoutChartId });
            yield return null;
            view = Object.FindFirstObjectByType<Canvas_SongSelect>();
            Assert.AreEqual(LayoutChartId, view.ChosenChart.chartId, S + "나만의 채보 진입");
            Assert.AreEqual(GameConstants.SongSelect.MyChartHeader, view.DifficultyHeader, S + "나만의 채보 머리");
            Assert.IsFalse(view.IsDifficultyKeysShown, S + "←→ 숨김");
            Rect header = CardRect(view, "MyChartHeader", "RecordPanel");
            Assert.AreEqual(30f, Find(view, "DifficultyRow").rect.height, 0.01f, S + "난이도 줄 30 고정");
            Assert.AreEqual((Color32)UITheme.WithAlpha(UITheme.Current.difficultyCustom, 0.16f), (Color32)view.RecordTintColor, S + "기록 패널 CUSTOM 보라 16%");
            UIMarqueeText name = Find(view, "MyChartHeader").GetComponentInChildren<UIMarqueeText>();
            log.Append($"나만의 채보 BPM: {view.BpmText} (구간 148.2 / 156, Main), 이름 칸 {name.CellWidth:0} / 글자 {name.TextWidth:0} IsScrolling={name.IsScrolling}, {Find(view, "Txt_MyChartModified").GetComponent<TMP_Text>().text}\n");
            Assert.IsTrue(name.IsScrolling, S + "긴 채보 이름은 흐른다");
            Assert.AreEqual("150", view.BpmText, S + "Main이면 나만의 채보도 채보 구간(148.2 / 156)이 아니라 곡의 대표 BPM");
            CheckAll(view, S + "나만의 채보", log);
            Btn_MyChartItem row = null;
            foreach (Btn_MyChartItem item in view.MyChartRows)
            {
                Assert.AreEqual(item.IsChosen, item.RowTint.gameObject.activeSelf && item.SelectBar.gameObject.activeSelf, S + "고른 채보 줄만 강조");
                if (item.IsChosen) row = item;
            }
            string custom = Hex(UITheme.Current.difficultyCustom);
            log.Append($"| 나만의 채보 | 위 줄 {Hex(view.MyChartTopLineColor)} · 레벨 {Hex(view.MyChartLevelColor)} · 머리 칠 {Hex(view.MyChartHeaderTintColor)} | 패널 {Hex(view.RecordTintColor)} | 막대 {Hex(row.SelectBar.color)} | 바탕 {Hex(row.RowTint.color)} |\n");
            foreach (Color color in new[] { view.MyChartTopLineColor, view.MyChartLevelColor, row.SelectBar.color }) Assert.AreEqual(custom, Hex(color), S + "CUSTOM 보라");
            foreach (Color color in new[] { view.MyChartHeaderTintColor, view.RecordTintColor, row.RowTint.color }) Assert.AreEqual(Hex(UITheme.WithAlpha(UITheme.Current.difficultyCustom, 0.16f)), Hex(color), S + "CUSTOM 보라 16%");

            // ── 새 채보 생성
            int addRow = view.MyChartNavigator.AddRowOfGroup(view.ChosenStop.Group);
            Call(view, "ChooseStop", addRow, "테스트");
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(view.IsNewChartCardShown, S + "새 채보 카드");
            Assert.IsFalse(view.IsRecordPanelShown, S + "기록 패널 숨김");
            Assert.AreEqual("MY CHART · 새 채보 생성", view.DifficultyHeader, S + "새 채보 머리");
            StringAssert.IsMatch(@"^곡 \d\d / \d\d · 새 채보 생성$", view.MyChartCountText.text, S + "위쪽 숫자");
            Assert.AreEqual("새 채보 생성", view.StartLabel, S + "시작 버튼 글자");
            Rect newCard = CardRect(view, "Img_NewChartCard", "Img_NewChartCard");
            Assert.AreEqual(Hex(UITheme.WithAlpha(UITheme.Current.difficultyCustom, 0.08f)), Hex(view.NewChartCardColor), S + "새 채보 카드 칠 8%");
            CheckAll(view, S + "새 채보 생성", log);

            log.Append("| 상태 | 위끝 | 아래끝 | x | 폭 |\n|---|---|---|---|---|\n");
            foreach ((string label, Rect rect) in new[] { ("공식", tabs), ("나만의 채보", header), ("새 채보 생성", newCard) })
            {
                log.Append($"| {label} | {rect.yMin:0.0} | {rect.yMax:0.0} | {rect.xMin:0.0} | {rect.width:0.0} |\n");
                Assert.AreEqual(80f, rect.xMin, 0.1f, $"{S}{label} 카드 x");
                Assert.AreEqual(1028f, rect.width, 0.1f, $"{S}{label} 카드 폭");
                Assert.AreEqual(680f, rect.yMin, 0.1f, $"{S}{label} 카드 위끝");
                Assert.AreEqual(916f, rect.yMax, 0.1f, $"{S}{label} 카드 아래끝");
            }
            Debug.Log(log.ToString());
        }
        finally
        {
            // SongData는 에셋이라 플레이 모드에서 바꾼 값이 남으므로 꼭 되돌린다
            if (rangeChart != null) rangeChart.timingPoints = savedPoints;
            displayField.SetValue(song, savedDisplay);
            if (savedRecord != null) byId[TestCharts.OfficialChartId] = savedRecord;
            else byId.Remove(TestCharts.OfficialChartId);
        }
    }

    // ═════════════ 2. 효과음 · 배속 꾹 누르기 · 키 안내 · 설정 · 편집 ═════════════

    /// <summary>1단계 시간: 효과음 S1 5.5 + KeyControl K1 3.9 + D2 4.2초</summary>
    [UnityTest]
    public IEnumerator SongSelect_Official_SoundSpeedKeyGuideSettingsEdit()
    {
        SaveEditChart();
        yield return OfficialSound();
        yield return SpeedKeyHold();
        yield return KeyGuideSettingsEdit();
    }

    /// <summary>옛 SongSelectSound S1: 공식 탭 이동 · 클릭 소리 횟수 (끝에 ESC → 타이틀)</summary>
    private IEnumerator OfficialSound()
    {
        const string S = "[1 효과음] ";
        Mark();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, OfficialEntry());
        yield return WaitRealtime(0.2f);
        Canvas_SongSelect s = Object.FindFirstObjectByType<Canvas_SongSelect>();
        EventSystem es = EventSystem.current;
        AssertSounds(0, 0, S + "곡 선택 진입 (로딩이 걷힌 뒤)");

        // ←→ 난이도: NORMAL → HARD 1, 끝에서 → 0, ← NORMAL 1
        Mark();
        CallKey(s, "OnNextChart"); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, S + "→ 난이도");
        Mark();
        CallKey(s, "OnNextChart"); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "끝에서 → (안 바뀜)");
        Mark();
        CallKey(s, "OnPrevChart"); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, S + "← 난이도");

        // 난이도 탭 클릭: 다른 탭 1, 지금 탭 0
        Mark();
        s.DifficultyButtons[0].Button.onClick.Invoke(); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, S + "난이도 탭 클릭 (EASY)");
        Mark();
        s.DifficultyButtons[0].Button.onClick.Invoke(); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "고른 난이도 다시 클릭");

        // 채보가 없는 난이도: HARD 채보를 비운 뒤 그쪽으로 가지 않음 · 그 탭 클릭 0 (화면 안에서만, 다음 곡 고르면 다시 채운다)
        Btn_Difficulty hard = s.DifficultyButtons[s.DifficultyButtons.Count - 1];
        CallKey(s, "OnNextChart"); yield return WaitRealtime(Gap); // NORMAL
        hard.SetChart(null, null);
        Mark();
        CallKey(s, "OnNextChart"); yield return WaitRealtime(Gap);
        Call(s, "ChooseDifficulty", hard);
        yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "채보가 없는 난이도");

        // Tab: 한 번에 정확히 1 (목록 · 선택 재구성 소리 없음), 탭 버튼 클릭도 1
        Mark();
        CallKey(s, "OnSwitchTab"); yield return WaitRealtime(Gap);
        Assert.AreEqual(ChartType.Custom, s.CurrentTab, S + "Tab → 나만의 채보");
        AssertSounds(1, 0, S + "Tab → 나만의 채보");
        Mark();
        Get<Button>(s, "officialTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
        Assert.AreEqual(ChartType.Official, s.CurrentTab, S + "공식 탭 버튼 → 공식");
        AssertSounds(1, 0, S + "공식 탭 버튼 클릭");
        Mark();
        Get<Button>(s, "officialTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "지금 탭 다시 클릭");

        // ↑↓ 곡 목록: 맨 위까지 올라가며 바뀐 만큼, 맨 위에서 ↑ 0, ↓ 1
        int changes = 0;
        for (int i = 0; i < s.SongItems.Count + 1; i++)
        {
            SongData before = s.CurrentSong;
            Mark();
            Move(es, MoveDirection.Up); yield return WaitRealtime(Gap);
            bool changed = s.CurrentSong != before;
            AssertSounds(changed ? 1 : 0, 0, $"{S}↑ {(changed ? "곡 바뀜" : "맨 위")}");
            if (!changed) break;
            changes++;
        }
        Assert.AreEqual(s.SongItems[0].Song, s.CurrentSong, S + "맨 위 곡");
        Mark();
        Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, S + "↓ 곡");

        // 곡 줄 마우스 클릭: 다른 곡 1, 같은 곡 0
        Mark();
        PointerDown(es, s.SongItems[0].gameObject); yield return WaitRealtime(Gap);
        Assert.AreEqual(s.SongItems[0].Song, s.CurrentSong, S + "곡 줄 클릭 → 그 곡");
        AssertSounds(1, 0, S + "곡 줄 클릭");
        Mark();
        PointerDown(es, s.SongItems[0].gameObject); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "같은 곡 줄 클릭");

        // 1 · 2 배속: 바뀌면 1, 끝값에서 0
        Mark();
        CallKey(s, "OnSpeedUpStarted"); CallKey(s, "OnSpeedUpCanceled"); yield return WaitRealtime(Gap);
        CallKey(s, "OnSpeedDownStarted"); CallKey(s, "OnSpeedDownCanceled"); yield return WaitRealtime(Gap);
        AssertSounds(2, 0, S + "2 · 1 배속 (각 1)");
        int savedSteps = Get<int>(s, "speedSteps");
        Set(s, "speedSteps", ScrollSpeedRules.MaxSteps);
        Mark();
        CallKey(s, "OnSpeedUpStarted"); CallKey(s, "OnSpeedUpCanceled"); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "최대 배속에서 2");
        Set(s, "speedSteps", ScrollSpeedRules.MinSteps);
        CallKey(s, "OnSpeedDownStarted"); CallKey(s, "OnSpeedDownCanceled"); yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "최소 배속에서 1");
        Set(s, "speedSteps", savedSteps);

        // 팝업이 열린 동안 뒤 화면 키: 0
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, false), S + "확인 팝업 열기");
        yield return null;
        Mark();
        Move(es, MoveDirection.Down);
        CallKey(s, "OnSwitchTab"); CallKey(s, "OnNextChart"); CallKey(s, "OnPrevChart");
        CallKey(s, "OnSpeedUpStarted"); CallKey(s, "OnSpeedUpCanceled");
        yield return WaitRealtime(Gap);
        AssertSounds(0, 0, S + "팝업 열림 중 ↑↓ · Tab · ←→ · 2");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "확인 팝업 닫힘");
        AssertSounds(0, 1, S + "확인 팝업 ESC 클릭 1 · 닫힘 선택 복원 이동 0");

        // ESC → 타이틀: 클릭 1 (로딩 중에도 재생)
        Mark();
        Object.FindFirstObjectByType<SongSelectScene>().OnBack();
        Assert.IsTrue(GameManager.Scene.IsLoading, S + "타이틀로 로딩 시작");
        AssertSounds(0, 1, S + "ESC 타이틀");
        Assert.Greater(sound.ActiveSfxSourceCount, 0, S + "클릭 소리 재생 중");
        Debug.Log($"[SongSelectOfficialPlayTests] 효과음: ↑ 곡 바뀜 {changes}회");
        yield return WaitScene(GameConstants.Scenes.Title);
    }

    /// <summary>
    /// 옛 KeyControl K1: 공식 탭 키 안내, 2 꾹 누르기 → 지연 뒤 계속 오름, 떼면 멈춤.
    /// 배속 키 반복(0.4초 지연, 0.08초 간격)은 실제 시간(realtimeSinceStartup)으로 재므로 재생 배율과 상관없다. 마감만 실제 8초로 둔다 (옛 [NormalSpeed]의 Deadline(8)과 같음).
    /// </summary>
    private IEnumerator SpeedKeyHold()
    {
        const string S = "[2 배속 꾹 누르기] ";
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, OfficialEntry());
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        CollectionAssert.AreEqual(new[] { "ESC 타이틀", "F1 설정", "Tab 공식 ↔ 나만의 채보", "↑↓ 곡 이동", "←→ 난이도 변경" }, songSelect.KeyGuide.Describe(),
            S + "공식 탭 키 안내 (12/1): 공통 키 앞, Enter 시작은 시작 버튼에 보여 뺀다. 배속은 배속 줄에 보여 없다 (11/25)");

        // 바닥(1.0)에서 시작하도록 1을 꾹 누른다 (저장된 마지막 배속에서 시작하므로 최고 8.0 → 1.0도 넉넉히: 0.4 + 69 × 0.08 ≈ 6초)
        float start = songSelect.ScrollMultiplier;
        Press(Key.Digit1);
        float deadline = Time.realtimeSinceStartup + 8f;
        while (songSelect.ScrollMultiplier > 1f + 1e-4f)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{S}1을 꾹 누르면 최저 배속까지 내려간다 (x{start:0.0} → x{songSelect.ScrollMultiplier:0.0})");
            yield return null;
        }
        ReleaseAll();
        yield return null;
        Assert.AreEqual(1f, songSelect.ScrollMultiplier, 1e-4f, S + "최저 배속 1.0");

        Press(Key.Digit2);
        yield return null;
        Assert.AreEqual(1.1f, songSelect.ScrollMultiplier, 1e-4f, S + "누른 순간 한 번");
        yield return WaitRealtime((float)GameConstants.Play.SpeedKeyRepeatDelaySeconds * 0.5f);
        Assert.AreEqual(1.1f, songSelect.ScrollMultiplier, 1e-4f, S + "지연 시간 전에는 그대로");
        yield return WaitRealtime((float)GameConstants.Play.SpeedKeyRepeatDelaySeconds * 0.5f + (float)GameConstants.Play.SpeedKeyRepeatIntervalSeconds * 4.5f);
        float held = songSelect.ScrollMultiplier;
        Assert.GreaterOrEqual(held, 1.5f - 1e-4f, $"{S}지연 뒤 계속 오른다 (x{held:0.0})");
        Assert.IsTrue(songSelect.TestIsSpeedKeyHeld(true), S + "2 누름 상태");

        ReleaseAll();
        yield return null;
        float released = songSelect.ScrollMultiplier;
        yield return WaitRealtime(0.4f);
        Assert.AreEqual(released, songSelect.ScrollMultiplier, 1e-4f, S + "떼면 멈춘다");
        Assert.IsFalse(songSelect.TestIsSpeedKeyHeld(true), S + "뗀 상태");
        Debug.Log($"[SongSelectOfficialPlayTests] 배속 꾹 누르기: 꾹 누른 뒤 x{held:0.0}, 뗀 뒤 x{released:0.0}");
    }

    /// <summary>옛 SongSelectDelete D2: 키 안내 줄 3상태 · 버튼 배치 · F1 설정 · 톱니 · 편집 버튼 (끝에 에디터로 들어간다)</summary>
    private IEnumerator KeyGuideSettingsEdit()
    {
        const string S = "[3 키 안내 · 설정 · 편집] ";
        yield return LoadAndWait(GameConstants.Scenes.SongSelect, OfficialEntry());
        Canvas_SongSelect view = Object.FindFirstObjectByType<Canvas_SongSelect>();
        EventSystem es = EventSystem.current;
        StringBuilder log = new StringBuilder("[SongSelectOfficialPlayTests] 키 안내 · 설정 · 편집\n| 상태 | 키 안내 | ←→ 시작 x | 줄 끝 x |\n|---|---|---|---|\n");

        // 키 안내 3상태
        float official = GuideRow(view, "공식", log, out float officialEnd);
        Assert.AreEqual("Official", view.KeyGuideStateName, S + "공식 상태");
        CollectionAssert.AreEqual(new[] { "ESC 타이틀", "F1 설정", "Tab 공식 ↔ 나만의 채보", "↑↓ 곡 이동", "←→ 난이도 변경" }, view.KeyGuide.Describe(), S + "공식 키 안내");
        Assert.IsFalse(view.EditButton.gameObject.activeSelf, S + "공식 탭 편집 버튼 숨김");
        yield return Tap(Key.Tab);
        Assert.AreEqual(ChartType.Custom, view.CurrentTab, S + "Tab → 나만의 채보");
        Call(view, "ChooseStop", view.MyChartNavigator.StopOfChart(RowIndex(view, EditChartId)), "테스트");
        yield return null;
        float chart = GuideRow(view, "채보 줄", log, out float chartEnd);
        CollectionAssert.AreEqual(new[] { "ESC 타이틀", "F1 설정", "Tab 공식 ↔ 나만의 채보", "↑↓ 채보 이동", "←→ 곡 변경", "Del 삭제" }, view.KeyGuide.Describe(), S + "채보 줄 키 안내");
        Assert.IsTrue(view.EditButton.gameObject.activeSelf, S + "채보 줄 → 편집 버튼");
        GameObject guideItem = view.KeyGuide.GetVisibleItem(0).gameObject;
        Call(view, "RefreshKeyGuide");
        Assert.AreSame(guideItem, view.KeyGuide.GetVisibleItem(0).gameObject, S + "같은 상태면 다시 만들지 않음");
        int addRow = view.MyChartNavigator.AddRowOfGroup(view.ChosenStop.Group);
        Call(view, "ChooseStop", addRow, "테스트");
        yield return null;
        float add = GuideRow(view, "+ 줄", log, out float addEnd);
        CollectionAssert.AreEqual(new[] { "ESC 타이틀", "F1 설정", "Tab 공식 ↔ 나만의 채보", "↑↓ 채보 이동", "←→ 곡 변경" }, view.KeyGuide.Describe(), S + "+ 줄 키 안내");
        Assert.IsFalse(view.EditButton.gameObject.activeSelf, S + "+ 줄 편집 버튼 숨김");
        Assert.AreEqual(official, chart, 0.5f, S + "←→ 시작 x 같음 (공식 / 채보 줄)");
        Assert.AreEqual(official, add, 0.5f, S + "←→ 시작 x 같음 (공식 / + 줄)");
        float maxEnd = Mathf.Max(officialEnd, Mathf.Max(chartEnd, addEnd));
        Assert.LessOrEqual(maxEnd, 1003.5f, S + "줄 끝 x ≤ 약 1003");

        // 버튼 배치 (채보 줄 상태로 되돌려 편집 · 휴지통이 보이게)
        Call(view, "ChooseStop", view.MyChartNavigator.StopOfChart(RowIndex(view, EditChartId)), "테스트");
        yield return null;
        Canvas.ForceUpdateCanvases();
        log.Append("| 버튼 | x 범위 | y 범위 | Canvas 안 |\n|---|---|---|---|\n");
        Rect edit = ButtonRow(view, (RectTransform)view.EditButton.transform, log, S);
        ButtonRow(view, (RectTransform)view.SettingsButton.transform, log, S);
        ButtonRow(view, (RectTransform)view.DeleteChartButton.transform, log, S);
        ButtonRow(view, (RectTransform)view.EditButton.transform.parent.Find("Btn_Start"), log, S);
        Assert.AreEqual(1404f, edit.xMin, 0.5f, S + "편집 버튼 x 1404");
        Assert.AreEqual(1592f, edit.xMax, 0.5f, S + "편집 버튼 x 1592");
        Assert.Less(maxEnd, edit.xMin, S + "키 안내 줄이 편집 버튼과 겹치지 않음");
        Rect gear = InView(view, (RectTransform)view.SettingsButton.transform);
        Assert.AreEqual(1840f, gear.center.x, 0.5f, S + "톱니 중심 x 1840");
        Assert.AreEqual(70f, gear.center.y, 0.5f, S + "톱니 중심 (1840, 70)");
        Assert.AreEqual(48f, gear.width, 0.5f, S + "톱니 폭 48");
        foreach (TMP_Text text in view.EditButton.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing, $"{S}{text.name} 넘침");
        }
        log.Append($"편집 버튼 글자: [{view.EditButton.KeyText.text}] {view.EditButton.LabelText.text} {view.EditButton.LabelEnText.text}\n");

        // F1 → 설정 창 (미리 듣기 계속)
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        GameObject rowObject = es.currentSelectedGameObject;
        Assert.AreEqual(view.MyChartRows[RowIndex(view, EditChartId)].gameObject, rowObject, S + "선택 = 테스트 채보 줄");
        yield return Tap(Key.F1);
        Assert.AreSame(settings, GameManager.UI.TopPopup, S + "F1 → 설정");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsTrue(GameManager.Sound.IsPreviewPlaying, S + "설정 창이 열려도 미리 듣기 계속");

        // 열린 동안 곡 선택 키 막힘 (Tab은 설정 창 탭만)
        SettingsTab settingsTab = settings.CurrentTab;
        string chosen = view.ChosenChart.chartId;
        float speed = view.ScrollMultiplier;
        int editorStarts = InGameLauncher.EditorStartCount;
        yield return Tap(Key.Tab);
        Assert.AreEqual(ChartType.Custom, view.CurrentTab, S + "설정 창의 Tab은 곡 선택 탭을 바꾸지 않음");
        Assert.AreNotEqual(settingsTab, settings.CurrentTab, S + "설정 창 탭은 바뀜");
        log.Append($"설정 창 Tab: 설정 탭 {settingsTab} → {settings.CurrentTab}, 곡 선택 탭 {view.CurrentTab} 그대로\n");
        // Enter는 설정 창의 선택된 버튼을 누르므로 여기서는 뺀다 (곡 선택 시작도 같은 IsShortcutBlocked로 막힌다)
        foreach (Key key in new[] { Key.LeftArrow, Key.RightArrow, Key.Digit1, Key.Digit2, Key.E, Key.Delete, Key.F1 })
        {
            yield return Tap(key);
            Assert.AreSame(settings, GameManager.UI.TopPopup, $"{S}{key}: 설정 창 그대로");
        }
        Assert.AreEqual(chosen, view.ChosenChart.chartId, S + "←→ · Del 막힘");
        Assert.AreEqual(speed, view.ScrollMultiplier, 1e-4f, S + "1 · 2 막힘");
        Assert.AreEqual(editorStarts, InGameLauncher.EditorStartCount, S + "E 막힘");
        Assert.AreEqual(GameConstants.Scenes.SongSelect, SceneManager.GetActiveScene().name, S + "곡 선택 그대로");
        log.Append("설정 창이 열린 동안 ←→ · 1 · 2 · E · Del · F1: 곡 선택 변화 없음\n");

        // ESC → 닫힘 → 원래 선택
        yield return Tap(Key.Escape);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "ESC → 설정 닫힘");
        Assert.AreEqual(rowObject, es.currentSelectedGameObject, S + "설정을 닫으면 원래 선택");

        // 톱니 클릭 → 설정
        PointerEventData pointer = Pointer(es);
        ExecuteEvents.Execute(view.SettingsButton.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        Assert.IsTrue(view.SettingsButton.IsRingShown, S + "마우스 올림 = 하늘색 링");
        ExecuteEvents.Execute(view.SettingsButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        Assert.AreSame(settings, GameManager.UI.TopPopup, S + "톱니 클릭 → 설정");
        ExecuteEvents.Execute(view.SettingsButton.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        settings.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        yield return null;
        Assert.AreEqual(rowObject, es.currentSelectedGameObject, S + "톱니로 연 설정을 닫아도 고른 줄");

        // 편집 버튼 클릭 = E (같은 진입 함수)
        ExecuteEvents.Execute(view.EditButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        Assert.AreEqual(editorStarts + 1, InGameLauncher.EditorStartCount, S + "편집 버튼 → 에디터 (E와 같은 InGameLauncher.StartEditor)");
        Assert.AreEqual(EditChartId, InGameLauncher.LastEditorEntry.chartId, S + "에디터 진입 채보");
        log.Append($"편집 버튼 클릭: 에디터 진입 {InGameLauncher.LastEditorEntry.songId}/{InGameLauncher.LastEditorEntry.chartId}\n");
        Debug.Log(log.ToString());
        yield return WaitScene(GameConstants.Scenes.Editor);
    }

    // ═════════════ 3. 전광판 · 크로스페이드 · 최대 콤보 · Enter 인게임 ═════════════

    /// <summary>1단계 시간: Marquee M1 11.1 + S2 3.6 + L2 3.6초 (전광판 한 바퀴는 실제 시간이라 길다)</summary>
    [UnityTest]
    public IEnumerator SongSelect_Official_MarqueeCrossfadeMaxComboEnter()
    {
        yield return Marquee();
        yield return CrossfadeMaxComboEnter();
    }

    /// <summary>옛 Marquee M1: 곡 선택 큰 제목 · 목록 고른 칸 · 나만의 채보 줄 전광판</summary>
    private IEnumerator Marquee()
    {
        const string S = "[1 전광판] ";
        SetLastOfficial();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect);
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        UIMarqueeText big = MarqueeOf(Get<TMP_Text>(songSelect, "songTitleText"));
        StringBuilder log = new StringBuilder("[SongSelectOfficialPlayTests] 전광판\n| 칸 | 칸 폭 | 글자 | 글자 폭 | IsScrolling | 이동 거리 |\n|---|---|---|---|---|---|\n");

        Btn_SongItem shortItem = null;
        Btn_SongItem longItem = null;
        foreach (Btn_SongItem item in songSelect.SongItems)
        {
            if (item.Song.SongId == TestCharts.OfficialSongId) shortItem = item;
            if (item.Song.SongId == LongSongId) longItem = item;
        }
        MarqueeRow(log, big);
        Assert.AreEqual(ShortTitle, big.Text.text, S + "큰 제목 = 짧은 제목");
        Assert.IsFalse(big.IsScrolling, S + "짧은 제목은 그대로");
        Assert.IsTrue(shortItem.TitleMarquee.IsPlaying, S + "고른 칸");
        Assert.IsFalse(longItem.TitleMarquee.IsPlaying, S + "고르지 않은 칸");
        Assert.AreEqual(TextOverflowModes.Ellipsis, longItem.TitleMarquee.Text.overflowMode, S + "고르지 않은 칸은 …");
        Assert.AreEqual(shortItem.TitleMarquee.Text.preferredHeight, ((RectTransform)shortItem.TitleMarquee.transform).rect.height, 0.5f, S + "칸 높이 = 글자 선호 높이 (레이아웃 그대로)");

        // 11/25 개편으로 제목 칸이 548로 넓어져 이 제목이 들어간다 → 흐름을 보려고 칸을 예전 폭(460)으로 줄인다
        Assert.AreEqual(548f, big.CellWidth, 0.5f, S + "곡 정보 칸 폭");
        RectTransform bigCell = (RectTransform)big.transform;
        bigCell.sizeDelta = new Vector2(460f, bigCell.sizeDelta.y);

        // 긴 제목 곡으로 바꿈
        EventSystem.current.SetSelectedGameObject(longItem.gameObject);
        yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual(LongTitle, big.Text.text, S + "큰 제목 = 긴 제목");
        MarqueeRow(log, big);
        MarqueeRow(log, longItem.TitleMarquee);
        MarqueeRow(log, shortItem.TitleMarquee);
        Assert.IsTrue(big.IsScrolling, S + "긴 제목은 흐른다");
        Assert.AreEqual(0f, big.CurrentOffset, S + "바꾼 직후 처음 상태");
        Assert.Less(big.Elapsed, 0.5f, S + "바꾼 직후 경과 시간");
        Assert.IsTrue(longItem.TitleMarquee.IsPlaying, S + "고른 칸(긴 제목) 재생");
        Assert.IsFalse(shortItem.TitleMarquee.IsPlaying, S + "고른 칸이 바뀌면 이전 칸은 멈춤");
        Assert.AreEqual(TextOverflowModes.Ellipsis, shortItem.TitleMarquee.Text.overflowMode, S + "이전 칸은 …");

        // 한 바퀴 (실제 시간)
        float overflow = big.OverflowWidth;
        float cycle = MarqueeTimeline.CycleSeconds(overflow);
        log.Append($"한 바퀴: 멈춤 1.5 → 이동 {MarqueeTimeline.MoveSeconds(overflow):0.00} → 멈춤 1.0 → 되돌림 0.5 = {cycle:0.00}초. 잰 값(t:위치): ");
        float start = Time.unscaledTime - big.Elapsed;
        float nextLog = 0f;
        float maxError = 0f;
        float maxOffset = 0f;
        while (Time.unscaledTime - start < cycle - 0.05f)
        {
            float t = Time.unscaledTime - start;
            MarqueeTimeline.Evaluate(t, overflow, out float expected, out _);
            if (t < cycle - GameConstants.Marquee.ReturnFade * 2f) maxError = Mathf.Max(maxError, Mathf.Abs(expected - big.CurrentOffset));
            Assert.AreEqual(-big.CurrentOffset, big.Text.rectTransform.anchoredPosition.x, 0.01f, S + "글자 위치 = -오프셋");
            maxOffset = Mathf.Max(maxOffset, big.CurrentOffset);
            if (t >= nextLog)
            {
                log.Append($"{t:0.00}:{big.CurrentOffset:0.0} ");
                nextLog += 0.5f;
            }
            yield return null;
        }
        log.Append($"| 실제 시각 시간표와 차이 최대 {maxError:0.00}px, 최대 위치 {maxOffset:0.0} / {overflow:0.0}\n");
        Assert.Less(maxError, 6f, S + "시간표와 0.1초 안");
        Assert.AreEqual(overflow, maxOffset, 0.01f, S + "끝 글자까지");

        // 흐르는 도중 곡을 바꾸면 처음 상태
        float moveUntil = Time.unscaledTime + 3f;
        while (big.CurrentOffset <= 0f && Time.unscaledTime < moveUntil) yield return null;
        Assert.Greater(big.CurrentOffset, 0f, S + "흐르는 중");
        Assert.That(() =>
        {
            for (int i = 0; i < 60; i++) big.Tick(0.016f);
        }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory(), S + "실제 화면에서 60프레임 GC 할당 0");
        EventSystem.current.SetSelectedGameObject(shortItem.gameObject);
        yield return null;
        yield return null;
        Assert.AreEqual(ShortTitle, big.Text.text, S + "짧은 제목으로 돌아옴");
        Assert.AreEqual(0f, big.CurrentOffset, S + "곡을 바꾸면 처음 상태");
        Assert.AreEqual(0f, longItem.TitleMarquee.CurrentOffset, S + "푼 칸도 처음 위치");
        Assert.AreEqual(TextOverflowModes.Ellipsis, longItem.TitleMarquee.Text.overflowMode, S + "푼 칸은 …");

        // 목록 고른 칸 · 나만의 채보 줄에 아주 긴 글자
        yield return CheckMarquee(log, shortItem.TitleMarquee, VeryLongTitle, S, true);
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SongSelect/Btn_MyChartItem.prefab");
        Btn_MyChartItem row = Object.Instantiate(prefab, songSelect.transform).GetComponent<Btn_MyChartItem>();
        ((RectTransform)row.transform).sizeDelta = new Vector2(480f, 60f);
        row.Init(new ChartData { chartId = "x", chartName = VeryLongTitle, level = 1 }, null);
        yield return null;
        yield return null;
        Assert.IsFalse(row.ChartNameMarquee.IsScrolling, S + "고르지 않은 줄");
        Assert.AreEqual(TextOverflowModes.Ellipsis, row.ChartNameMarquee.Text.overflowMode, S + "고르지 않은 줄은 …");
        row.SetChosen(true);
        yield return CheckMarquee(log, row.ChartNameMarquee, VeryLongTitle, S, true);
        yield return CheckMarquee(log, row.ChartNameMarquee, "연습", S, false);
        Object.Destroy(row.gameObject);

        // 칸 크기가 바뀌면 다시 잰다
        RectTransform cell = (RectTransform)big.transform;
        Vector2 size = cell.sizeDelta;
        cell.sizeDelta = new Vector2(200f, size.y);
        yield return null;
        yield return null;
        log.Append($"칸 폭 {size.x:0} → 200: 넘침 {big.OverflowWidth:0.0}, 흐름 {big.IsScrolling}\n");
        Assert.IsTrue(big.IsScrolling, S + "칸이 줄면 흐른다");
        cell.sizeDelta = size;
        yield return null;
        yield return null;
        Assert.IsFalse(big.IsScrolling, S + "되돌리면 멈춘다");

        // 꺼졌다 켜지면 처음부터
        cell.sizeDelta = new Vector2(200f, size.y);
        yield return WaitUnscaled(1.8f);
        Assert.Greater(big.CurrentOffset, 0f, S + "줄인 칸에서 흐름");
        big.gameObject.SetActive(false);
        Assert.AreEqual(0f, big.CurrentOffset, S + "꺼지면 처음 상태");
        big.gameObject.SetActive(true);
        yield return null;
        Assert.AreEqual(0f, big.CurrentOffset, S + "켜지면 처음 상태부터");
        Debug.Log(log.ToString());
    }

    /// <summary>
    /// 옛 SongSelectPlay S2 + SongSelectLayout L2: 곡을 바꾸면 크로스페이드 뒤 앞 RawImage만, NORMAL Enter → 인게임,
    /// 곡 선택에 보인 최대 콤보 = 인게임 MaxPossibleCombo
    /// </summary>
    private IEnumerator CrossfadeMaxComboEnter()
    {
        const string S = "[2 크로스페이드 · Enter] ";
        // 전광판 단계가 긴 제목 곡을 골랐으므로 마지막 선택을 다시 맞추고 새로 들어간다
        SetLastOfficial();
        yield return LoadAndWait(GameConstants.Scenes.SongSelect);
        Canvas_SongSelect songSelect = Object.FindFirstObjectByType<Canvas_SongSelect>();
        UIBlurBackground blur = songSelect.BlurBackground;
        Assert.AreEqual(TestCharts.OfficialSongId, songSelect.ChosenSongId, S + "테스트 곡에서 시작");
        Assert.Greater(songSelect.SongItems.Count, 1, S + "곡이 2곡 이상 있어야 곡을 바꿀 수 있다");

        // 다른 곡으로 (↑↓ 중 갈 수 있는 쪽) → 크로스페이드
        int index = IndexOfItem(songSelect, TestCharts.OfficialSongId);
        Key away = index < songSelect.SongItems.Count - 1 ? Key.DownArrow : Key.UpArrow;
        Key back = away == Key.DownArrow ? Key.UpArrow : Key.DownArrow;
        int processed = blur.ProcessCount;
        yield return WaitSongItemSelected(songSelect, S);
        yield return Tap(away);
        Assert.AreNotEqual(TestCharts.OfficialSongId, songSelect.ChosenSongId, S + "곡이 바뀜");
        Assert.AreEqual(processed + 1, blur.ProcessCount, S + "곡을 바꿀 때 한 번 처리");
        Assert.IsTrue(blur.IsFading || blur.BackImage.enabled, S + "크로스페이드 시작");
        yield return WaitFadeEnd(blur, S);
        AssertFrontOnly(blur, S + "다른 곡");

        // 원래 곡으로 돌아와 → 로 NORMAL을 고르고 Enter (공식 채보는 Critical Velocity NORMAL만 쓴다)
        yield return Tap(back);
        Assert.AreEqual(TestCharts.OfficialSongId, songSelect.ChosenSongId, S + "원래 곡으로 돌아옴");
        for (int i = 0; i < GameConstants.Chart.Difficulties.Length && songSelect.ChosenChart.chartId != TestCharts.OfficialChartId; i++)
            yield return Tap(Key.RightArrow);
        Assert.AreEqual(TestCharts.OfficialChartId, songSelect.ChosenChart.chartId, S + "NORMAL을 고름");
        yield return WaitFadeEnd(blur, S);
        AssertFrontOnly(blur, S + "원래 곡");
        Debug.Log($"[SongSelectOfficialPlayTests] 곡 바꿀 때 블러 {blur.LastProcessMilliseconds:0.00}ms, 처리 {blur.ProcessCount}번, RenderTexture {blur.CreatedTextureCount}장");

        // 곡 선택에 보인 최대 콤보 (옛 L2)
        int shown = songSelect.ChosenChart.maxCombo;
        StringAssert.Contains($"/ {shown}", songSelect.ComboText, S + "곡 선택 MAX COMBO 칸 = 채보 최대 콤보");

        yield return Tap(Key.Enter);
        yield return WaitScene(GameConstants.Scenes.InGame);
        InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
        Assert.IsNotNull(scene, S + "인게임으로 넘어감");
        Assert.AreEqual(TestCharts.OfficialChartId, GameManager.PlayerData.LastSelection.official.chartId, S + "일반 플레이로 들어가면 공식 칸에 마지막 선택 저장");
        ScoreCalculator score = Get<ScoreCalculator>(scene, "score");
        Assert.AreEqual(score.MaxPossibleCombo, shown, S + "곡 선택 최대 콤보 = 인게임");
        Debug.Log($"[SongSelectOfficialPlayTests] 최대 콤보: 곡 선택 {shown} = 인게임 {score.MaxPossibleCombo} (노트 {score.TotalNotes} + 틱 {score.TotalTicks})");
    }

    // ───── 진입 · 데이터 ─────

    /// <summary>공식 탭 마지막 선택을 테스트 곡 NORMAL로 (메모리만, 파일은 PlayerDataGuard가 되돌린다)</summary>
    private static void SetLastOfficial()
    {
        LastSelectionSaveData last = GameManager.PlayerData.LastSelection;
        last.official.songId = TestCharts.OfficialSongId;
        last.official.chartId = TestCharts.OfficialChartId;
    }

    private static SongSelectEntryData OfficialEntry()
    {
        return new SongSelectEntryData { songId = TestCharts.OfficialSongId, chartType = ChartType.Official, chartId = TestCharts.OfficialChartId };
    }

    /// <summary>PlayerDataManager가 들고 있는 기록 목록 (메모리에서만 바꾸려고 꺼낸다)</summary>
    private static PlayerRecordBook RecordBook()
    {
        return Get<PlayerRecordBook>(GameManager.PlayerData, "book");
    }

    /// <summary>기록 목록과 찾기용 Dictionary에 기록 하나를 넣는다 (메모리만)</summary>
    private static void PutRecord(PlayerRecordBook book, ChartRecordData record, int index)
    {
        book.Records.Insert(index, record);
        Get<Dictionary<string, ChartRecordData>>(book, "byChartId")[record.chartId] = record;
    }

    private static Img_Rank NormalColumnRank(Canvas_SongSelect songSelect)
    {
        foreach (Btn_SongItem item in songSelect.SongItems)
        {
            if (item.Song.SongId != TestCharts.OfficialSongId) continue;
            foreach (Btn_SongItem.DifficultyColumn column in item.DifficultyColumns)
            {
                if (column.difficulty == GameConstants.Chart.DifficultyNormal) return column.rank;
            }
        }
        Assert.Fail("Critical Velocity NORMAL 칸이 없습니다");
        return null;
    }

    /// <summary>배치 확인용 나만의 채보 (긴 이름 · BPM 148.2 / 156). 끝나면 TearDown이 지운다</summary>
    private static void SaveLayoutChart()
    {
        ChartData chart = new ChartData
        {
            chartId = LayoutChartId, songId = TestCharts.OfficialSongId, type = ChartData.TypeCustom, level = 12,
            chartName = "긴 채보 이름이 전광판으로 흐르는지 확인하는 테스트 채보 이름 · 레벨과 마지막 수정은 그대로 보인다 · 끝",
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 148.2f }, new TimingPointData { beat = 16f, bpm = 156f } },
            notes = new List<NoteData> { new NoteData { beat = 8f, lane = 1, type = NoteData.TypeShort } }
        };
        Assert.IsTrue(ChartRepository.TrySave(chart, out string error), error);
    }

    /// <summary>키 안내 · 편집 버튼 확인용 나만의 채보 (이름 "삭제 테스트 1", 노트 하나). 끝나면 TearDown이 지운다</summary>
    private static void SaveEditChart()
    {
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            chartId = EditChartId,
            songId = TestCharts.OfficialSongId,
            type = ChartData.TypeCustom,
            chartName = "삭제 테스트 1",
            keyCount = GameConstants.Editor.LaneCount,
            level = 3,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData> { new NoteData { beat = 8f, lane = 1, type = NoteData.TypeShort } }
        };
        Assert.IsTrue(ChartRepository.TrySave(chart, out string error), error);
    }

    // ───── 효과음 ─────

    private void Mark()
    {
        move0 = sound.UiMovePlayCount;
        click0 = sound.UiClickPlayCount;
    }

    /// <param name="what">단계 이름이 붙은 설명</param>
    private void AssertSounds(int move, int click, string what)
    {
        Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
        Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
    }

    /// <summary>Canvas_SongSelect의 입력 액션 콜백을 빈 CallbackContext로 직접 부른다</summary>
    private static void CallKey(Canvas_SongSelect s, string method)
    {
        Call(s, method, default(InputAction.CallbackContext));
    }

    private static PointerEventData Pointer(EventSystem es) => new PointerEventData(es) { button = PointerEventData.InputButton.Left };

    /// <summary>마우스 누름 · 뗌 (Selectable.OnPointerDown이 포인터 이벤트로 선택한다)</summary>
    private static void PointerDown(EventSystem es, GameObject target)
    {
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerUpHandler);
    }

    // ───── 크로스페이드 ─────

    private static int IndexOfSong(string songId)
    {
        for (int i = 0; i < GameManager.Songs.Songs.Count; i++)
        {
            if (GameManager.Songs.Songs[i].SongId == songId) return i;
        }
        Assert.Fail($"곡이 없습니다: {songId}");
        return -1;
    }

    private static int IndexOfItem(Canvas_SongSelect songSelect, string songId)
    {
        for (int i = 0; i < songSelect.SongItems.Count; i++)
        {
            if (songSelect.SongItems[i].Song.SongId == songId) return i;
        }
        Assert.Fail($"곡 항목이 없습니다: {songId}");
        return -1;
    }

    /// <summary>방향키를 받을 수 있을 때까지 기다린다: 키보드 선택이 고른 곡 항목에 있고 막힌 입력(팝업·로딩)이 없음</summary>
    private static IEnumerator WaitSongItemSelected(Canvas_SongSelect songSelect, string step)
    {
        GameObject item = songSelect.SongItems[IndexOfItem(songSelect, songSelect.ChosenSongId)].gameObject;
        float deadline = TestSpeed.Deadline(5f);
        while (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != item || GameManager.UI.IsShortcutBlocked)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, step + "고른 곡 항목에 키보드 선택이 오지 않음");
            yield return null;
        }
        yield return null;
    }

    private static IEnumerator WaitFadeEnd(UIBlurBackground blur, string step)
    {
        float deadline = Time.realtimeSinceStartup + GameConstants.SongSelect.BackgroundFadeSeconds + TestSpeed.MinDeadlineSeconds;
        while (blur.IsFading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, step + "크로스페이드가 끝나지 않음");
            yield return null;
        }
        yield return null;
    }

    private static void AssertFrontOnly(UIBlurBackground blur, string label)
    {
        Assert.IsTrue(blur.FrontImage.enabled, $"{label}: 앞 RawImage 켜짐");
        Assert.AreEqual(1f, blur.FrontImage.color.a, 1e-4f, $"{label}: 앞 RawImage 불투명");
        Assert.IsFalse(blur.BackImage.enabled && blur.BackImage.color.a > 0f, $"{label}: 뒤 RawImage 안 보임");
    }

    // ───── 전광판 ─────

    /// <summary>unscaledTime으로 seconds초 기다린다 (전광판 Tick과 같은 시계)</summary>
    private static IEnumerator WaitUnscaled(float seconds)
    {
        float until = Time.unscaledTime + seconds;
        while (Time.unscaledTime < until) yield return null;
    }

    private static UIMarqueeText MarqueeOf(TMP_Text text)
    {
        UIMarqueeText marquee = text.GetComponentInParent<UIMarqueeText>(true);
        Assert.IsNotNull(marquee, text.name + "에 UIMarqueeText가 없습니다");
        Assert.AreSame(text, marquee.Text, text.name + ": 전광판 글자");
        Assert.AreEqual("TitleViewport", marquee.name, text.name + ": 전광판 칸 이름");
        return marquee;
    }

    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

    private static void MarqueeRow(StringBuilder log, UIMarqueeText m)
    {
        log.Append($"| {PathOf(m.transform).Replace("Managers_DontDestroy/UIManager/", "")} | {m.CellWidth:0.0} | {m.Text.text} | {m.TextWidth:0.0} | {m.IsScrolling} | {m.OverflowWidth:0.0} |\n");
    }

    /// <summary>글자를 넣고 두 프레임 뒤(레이아웃이 끝난 뒤) 상태를 확인한다 (옛 MarqueePlayTests.Check, 칸 폭 고정)</summary>
    private static IEnumerator CheckMarquee(StringBuilder log, UIMarqueeText m, string title, string step, bool expectScroll)
    {
        TextAlignmentOptions alignment = m.Text.alignment;
        float cell = m.CellWidth;
        m.SetText(title);
        yield return null;
        yield return null;
        MarqueeRow(log, m);
        Assert.AreEqual(m.TextWidth - m.CellWidth > 0.5f, m.IsScrolling, step + PathOf(m.transform) + ": 넘칠 때만 흐른다");
        Assert.AreEqual(expectScroll, m.IsScrolling, $"{step}{PathOf(m.transform)} '{title}'");
        Assert.AreEqual(alignment, m.Text.alignment, step + "정렬 그대로");
        Assert.AreEqual(0f, m.CurrentOffset, step + "처음 멈춤 중");
        if (cell > 0f) Assert.AreEqual(cell, m.CellWidth, 0.5f, step + "칸 폭 그대로");
        if (!m.IsScrolling) Assert.AreEqual(m.CellWidth, m.Text.rectTransform.rect.width, 0.5f, step + "넘치지 않으면 글자 칸 = 칸");
    }

    // ───── 배치 검사 (옛 SongSelectLayoutPlayTests) ─────

    private static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGBA(color);

    /// <summary>EASY → NORMAL → HARD로 ←→ 이동하며 강조 색이 모두 같은지 표로 남긴다. 끝나면 NORMAL로 되돌린다</summary>
    private static void CheckAccents(Canvas_SongSelect view, SongData song, StringBuilder log, string step)
    {
        UITheme theme = UITheme.Current;
        Btn_SongItem item = null;
        foreach (Btn_SongItem candidate in view.SongItems) if (candidate.IsChosen) item = candidate;
        List<ChartData> charts = new List<ChartData>(ChartRepository.GetCharts(song.SongId, ChartType.Official));
        if (!charts.Exists(c => c.difficulty == GameConstants.Chart.DifficultyHard))
            charts.Add(new ChartData { chartId = "memory_hard", songId = song.SongId, type = ChartData.TypeOfficial, difficulty = GameConstants.Chart.DifficultyHard, level = 11 });
        item.SetDifficulties(charts, null);
        foreach (Btn_Difficulty button in view.DifficultyButtons)
            if (button.Chart == null) button.SetChart(charts.Find(c => c.difficulty == button.Difficulty), null);

        Call(view, "MoveChart", -1);
        log.Append("| 난이도 | 탭 (위 줄 · 레벨 · 칠) | 패널 칠 | 줄 막대 | 줄 바탕 | 숫자 · 밑줄 |\n|---|---|---|---|---|---|\n");
        Color[] expected = { theme.difficultyEasy, theme.difficultyNormal, theme.difficultyHard };
        for (int i = 0; i < expected.Length; i++)
        {
            if (i > 0) Call(view, "MoveChart", 1);
            Btn_Difficulty tab = view.DifficultyButtons[i];
            Assert.IsTrue(tab.IsChosen, step + tab.Difficulty);
            Btn_SongItem.DifficultyColumn column = null;
            foreach (Btn_SongItem.DifficultyColumn c in item.DifficultyColumns)
            {
                Assert.AreEqual(c.difficulty == tab.Difficulty, c.underline.gameObject.activeSelf, $"{step}{tab.Difficulty}: 고른 난이도만 밑줄");
                if (c.difficulty == tab.Difficulty) column = c;
            }
            log.Append($"| {tab.Difficulty} | {Hex(tab.TopLineColor)} · {Hex(tab.LevelColor)} · {Hex(tab.TintColor)} | {Hex(view.RecordTintColor)} | {Hex(item.SelectBar.color)} | {Hex(item.RowTint.color)} | {Hex(column.levelText.color)} · {Hex(column.underline.color)} |\n");
            foreach (Color color in new[] { tab.TopLineColor, tab.LevelColor, item.SelectBar.color, column.levelText.color, column.underline.color })
                Assert.AreEqual(Hex(expected[i]), Hex(color), step + tab.Difficulty);
            foreach (Color color in new[] { tab.TintColor, view.RecordTintColor, item.RowTint.color })
                Assert.AreEqual(Hex(UITheme.WithAlpha(expected[i], 0.16f)), Hex(color), step + tab.Difficulty + " 16%");
        }
        Call(view, "MoveChart", -1);
        Assert.IsTrue(view.DifficultyButtons[1].IsChosen, step + "NORMAL로 되돌림");
    }

    /// <summary>Canvas 안 · 글자 넘침 · 세로 가운데를 모두 검사하고 표로 남긴다 (state에 단계 이름이 붙어 있다)</summary>
    private static void CheckAll(Canvas_SongSelect view, string state, StringBuilder log)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform canvas = (RectTransform)view.transform;
        int rects = 0;
        int texts = 0;
        foreach (RectTransform rect in view.GetComponentsInChildren<RectTransform>(false))
        {
            if (IsExcluded(rect)) continue;
            rects++;
            Rect r = InCanvas(rect);
            Assert.IsTrue(r.xMin >= -0.5f && r.yMin >= -0.5f && r.xMax <= canvas.rect.width + 0.5f && r.yMax <= canvas.rect.height + 0.5f, $"{state} {rect.name}: Canvas 밖 {r}");

            TMP_Text text = rect.GetComponent<TMP_Text>();
            if (text == null || rect.parent.GetComponent<UIMarqueeText>() != null) continue;
            texts++;
            Assert.IsFalse(text.isTextOverflowing, $"{state} {rect.name} '{text.text}': 넘침");
            Assert.LessOrEqual(text.GetPreferredValues(text.text).x, rect.rect.width + 0.6f, $"{state} {rect.name} '{text.text}': 폭 넘침");
        }
        log.Append($"[{state}] RectTransform {rects}개 모두 Canvas 안, 글자 {texts}개 넘침 없음\n");

        // 탭 · 채보 머리 안 요소끼리 세로 가운데
        foreach (RectTransform area in view.GetComponentsInChildren<RectTransform>(false))
        {
            if (area.name != "TabArea") continue;
            float center = Center(area).y;
            foreach (RectTransform child in area)
            {
                if (!child.gameObject.activeSelf || child.name == "TitleViewport") continue;
                Assert.AreEqual(0.5f, child.pivot.y, $"{state} {child.name} pivot.y");
                Assert.AreEqual(0f, child.anchoredPosition.y, 0.001f, $"{state} {child.name} anchoredPosition.y");
                float y = InkCenterY(child);
                log.Append($"  {area.parent.name} {child.name}: y {y:0.00} (줄 가운데 {center:0.00})\n");
                Assert.AreEqual(center, y, Tolerance, $"{state} {area.parent.name}/{child.name}: 세로 가운데");
            }
        }

        if (!view.IsRecordPanelShown) return;
        RectTransform panel = Find(view, "RecordPanel");
        RectTransform score = FindIn(panel, "Txt_BestScore");
        RectTransform rank = view.RecordRank.HasRank ? (RectTransform)view.RecordRank.transform : (RectTransform)view.RecordRank.EmptyMark.transform;
        float scoreY = InkCenterY(score);
        float rankY = Center(rank).y;
        float bestTop = InCanvas(FindIn(panel, "Txt_BestScoreLabel")).yMin;
        float rankTop = InCanvas(FindIn(panel, "Txt_RankLabel")).yMin;
        float bestInk = InkCenterY(FindIn(panel, "Txt_BestScoreLabel"));
        float rankInk = InkCenterY(FindIn(panel, "Txt_RankLabel"));
        log.Append($"  패널 값 줄: 점수 y {scoreY:0.00}, 랭크 y {rankY:0.00} / 라벨 줄: BEST SCORE 위끝 {bestTop:0.00} 잉크 {bestInk:0.00}, RANK 위끝 {rankTop:0.00} 잉크 {rankInk:0.00}\n");
        Assert.AreEqual(scoreY, rankY, Tolerance, $"{state}: 점수와 랭크 세로 가운데");
        Assert.AreEqual(bestTop, rankTop, 0.01f, $"{state}: 라벨 위끝");
        Assert.AreEqual(bestInk, rankInk, Tolerance, $"{state}: 라벨 잉크 가운데");

        // 배속 줄 세 요소
        RectTransform speed = Find(view, "SpeedRow");
        float rowY = Center(speed).y;
        foreach (string name in new[] { "SpeedLabels", "Txt_Speed", "SpeedKeys" })
        {
            float y = InkCenterY(FindIn(speed, name));
            log.Append($"  배속 줄 {name}: y {y:0.00} (줄 가운데 {rowY:0.00})\n");
            Assert.AreEqual(rowY, y, Tolerance, $"{state} 배속 줄 {name}");
        }
    }

    /// <summary>배경(화면보다 큼) · 스크롤 안 · 전광판 글자 · 팝업 · 잘라 쓰는 바탕은 Canvas 안 검사에서 뺀다</summary>
    private static bool IsExcluded(RectTransform rect)
    {
        if (rect.GetComponentInParent<MenuBackground>() != null || rect.GetComponentInParent<Popup_NewChart>() != null) return true;
        for (Transform t = rect; t != null; t = t.parent)
            if (t.name == "Content" || t.name == "Viewport") return true;
        return rect.parent != null && rect.parent.GetComponent<UIMarqueeText>() != null;
    }

    /// <summary>왼쪽 카드 자리: 위쪽 오브젝트의 위끝 ~ 아래쪽 오브젝트의 아래끝 (왼쪽 위 원점, y는 아래로)</summary>
    private static Rect CardRect(Canvas_SongSelect view, string top, string bottom)
    {
        Canvas.ForceUpdateCanvases();
        Rect a = InCanvas(Find(view, top));
        Rect b = InCanvas(Find(view, bottom));
        Assert.AreEqual(a.xMin, b.xMin, 0.1f, $"{top} · {bottom} 왼쪽 끝");
        Assert.AreEqual(a.width, b.width, 0.1f, $"{top} · {bottom} 폭");
        return Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, b.yMax);
    }

    /// <summary>RATE · MAX COMBO · 랭크 칸 · 구분선 x</summary>
    private static Dictionary<string, float> ValueXs(Canvas_SongSelect view)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform panel = Find(view, "RecordPanel");
        Dictionary<string, float> xs = new Dictionary<string, float>();
        foreach (string name in new[] { "Txt_RateLabel", "Txt_ComboLabel", "Img_RankDivider", "Txt_RankLabel", "RankCell" }) xs[name] = InCanvas(FindIn(panel, name)).xMin;
        foreach (string name in new[] { "Txt_Rate", "Txt_Combo" }) xs[name + " 오른쪽 끝"] = InCanvas(FindIn(panel, name)).xMax;
        xs["랭크/빈칸 가운데"] = Center(view.RecordRank.HasRank ? (RectTransform)view.RecordRank.transform : (RectTransform)view.RecordRank.EmptyMark.transform).x;
        return xs;
    }

    /// <summary>화면 좌표 (루트 Canvas 기준, 왼쪽 위 원점, y는 아래로) 사각형</summary>
    private static Rect InCanvas(RectTransform rect)
    {
        RectTransform canvas = (RectTransform)rect.GetComponentInParent<Canvas>().rootCanvas.transform;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = ToTopLeft(canvas, corners[1]);
        Vector2 max = ToTopLeft(canvas, corners[3]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static Vector2 ToTopLeft(RectTransform canvas, Vector3 world)
    {
        Vector3 local = canvas.InverseTransformPoint(world);
        return new Vector2(local.x - canvas.rect.xMin, canvas.rect.yMax - local.y);
    }

    private static Vector2 Center(RectTransform rect) => InCanvas(rect).center;

    /// <summary>눈에 보이는 잉크의 가운데 y: 글자는 글자 bounds, 글자 묶음은 자식 글자를 합친 것, 나머지는 사각형</summary>
    private static float InkCenterY(RectTransform rect)
    {
        RectTransform canvas = (RectTransform)rect.GetComponentInParent<Canvas>().rootCanvas.transform;
        TMP_Text[] texts = rect.GetComponents<Component>().Length > 0 && (rect.GetComponent<TMP_Text>() != null || rect.name == "NameGroup" || rect.name == "SpeedLabels")
            ? rect.GetComponentsInChildren<TMP_Text>(false)
            : new TMP_Text[0];
        if (texts.Length == 0) return Center(rect).y;

        float min = float.MaxValue;
        float max = float.MinValue;
        foreach (TMP_Text text in texts)
        {
            text.ForceMeshUpdate();
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                TMP_CharacterInfo c = text.textInfo.characterInfo[i];
                if (!c.isVisible) continue;
                // SDF 여백을 뺀 실제 글자 모양 (글리프 높이)
                float scale = c.scale * c.textElement.scale * c.textElement.glyph.scale;
                float top = c.baseLine + c.textElement.glyph.metrics.horizontalBearingY * scale;
                float bottom = top - c.textElement.glyph.metrics.height * scale;
                min = Mathf.Min(min, ToTopLeft(canvas, text.rectTransform.TransformPoint(0f, top, 0f)).y);
                max = Mathf.Max(max, ToTopLeft(canvas, text.rectTransform.TransformPoint(0f, bottom, 0f)).y);
            }
        }
        return (min + max) * 0.5f;
    }

    private static RectTransform Find(Canvas_SongSelect view, string name) => FindIn((RectTransform)view.transform, name);

    private static RectTransform FindIn(RectTransform root, string name)
    {
        foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
            if (rect.name == name) return rect;
        Assert.Fail($"{name}이(가) 없습니다");
        return null;
    }

    // ───── 키 안내 · 버튼 배치 (옛 SongSelectDeletePlayTests D2) ─────

    /// <summary>키 안내 줄 한 상태: 문구 · ←→ 시작 x · 줄 끝 x를 표에 적고 ←→ 시작 x를 돌려준다</summary>
    private static float GuideRow(Canvas_SongSelect view, string state, StringBuilder log, out float end)
    {
        Canvas.ForceUpdateCanvases();
        KeyGuideBar bar = view.KeyGuide;
        float leftRight = InView(view, bar.GetVisibleItem(4)).xMin;
        end = InView(view, (RectTransform)bar.transform).xMax;
        log.Append($"| {state} | {string.Join(" · ", bar.Describe())} | {leftRight:0.0} | {end:0.0} |\n");
        return leftRight;
    }

    private static Rect ButtonRow(Canvas_SongSelect view, RectTransform rect, StringBuilder log, string step)
    {
        Rect r = InView(view, rect);
        RectTransform canvas = (RectTransform)view.transform;
        bool inside = r.xMin >= -0.5f && r.yMin >= -0.5f && r.xMax <= canvas.rect.width + 0.5f && r.yMax <= canvas.rect.height + 0.5f;
        log.Append($"| {rect.name} | {r.xMin:0.0} ~ {r.xMax:0.0} | {r.yMin:0.0} ~ {r.yMax:0.0} | {inside} |\n");
        Assert.IsTrue(inside, $"{step}{rect.name} Canvas 안");
        return r;
    }

    /// <summary>Canvas_SongSelect 기준 사각형 (왼쪽 위 0,0, y는 아래로)</summary>
    private static Rect InView(Canvas_SongSelect view, RectTransform rect)
    {
        RectTransform canvas = (RectTransform)view.transform;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = canvas.InverseTransformPoint(corners[0]);
        Vector2 max = canvas.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x - canvas.rect.xMin, canvas.rect.yMax - max.y, max.x - canvas.rect.xMin, canvas.rect.yMax - min.y);
    }

    private static int RowIndex(Canvas_SongSelect view, string chartId)
    {
        for (int i = 0; i < view.MyChartRows.Count; i++)
            if (view.MyChartRows[i].Chart.chartId == chartId) return i;
        Assert.Fail("채보 줄 없음: " + chartId);
        return -1;
    }
}
