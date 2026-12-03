using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 불러온 PlayerData의 값 정리 규칙 (순수 함수, 테스트에서 바로 쓴다).
/// - 음량 0~100, 오프셋 -200~+200·5ms 단위, 해상도·창 모드는 GameConstants.Settings 목록에 없으면 기본값.
/// - 기록: chartId가 비어 있으면 버리고, 같은 chartId가 여러 개면 하나로 합친다 (항목별 최고값, playCount 합).
/// - enum 문자열(창 모드·채보 종류·랭크)은 모르는 값이면 기본값으로 바꾼다.
/// - 형식이 바뀌면(version) 여기서 변환한다. 지금은 version 1뿐이다.
/// </summary>
public static class PlayerDataRules
{
    /// <summary>지금 시각을 저장 형식(UTC ISO 8601)으로</summary>
    public static string FormatTime(DateTime utc)
    {
        return utc.ToUniversalTime().ToString(GameConstants.PlayerData.TimeFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 값을 정리한다 (null 묶음 채우기, 범위·목록 맞추기, 같은 chartId 기록 합치기). 넘긴 data를 고쳐서 돌려준다.
    /// </summary>
    /// <param name="log">바꾼 내용을 남길 목록 (null이면 남기지 않는다)</param>
    public static PlayerData Sanitize(PlayerData data, List<string> log = null)
    {
        if (data == null) data = new PlayerData();

        if (data.version != GameConstants.PlayerData.CurrentVersion)
        {
            // TODO: version 2부터는 여기서 이전 형식을 변환한다
            log?.Add($"형식 버전 {data.version} → {GameConstants.PlayerData.CurrentVersion}");
            data.version = GameConstants.PlayerData.CurrentVersion;
        }
        if (data.savedAt == null) data.savedAt = string.Empty;

        if (data.settings == null)
        {
            log?.Add("settings 없음 → 기본값");
            data.settings = new SettingsSaveData();
        }
        SanitizeSettings(data.settings, log);

        // lastSelection은 나중에 추가한 칸이라 예전 파일에는 없다. 없으면 기본값으로 채운다 (형식 버전은 그대로 1)
        if (data.lastSelection == null)
        {
            log?.Add("lastSelection 없음 → 기본값");
            data.lastSelection = new LastSelectionSaveData();
        }
        SanitizeLastSelection(data.lastSelection, log);

        // 기록 목록은 새로 만들지 않고 같은 List 안에서 정리한다 (이 목록을 들고 있는 PlayerRecordBook과 어긋나지 않게)
        List<ChartRecordData> merged = MergeRecords(data.records, log);
        if (data.records == null) data.records = merged;
        else
        {
            data.records.Clear();
            data.records.AddRange(merged);
        }
        return data;
    }

    /// <summary>설정 값만 정리한다 (음량·오프셋 범위, 해상도·창 모드 목록). 넘긴 s를 고친다</summary>
    public static void SanitizeSettings(SettingsSaveData s, List<string> log = null)
    {
        s.masterVolume = ClampVolume(s.masterVolume, "masterVolume", log);
        s.musicVolume = ClampVolume(s.musicVolume, "musicVolume", log);
        s.sfxVolume = ClampVolume(s.sfxVolume, "sfxVolume", log);

        int offset = SettingsManager.ClampOffset(s.offsetMs);
        if (offset != s.offsetMs) log?.Add($"offsetMs {s.offsetMs} → {offset}");
        s.offsetMs = offset;

        Vector2Int size = new Vector2Int(s.resolutionWidth, s.resolutionHeight);
        if (Array.IndexOf(GameConstants.Settings.Resolutions, size) < 0)
        {
            Vector2Int fallback = GameConstants.Settings.DefaultResolution;
            log?.Add($"해상도 {size.x}×{size.y} → {fallback.x}×{fallback.y}");
            s.resolutionWidth = fallback.x;
            s.resolutionHeight = fallback.y;
        }

        FullScreenMode mode = ParseWindowMode(s.windowMode);
        if (mode.ToString() != s.windowMode) log?.Add($"windowMode \"{s.windowMode}\" → {mode}");
        s.windowMode = mode.ToString();
    }

    /// <summary>
    /// 마지막 선택 값을 정리한다 (기획서 2-4 「마지막 선택」 11/18, 탭마다 한 칸). 넘긴 s를 고친다.
    /// - 배속: 1.0 ~ 8.0 범위·0.1 단위로 (ScrollSpeedRules)
    /// - 배경 밝기: 단계(0 · 25 · 50 · 75 · 100)에 없으면 가장 가까운 단계로 (BackgroundBrightnessRules)
    /// - 에디터 그리드 높이: 0.5 ~ 4.0으로 자르고 0.25 단위로, NaN · 0 이하는 기본 1.0 (SanitizeEditorGridHeight)
    /// - 에디터 박자 스냅: SnapOptions에 있으면 그대로, 없으면 기본 4 (SanitizeEditorSnapDivision)
    /// - 칸이 없으면(null) 빈 칸, ID가 null이면 빈 문자열
    /// - 채보만 있고 곡이 없는 칸은 비운다. 나만의 채보 칸의 "곡만 있음"은 그 곡의 + 줄이라 그대로 둔다 (공식 칸은 그 곡의 가장 낮은 난이도)
    /// 곡·채보가 실제로 있는지는 곡 선택에 들어올 때 ResolveTab으로 확인한다 (없으면 빈 값 → 그 탭의 첫 정지점).
    /// </summary>
    public static void SanitizeLastSelection(LastSelectionSaveData s, List<string> log = null)
    {
        float speed = SanitizeScrollMultiplier(s.scrollMultiplier);
        if (!speed.Equals(s.scrollMultiplier)) log?.Add($"lastSelection.scrollMultiplier {s.scrollMultiplier} → {speed}");
        s.scrollMultiplier = speed;

        int brightness = BackgroundBrightnessRules.Sanitize(s.backgroundBrightness);
        if (brightness != s.backgroundBrightness) log?.Add($"lastSelection.backgroundBrightness {s.backgroundBrightness} → {brightness}");
        s.backgroundBrightness = brightness;

        float testSpeed = SanitizeScrollMultiplier(s.editorTestPlayMultiplier);
        if (!testSpeed.Equals(s.editorTestPlayMultiplier)) log?.Add($"lastSelection.editorTestPlayMultiplier {s.editorTestPlayMultiplier} → {testSpeed}");
        s.editorTestPlayMultiplier = testSpeed;

        float gridHeight = SanitizeEditorGridHeight(s.editorGridHeight);
        if (!gridHeight.Equals(s.editorGridHeight)) log?.Add($"lastSelection.editorGridHeight {s.editorGridHeight} → {gridHeight}");
        s.editorGridHeight = gridHeight;

        int snap = SanitizeEditorSnapDivision(s.editorSnapDivision);
        if (snap != s.editorSnapDivision) log?.Add($"lastSelection.editorSnapDivision {s.editorSnapDivision} → {snap}");
        s.editorSnapDivision = snap;

        foreach (ChartType type in new[] { ChartType.Official, ChartType.Custom })
        {
            TabSelectionSaveData tab = s.Get(type);
            if (tab.songId == null) tab.songId = string.Empty;
            if (tab.chartId == null) tab.chartId = string.Empty;
            if (string.IsNullOrEmpty(tab.songId) && !string.IsNullOrEmpty(tab.chartId))
            {
                log?.Add($"lastSelection.{type} 채보만 있고 곡이 없음 (chartId \"{tab.chartId}\") → 비움");
                tab.chartId = string.Empty;
            }
        }
    }

    /// <summary>
    /// 예전 형식(곡·채보·탭 한 벌)을 chartType에 맞는 칸으로 옮긴다 (Custom → 나만의 채보 칸, 그 밖 → 공식 칸). 다른 칸은 빈 값.
    /// 새 칸이 하나라도 차 있으면(이미 새 형식) 옮기지 않는다.
    /// </summary>
    /// <returns>옮겼으면 true</returns>
    public static bool MigrateLegacyLastSelection(LastSelectionSaveData s, LegacyLastSelectionSaveData legacy, List<string> log = null)
    {
        if (s == null || legacy == null || string.IsNullOrEmpty(legacy.songId) || string.IsNullOrEmpty(legacy.chartId)) return false;
        if (!s.Get(ChartType.Official).IsEmpty || !s.Get(ChartType.Custom).IsEmpty) return false;

        ChartType type = TryParseName(legacy.chartType, out ChartType parsed) ? parsed : ChartType.Official;
        s.Get(type).songId = legacy.songId;
        s.Get(type).chartId = legacy.chartId;
        log?.Add($"lastSelection 예전 형식 → {type} 칸 (곡 {legacy.songId}, 채보 {legacy.chartId})");
        return true;
    }

    /// <summary>
    /// 탭 칸 하나를 바꾼다 (다른 칸은 그대로). 바뀌었으면 true — 호출하는 쪽은 true일 때만 파일에 저장한다.
    /// 곡 ID가 비어 있으면 바꾸지 않는다. 공식 칸은 채보 ID도 있어야 한다 (나만의 채보 칸은 비면 그 곡의 + 줄).
    /// </summary>
    public static bool TrySetTab(LastSelectionSaveData s, ChartType type, string songId, string chartId)
    {
        if (string.IsNullOrEmpty(songId)) return false;
        if (type == ChartType.Official && string.IsNullOrEmpty(chartId)) return false;

        chartId ??= string.Empty;
        TabSelectionSaveData tab = s.Get(type);
        if (tab.songId == songId && tab.chartId == chartId) return false;

        tab.songId = songId;
        tab.chartId = chartId;
        return true;
    }

    /// <summary>
    /// 나만의 채보를 지운 뒤 마지막 선택 나만의 채보 칸을 고친다 (순수 함수, 12/1 곡 선택 Del).
    /// 칸이 지운 채보를 가리키면 지운 뒤 곡 선택이 고른 줄로 바꾼다: 같은 곡의 replacementChartId(다음 · 이전 채보), 비었으면 그 곡의 + 줄(chartId 빈 문자열).
    /// 다른 채보를 가리키거나 비어 있으면 그대로. 공식 칸 · 배속은 건드리지 않는다.
    /// (칸을 그대로 두어도 다음 진입 때 ResolveTab이 없는 채보를 빈 칸 → 첫 정지점으로 처리하지만, 지운 자리 근처를 남기려고 바로 바꾼다)
    /// </summary>
    /// <returns>바뀌었으면 true (호출하는 쪽이 저장)</returns>
    public static bool ForgetDeletedChart(LastSelectionSaveData s, string songId, string deletedChartId, string replacementChartId)
    {
        if (s == null || string.IsNullOrEmpty(deletedChartId)) return false;
        TabSelectionSaveData custom = s.Get(ChartType.Custom);
        if (custom.chartId != deletedChartId) return false;
        return TrySetTab(s, ChartType.Custom, string.IsNullOrEmpty(songId) ? custom.songId : songId, replacementChartId ?? string.Empty);
    }

    /// <summary>
    /// 일반 플레이로 인게임에 들어갈 때: 플레이한 탭의 칸을 바꾼다 (공식 → 공식 칸, 나만의 채보 → 나만의 채보 칸). 곡·채보 ID가 비면 바꾸지 않는다.
    /// </summary>
    public static bool TrySetLastPlayed(LastSelectionSaveData s, string songId, string chartId, ChartType chartType)
    {
        if (string.IsNullOrEmpty(chartId)) return false;
        return TrySetTab(s, chartType, songId, chartId);
    }

    /// <summary>
    /// 곡 선택에 들어올 때 그 탭 칸의 곡·채보가 지금 있는지 확인해 쓸 값을 정한다 (순수 함수).
    /// 곡이 목록에 없거나 채보가 없으면(삭제된 나만의 채보 등) 빈 칸 → 곡 선택이 그 탭의 첫 정지점(공식은 첫 곡)으로 시작한다.
    /// 나만의 채보 칸의 "곡만 있음"(+ 줄)은 곡만 확인한다.
    /// </summary>
    /// <param name="songIds">곡 목록 순서대로의 곡 ID</param>
    /// <param name="chartExists">(songId, chartId, 탭) 채보가 있으면 true</param>
    public static TabSelectionSaveData ResolveTab(TabSelectionSaveData tab, ChartType type, IReadOnlyList<string> songIds, Func<string, string, ChartType, bool> chartExists)
    {
        TabSelectionSaveData empty = new TabSelectionSaveData();
        if (tab == null || songIds == null || string.IsNullOrEmpty(tab.songId)) return empty;

        bool songListed = false;
        foreach (string id in songIds)
        {
            if (id != tab.songId) continue;
            songListed = true;
            break;
        }
        if (!songListed) return empty;

        if (string.IsNullOrEmpty(tab.chartId))
            return new TabSelectionSaveData { songId = tab.songId, chartId = string.Empty };
        if (chartExists == null || !chartExists(tab.songId, tab.chartId, type)) return empty;
        return tab.Clone();
    }

    /// <summary>
    /// 공식 탭에서 처음 고를 곡·채보 (순수 함수): 공식 칸이 목록에 있으면 그것, 아니면 첫 곡의 가장 낮은 난이도 (chartId null).
    /// </summary>
    /// <returns>곡이 하나도 없으면 songId가 null</returns>
    public static StartSelection ResolveOfficialStart(LastSelectionSaveData s, IReadOnlyList<string> songIds, Func<string, string, ChartType, bool> chartExists)
    {
        string firstSongId = songIds != null && songIds.Count > 0 ? songIds[0] : null;
        TabSelectionSaveData tab = ResolveTab(s != null ? s.Get(ChartType.Official) : null, ChartType.Official, songIds, chartExists);
        if (tab.IsEmpty) return new StartSelection(firstSongId, null, ChartType.Official, false);
        return new StartSelection(tab.songId, string.IsNullOrEmpty(tab.chartId) ? null : tab.chartId, ChartType.Official, true);
    }

    /// <summary>배속을 범위(1.0 ~ 8.0)·0.1 단위로 맞춘다. NaN·무한대면 기본 배속</summary>
    public static float SanitizeScrollMultiplier(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return GameConstants.Play.DefaultScrollMultiplier;
        return ScrollSpeedRules.FromSteps(ScrollSpeedRules.ToSteps(value));
    }

    /// <summary>
    /// 마지막 배속을 value로 바꾼다 (정리한 값으로). 바뀌었으면 true — 호출하는 쪽은 true일 때만 파일에 저장한다.
    /// </summary>
    public static bool TrySetLastScrollMultiplier(LastSelectionSaveData s, float value)
    {
        float speed = SanitizeScrollMultiplier(value);
        if (ScrollSpeedRules.ToSteps(speed) == ScrollSpeedRules.ToSteps(s.scrollMultiplier)) return false;
        s.scrollMultiplier = speed;
        return true;
    }

    /// <summary>
    /// 마지막 에디터 테스트 플레이 배속을 value로 바꾼다 (인게임 배속과 같은 범위 · 0.1 단위로 정리). 바뀌었으면 true.
    /// 인게임 배속(scrollMultiplier)은 건드리지 않는다.
    /// </summary>
    public static bool TrySetEditorTestPlayMultiplier(LastSelectionSaveData s, float value)
    {
        float speed = SanitizeScrollMultiplier(value);
        if (ScrollSpeedRules.ToSteps(speed) == ScrollSpeedRules.ToSteps(s.editorTestPlayMultiplier)) return false;
        s.editorTestPlayMultiplier = speed;
        return true;
    }

    /// <summary>
    /// 에디터 그리드 높이 배율을 정리한다: NaN · 무한 · 0 이하는 기본값(1.0), 그 밖은 MinGridHeight ~ MaxGridHeight로 자른 뒤 GridHeightStep(0.25) 단위로 맞춘다.
    /// </summary>
    public static float SanitizeEditorGridHeight(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f) return GameConstants.Editor.DefaultGridHeight;
        float step = GameConstants.Editor.GridHeightStep;
        float clamped = Mathf.Clamp(value, GameConstants.Editor.MinGridHeight, GameConstants.Editor.MaxGridHeight);
        float snapped = Mathf.Round(clamped / step) * step;
        return Mathf.Clamp(snapped, GameConstants.Editor.MinGridHeight, GameConstants.Editor.MaxGridHeight);
    }

    /// <summary>
    /// 에디터 박자 스냅을 정리한다: GameConstants.Editor.SnapOptions 목록에 있는 n이면 그대로, 없으면 기본값(DefaultSnapDivision).
    /// </summary>
    public static int SanitizeEditorSnapDivision(int value)
    {
        foreach (GameConstants.Editor.SnapOption option in GameConstants.Editor.SnapOptions)
            if (option.Division == value) return value;
        return GameConstants.Editor.DefaultSnapDivision;
    }

    /// <summary>
    /// 마지막 에디터 그리드 높이 · 박자 스냅을 바꾼다 (정리한 값으로, 메모리 값만). 둘 중 하나라도 바뀌었으면 true.
    /// 파일 저장은 호출하는 쪽이 정한다 (에디터를 떠날 때 · 게임을 닫을 때 한 번).
    /// </summary>
    public static bool TrySetEditorGrid(LastSelectionSaveData s, float gridHeight, int snapDivision)
    {
        float height = SanitizeEditorGridHeight(gridHeight);
        int snap = SanitizeEditorSnapDivision(snapDivision);
        if (Mathf.Approximately(height, s.editorGridHeight) && snap == s.editorSnapDivision) return false;
        s.editorGridHeight = height;
        s.editorSnapDivision = snap;
        return true;
    }

    /// <summary>
    /// 에디터 그리드 높이 · 박자 스냅이 기준 값(에디터에 들어왔을 때 · 마지막으로 저장했을 때)과 다른지. 다르면 파일에 저장할 때다.
    /// </summary>
    public static bool IsEditorGridChanged(LastSelectionSaveData s, float baseGridHeight, int baseSnapDivision)
    {
        return !Mathf.Approximately(s.editorGridHeight, baseGridHeight) || s.editorSnapDivision != baseSnapDivision;
    }

    /// <summary>
    /// 에디터 「테스트 후 결과 보기」 값을 바꾼다 (bool이라 정리할 범위는 없다). 바뀌었으면 true — 호출하는 쪽은 true일 때만 저장한다.
    /// </summary>
    public static bool TrySetEditorShowTestResult(LastSelectionSaveData s, bool value)
    {
        if (s.editorShowTestResult == value) return false;
        s.editorShowTestResult = value;
        return true;
    }

    /// <summary>
    /// 마지막 배경 밝기를 value로 바꾼다 (단계로 정리한 값). 바뀌었으면 true — 호출하는 쪽은 true일 때만 파일에 저장한다.
    /// </summary>
    public static bool TrySetLastBackgroundBrightness(LastSelectionSaveData s, int value)
    {
        int brightness = BackgroundBrightnessRules.Sanitize(value);
        if (brightness == s.backgroundBrightness) return false;
        s.backgroundBrightness = brightness;
        return true;
    }

    /// <summary>
    /// 인게임에 들어갈 때·떠날 때 마지막 배속을 저장할지. 일반 플레이만 저장하고, 테스트 플레이·자동 플레이는 저장하지 않는다.
    /// </summary>
    public static bool ShouldSaveLastScrollMultiplier(bool isTestPlay, bool isAutoPlay)
    {
        return !isTestPlay && !isAutoPlay;
    }

    /// <summary>
    /// 인게임에서 1·2 키로 배속을 바꿀 때 에디터 테스트 플레이 배속(lastSelection.editorTestPlayMultiplier)에 바로 저장할지 (11/24).
    /// 테스트 플레이 · 자동 테스트(에디터에서 들어온 판)만 저장한다. 일반 플레이 배속은 따로 저장한다 (ShouldSaveLastScrollMultiplier).
    /// </summary>
    public static bool ShouldSaveEditorTestPlayMultiplier(bool isTestPlay)
    {
        return isTestPlay;
    }

    private static int ClampVolume(int value, string name, List<string> log)
    {
        int clamped = Mathf.Clamp(value, GameConstants.Settings.MinVolume, GameConstants.Settings.MaxVolume);
        if (clamped != value) log?.Add($"{name} {value} → {clamped}");
        return clamped;
    }

    /// <summary>창 모드 이름 → FullScreenMode. 모르는 값이거나 목록(WindowModes)에 없으면 기본값</summary>
    public static FullScreenMode ParseWindowMode(string name)
    {
        if (TryParseName(name, out FullScreenMode mode) && Array.IndexOf(GameConstants.Settings.WindowModes, mode) >= 0) return mode;
        return GameConstants.Settings.DefaultWindowMode;
    }

    /// <summary>채보 종류 이름 → ChartType. 모르는 값이면 Custom (공식 채보 목록은 게임에 들어 있어 chartId로 다시 알 수 있다)</summary>
    public static ChartType ParseChartType(string name)
    {
        return TryParseName(name, out ChartType type) ? type : ChartType.Custom;
    }

    /// <summary>랭크 이름 → PlayRank ("AP", "S" ~ "F"). 모르는 값이면 F</summary>
    public static PlayRank ParseRank(string name)
    {
        return TryParseName(name, out PlayRank rank) ? rank : PlayRank.F;
    }

    /// <summary>enum 이름만 받는다 (숫자 문자열 "2"는 순서가 바뀌면 뜻이 달라지므로 받지 않는다)</summary>
    private static bool TryParseName<T>(string name, out T value) where T : struct
    {
        value = default;
        if (string.IsNullOrEmpty(name) || !Enum.IsDefined(typeof(T), name)) return false;
        return Enum.TryParse(name, false, out value);
    }

    /// <summary>
    /// 기록 하나의 값을 정리한다: 점수 0~1,000,000, 정확도 0~100, 콤보·횟수 0 이상, enum 문자열 정리.
    /// AP 랭크가 생기기 전(11/18 이전) 기록은 ALL PERFECT로 1,000,000점을 냈어도 bestRank가 "S"다.
    /// ALL PERFECT 기록이 있고 최고 점수가 1,000,000이면 그 최고 점수는 AP 판의 것이므로 bestRank를 "AP"로 바꾼다.
    /// </summary>
    public static void SanitizeRecord(ChartRecordData r)
    {
        if (r.songId == null) r.songId = string.Empty;
        r.chartType = ParseChartType(r.chartType).ToString();
        r.bestScore = Mathf.Clamp(r.bestScore, 0, GameConstants.Play.MaxScore);
        PlayRank rank = ParseRank(r.bestRank);
        if (r.isAllPerfect && r.bestScore == GameConstants.Play.MaxScore) rank = PlayRank.AP;
        r.bestRank = rank.ToString();
        r.bestAccuracy = double.IsNaN(r.bestAccuracy) ? 0 : Math.Max(0, Math.Min(100, r.bestAccuracy));
        r.maxCombo = Math.Max(0, r.maxCombo);
        r.playCount = Math.Max(0, r.playCount);
        if (r.firstPlayedAt == null) r.firstPlayedAt = string.Empty;
        if (r.lastPlayedAt == null) r.lastPlayedAt = string.Empty;
    }

    /// <summary>
    /// chartId가 비어 있는 기록을 버리고 같은 chartId 기록을 하나로 합친다 (처음 나온 순서 유지).
    /// 합칠 때: 점수·정확도·콤보는 최고값, bestRank는 최고 점수를 낸 기록의 것, FC/AP는 하나라도 true면 true,
    /// playCount는 합, firstPlayedAt은 가장 이른 것, lastPlayedAt은 가장 늦은 것.
    /// </summary>
    public static List<ChartRecordData> MergeRecords(List<ChartRecordData> records, List<string> log = null)
    {
        List<ChartRecordData> merged = new List<ChartRecordData>();
        if (records == null) return merged;

        Dictionary<string, ChartRecordData> byId = new Dictionary<string, ChartRecordData>();
        foreach (ChartRecordData record in records)
        {
            if (record == null || string.IsNullOrEmpty(record.chartId))
            {
                log?.Add("chartId 없는 기록 버림");
                continue;
            }
            SanitizeRecord(record);

            if (!byId.TryGetValue(record.chartId, out ChartRecordData kept))
            {
                byId.Add(record.chartId, record);
                merged.Add(record);
                continue;
            }

            log?.Add($"같은 chartId 기록 합침: {record.chartId}");
            if (record.bestScore > kept.bestScore)
            {
                kept.bestScore = record.bestScore;
                kept.bestRank = record.bestRank;
            }
            kept.bestAccuracy = Math.Max(kept.bestAccuracy, record.bestAccuracy);
            kept.maxCombo = Math.Max(kept.maxCombo, record.maxCombo);
            kept.isFullCombo |= record.isFullCombo;
            kept.isAllPerfect |= record.isAllPerfect;
            kept.playCount += record.playCount;
            kept.firstPlayedAt = EarlierTime(kept.firstPlayedAt, record.firstPlayedAt);
            kept.lastPlayedAt = LaterTime(kept.lastPlayedAt, record.lastPlayedAt);
            if (string.IsNullOrEmpty(kept.songId)) kept.songId = record.songId;
        }
        return merged;
    }

    /// <summary>두 시각 중 이른 것 (빈 값은 무시). 같은 형식(ISO 8601 UTC)이라 문자열 비교로 순서가 맞다</summary>
    private static string EarlierTime(string a, string b)
    {
        if (string.IsNullOrEmpty(a)) return b ?? string.Empty;
        if (string.IsNullOrEmpty(b)) return a;
        return string.CompareOrdinal(a, b) <= 0 ? a : b;
    }

    /// <summary>두 시각 중 늦은 것 (빈 값은 무시)</summary>
    private static string LaterTime(string a, string b)
    {
        if (string.IsNullOrEmpty(a)) return b ?? string.Empty;
        if (string.IsNullOrEmpty(b)) return a;
        return string.CompareOrdinal(a, b) >= 0 ? a : b;
    }
}
