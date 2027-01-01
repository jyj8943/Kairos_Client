/// <summary>
/// 테스트가 쓰는 곡·공식 채보 ID 한 곳 모음 (CLAUDE.md 작업 확인 규칙).
/// - 공식 채보로 테스트할 때는 Critical Velocity NORMAL만 쓴다
///   (Assets/Resources/Data/OfficialCharts/critical_velocity/NORMAL.json, 노트 420, Lv.7, BPM 150. 11/14 EASY Lv.3을 고쳐 NORMAL로 옮김).
/// - 공식 채보는 모두 5곡 15개다 (OfficialCharts): Critical Velocity EASY(Lv.2) · NORMAL(Lv.7) · HARD(Lv.12),
///   Send My Love Tonight EASY(Lv.1) · NORMAL(Lv.5) · HARD(Lv.7), Lux Aeterna EASY(Lv.3) · NORMAL(Lv.8) · HARD(Lv.14),
///   Stardust Voyage EASY(Lv.1) · NORMAL(Lv.4) · HARD(Lv.8), Trailblazer EASY(Lv.3) · NORMAL(Lv.7) · HARD(Lv.11).
/// - 공식 채보가 추가되거나 지워지면 OfficialCharts, 이 주석, CLAUDE.md 작업 확인 규칙 줄을 같이 고친다.
///   TestChartsTests.OfficialChartList_MatchesResources가 실제 공식 채보 목록과 OfficialCharts를 비교해 먼저 실패해 알려 준다.
/// - 특정 노트 구성(숏노트만, BPM 여러 구간 등)이 필요하면 공식 채보를 고치지 말고 테스트 안에서 채보를 만든다.
/// </summary>
public static class TestCharts
{
    /// <summary>테스트용 곡 (Critical Velocity). 나만의 채보·테스트 플레이 채보도 이 곡에 만든다</summary>
    public const string OfficialSongId = "critical_velocity";

    /// <summary>테스트용 공식 채보 (Critical Velocity NORMAL)</summary>
    public const string OfficialChartId = "critical_velocity_normal";

    /// <summary>
    /// 지금 있는 공식 채보 전체 ("songId/난이도", Resources/Data/OfficialCharts/{songId}/{난이도}.json). 테스트에는 쓰지 않고 목록 확인에만 쓴다
    /// </summary>
    public static readonly string[] OfficialCharts =
    {
        "critical_velocity/EASY",
        "critical_velocity/NORMAL",
        "critical_velocity/HARD",
        "send_my_love_tonight/EASY",
        "send_my_love_tonight/NORMAL",
        "send_my_love_tonight/HARD",
        "lux_aeterna/EASY",
        "lux_aeterna/NORMAL",
        "lux_aeterna/HARD",
        "stardust_voyage/EASY",
        "stardust_voyage/NORMAL",
        "stardust_voyage/HARD",
        "trailblazer/EASY",
        "trailblazer/NORMAL",
        "trailblazer/HARD"
    };
}
