using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static PlayTestUtil;

/// <summary>
/// 노트 색 · 판정 이펙트 · 키 칸 (11/20, 기획서 3-4 「노트 · 판정 이펙트」) 실제 씬 확인. 테스트 안에서 만든 작은 채보 한 판, 곡 시간 약 8초 (2.0배 약 6~7초 예상).
/// NoteFx_CountInPlay_KeyPressColorsFxLongShapes: 0박부터 테스트 플레이(메트로놈 있음). 채보 = 숏노트 4개(2 · 2.5 · 3 · 3.5박, 라인 0~3) + 롱노트(5~7박, 라인 1)
///   + 롱노트 모양용 롱노트(10~13박 라인 2 누름, 15~17박 라인 3 안 누름).
/// - [1 실제 키 입력] 라인 키 A(입력 에셋 → InGameInput → GearView 실제 경로)를 누르면 키 칸 = 라인 색, 떼면 평소 색 (옛 InGameTone T3)
/// - [2 그리는 순서] 그리는 순서표 (옛 F1)
/// - [3 키 칸 K4] 마름모 · 키 이름 처음부터 보임, 키 이름 = 입력 바인딩, 누름 · 놓음 색 (옛 F1)
/// - [4 노트 색] 라인별 숏노트 색 · 빛 · 광택 크기 · 위치 (옛 F1)
/// - [5 판정 이펙트] PERFECT · GREAT · GOOD · MISS 숏노트: 이펙트 1 + 1 + 1 + 0, 판정별 색 C, 이펙트 y (옛 F1)
/// - [6 롱노트 이펙트] 2박 롱노트(머리 PERFECT, 끝에서 뗌): 몸통 · 머리 · 가운데 선, 틱 7 → 이펙트 9, 이펙트 풀 판 도중 생성 0 (옛 F1)
/// - [7 롱노트 모양] 상태별 (11/20 정정): 내려오는 중 · 누르는 동안 · 떼기 직전 · 시작 MISS (옛 F3. 옛 테스트는 라인 1 · 2, 여기는 F1과 겹치지 않게 라인 2 · 3)
/// </summary>
[PlayerDataGuard]
public class NoteFxPlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const double InjectLeadSeconds = 0.05;

    /// <summary>[7 롱노트 모양]의 누르는 롱노트 (라인 · 시작 박 · 끝 박)</summary>
    private const int HeldLane = 2;
    private const float HeldStart = 10f, HeldEnd = 13f;
    /// <summary>[7 롱노트 모양]의 시작 MISS 롱노트 (라인 · 시작 박 · 끝 박)</summary>
    private const int MissedLane = 3;
    private const float MissedStart = 15f, MissedEnd = 17f;

    private InGameScene scene;
    private readonly List<JudgeResult> results = new List<JudgeResult>();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        results.Clear();
        yield return new EnterPlayMode();
        PrepareInput();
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
            songId = Song,
            type = ChartData.TypeCustom,
            chartName = "노트 이펙트 확인",
            keyCount = GameConstants.Editor.LaneCount,
            level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData>(notes)
        };
    }

    private IEnumerator StartPlay(ChartData chart, float startBeat)
    {
        yield return WaitManagers();
        float deadline = TestSpeed.Deadline(20f);
        InGameEntryData entry = new InGameEntryData
        {
            songId = Song,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            scrollMultiplier = 1f,
            testPlay = new TestPlayData { songId = Song, chart = chart, startBeat = startBeat, autoPlay = false }
        };
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, entry));
        yield return WaitPlaying(deadline);
    }

    private IEnumerator WaitPlaying(float deadline)
    {
        scene = null;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            if (!GameManager.Scene.IsLoading)
            {
                scene = Object.FindFirstObjectByType<InGameScene>();
                if (scene != null && Get<bool>(scene, "isPlaying")) break;
            }
            yield return null;
        }
        scene.TestJudgeObserver = r => results.Add(r);
    }

    private static double SongTime => GameManager.Sound.SongTime;

    private static IEnumerator WaitSongTime(double time, float timeoutSeconds = 30f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSeconds;
        while (SongTime < time)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"곡 시간 {time:0.000}초 대기 시간 초과 (지금 {SongTime:0.000}초)");
            yield return null;
        }
    }

    private IEnumerator PressAt(int lane, double time)
    {
        yield return WaitSongTime(time - InjectLeadSeconds);
        scene.TestPress(lane, time);
    }

    private IEnumerator ReleaseAt(int lane, double time)
    {
        yield return WaitSongTime(time - InjectLeadSeconds);
        scene.TestRelease(lane, time);
    }

    private static void AssertColor(Color expected, Color actual, string message, float tolerance = 1.5f / 255f)
    {
        Assert.AreEqual(expected.r, actual.r, tolerance, message + " (r)");
        Assert.AreEqual(expected.g, actual.g, tolerance, message + " (g)");
        Assert.AreEqual(expected.b, actual.b, tolerance, message + " (b)");
        Assert.AreEqual(expected.a, actual.a, tolerance, message + " (a)");
    }

    private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

    /// <summary>0박 시작 한 판: 실제 키 입력 키 칸 색 · 정렬 · 노트 색 · 키 칸(K4) · 판정 이펙트 · 롱노트 틱 이펙트 · 풀 · 롱노트 모양 상태별</summary>
    [UnityTest]
    public IEnumerator NoteFx_CountInPlay_KeyPressColorsFxLongShapes()
    {
        yield return StartPlay(Chart(
            Short(2f, 0), Short(2.5f, 1), Short(3f, 2), Short(3.5f, 3),
            Long(5f, 7f, 1),
            Long(HeldStart, HeldEnd, HeldLane), Long(MissedStart, MissedEnd, MissedLane)), 0f);
        UITheme theme = UITheme.Current;
        GearView gear = scene.Gear;
        HitFxPool pool = scene.HitFx;
        Assert.IsNotNull(pool, "HitFx 풀 연결");
        NoteJudge judge = Get<NoteJudge>(scene, "judge");
        TimingMap timing = Get<TimingMap>(scene, "timing");
        NoteLayer layer = Get<NoteLayer>(scene, "noteLayer");
        Assert.IsTrue(scene.UsesCountIn, "0박 시작은 메트로놈");

        // ── [1 실제 키 입력] (옛 T3): 첫 노트(2박) 전 메트로놈 중이라 빈 타격 (판정 없음) ──
        string S = "[1 실제 키 입력] ";
        Color normal = theme.keyCell;
        Assert.AreEqual(normal, gear.GetKeyCellColor(0), S + "누르기 전 평소 색");
        Press(Key.A);
        yield return null;
        Assert.IsTrue(gear.IsKeyCellPressed(0), S + "A → 라인 0 눌림 (InputSystem 가상 키보드: 설정이 바뀐 뒤 무더기로 깨지면 스크립트 리로드 뒤 다시 돌린다)");
        Assert.AreEqual(theme.NoteColor(0), gear.GetKeyCellColor(0), S + "누를 때 키 칸 = 라인 색");
        Color pressed = gear.GetKeyCellColor(0);
        ReleaseAll();
        yield return null;
        Assert.IsFalse(gear.IsKeyCellPressed(0), S + "떼면 눌림 풀림");
        Assert.AreEqual(normal, gear.GetKeyCellColor(0), S + "떼면 평소 색");
        Debug.Log($"[NoteFxPlayTest] T3: 평소 #{ColorUtility.ToHtmlStringRGBA(normal)} → 누름 #{ColorUtility.ToHtmlStringRGBA(pressed)} → 뗌 #{ColorUtility.ToHtmlStringRGBA(gear.GetKeyCellColor(0))}");

        int created = pool.CreatedCount;
        int childCount = pool.GetComponentsInChildren<Transform>(true).Length;
        Assert.AreEqual(GameConstants.Editor.LaneCount * GameConstants.Play.HitFxPoolPerLane, created, "라인마다 6개 미리 만듦");
        StringBuilder log = new StringBuilder();

        // ── [2 그리는 순서] ──
        S = "[2 그리는 순서] ";
        Dictionary<string, int> orders = new Dictionary<string, int>();
        foreach (Renderer r in gear.GetComponentsInChildren<Renderer>(true))
        {
            string key = r.name;
            if (r.GetComponentInParent<HitFx>(true) != null) key = "HitFx";
            else if (r.GetComponentInParent<NoteView>(true) != null) key = "Note/" + r.name;
            else if (r.GetComponentInParent<LongNoteView>(true) != null) key = "LongNote/" + r.name;
            if (r.GetComponentInParent<HitFx>(true) != null)
            {
                UnityEngine.Rendering.SortingGroup group = r.GetComponentInParent<UnityEngine.Rendering.SortingGroup>(true);
                orders["HitFx(SortingGroup)"] = group.sortingOrder;
                continue;
            }
            key = System.Text.RegularExpressions.Regex.Replace(key, "_[0-9]+$", "_n");
            if (key == "Label") key = "KeyLabel";
            if (!orders.ContainsKey(key)) orders[key] = r.sortingOrder;
            else Assert.AreEqual(orders[key], r.sortingOrder, S + key + " 같은 종류는 같은 순서");
        }
        Assert.AreEqual(GameConstants.InGameSort.JudgeLine, orders["JudgeLine"], S + "판정선 3");
        // 판정선 양옆 마름모 · 펄스 링 (12/5): 판정선 < 마름모 < 펄스 링 < 노트 빛 (판정선에 가리지 않고, 노트에는 가린다)
        for (int side = 0; side < 2; side++)
        {
            Assert.AreEqual(GameConstants.InGameSort.JudgeDiamond, gear.GetJudgeDiamond(side).sortingOrder, $"{S}판정선 마름모 {side}");
            Assert.AreEqual(GameConstants.InGameSort.JudgeDiamondPulseRing, gear.GetJudgeDiamondRing(side).sortingOrder, $"{S}펄스 링 {side}");
        }
        Assert.Less(orders["JudgeLine"], gear.GetJudgeDiamond(0).sortingOrder, S + "판정선 < 마름모");
        Assert.Less(gear.GetJudgeDiamond(0).sortingOrder, gear.GetJudgeDiamondRing(0).sortingOrder, S + "마름모 < 펄스 링");
        Assert.Less(gear.GetJudgeDiamondRing(0).sortingOrder, orders["Note/Glow"], S + "펄스 링 < 노트 빛");
        Assert.Less(gear.GetJudgeDiamondRing(0).sortingOrder, orders["LongNote/Body"], S + "펄스 링 < 롱노트 몸통");
        Assert.AreEqual(GameConstants.InGameSort.NoteGlow, orders["Note/Glow"], S + "Note/Glow");
        Assert.AreEqual(GameConstants.InGameSort.Note, orders["Note/Note"], S + "Note/Note");
        Assert.AreEqual(GameConstants.InGameSort.NoteShine, orders["Note/Shine"], S + "Note/Shine");
        Assert.AreEqual(GameConstants.InGameSort.LongNoteBody, orders["LongNote/Body"], S + "LongNote/Body");
        Assert.AreEqual(GameConstants.InGameSort.LongNoteCenterLine, orders["LongNote/CenterLine"], S + "LongNote/CenterLine");
        Assert.AreEqual(GameConstants.InGameSort.Note, orders["LongNote/Head"], S + "LongNote/Head");
        Assert.IsFalse(orders.ContainsKey("LongNote/Tail"), S + "꼬리 오브젝트 없음 (11/20 정정)");
        Assert.Less(orders["JudgeLine"], orders["LongNote/Body"], S + "판정선 < 몸통");
        Assert.Less(orders["LongNote/CenterLine"], orders["LongNote/Head"], S + "가운데 선 < 머리");
        Assert.AreEqual(GameConstants.InGameSort.HitFx, orders["HitFx(SortingGroup)"], S + "HitFx");
        Assert.AreEqual(GameConstants.InGameSort.KeyPlate, orders["KeyPlate"], S + "KeyPlate");
        Assert.AreEqual(GameConstants.InGameSort.KeyPlateDivider, orders["KeyPlateDivider_n"], S + "KeyPlateDivider");
        Assert.AreEqual(GameConstants.InGameSort.KeyCell, orders["KeyCell_n"], S + "KeyCell");
        Assert.AreEqual(GameConstants.InGameSort.KeySlotShine, orders["Shine"], S + "Shine");
        Assert.AreEqual(GameConstants.InGameSort.KeyCellFrame, orders["Frame"], S + "Frame");
        Assert.AreEqual(GameConstants.InGameSort.KeyDiamond, orders["KeyDiamondLine_n"], S + "KeyDiamondLine");
        Assert.AreEqual(GameConstants.InGameSort.KeyDiamond, orders["KeyDiamond_n"], S + "KeyDiamond");
        Assert.AreEqual(GameConstants.InGameSort.KeyDiamond, orders["LabelPlate"], S + "글자판은 마름모와 같은 순서 (겹치지 않음)");
        Assert.AreEqual(GameConstants.InGameSort.KeyLabel, orders["KeyLabel"], S + "KeyLabel");
        Assert.Greater(orders["HitFx(SortingGroup)"], orders["Note/Shine"], S + "이펙트는 노트 위");
        Assert.Less(orders["HitFx(SortingGroup)"], orders["KeyPlate"], S + "이펙트는 키 칸 받침 아래");
        foreach (KeyValuePair<string, int> pair in orders) log.Append(pair.Key).Append('=').Append(pair.Value).Append(", ");
        Debug.Log("[NoteFxPlayTest] 정렬 순서: " + log);
        log.Clear();

        // ── [3 키 칸 K4] (12/3): 마름모는 처음부터 보이고 키 이름도 늘 보인다 (시작 키 글자 안내 없음) ──
        S = "[3 키 칸 K4] ";
        float px = gear.UnitsPerReferencePx;
        string[] bindingLabels = Get<InGameInput>(scene, "input").GetLaneKeyLabels();
        StringBuilder keyLog = new StringBuilder();
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
        {
            SpriteRenderer line = gear.GetKeyDiamondLine(lane);
            SpriteRenderer dot = gear.GetKeyDiamond(lane);
            TMPro.TMP_Text label = gear.GetKeyLabel(lane);
            Assert.AreEqual("Key_DiamondLine", line.sprite.name, S + lane + " 마름모 테두리 이미지");
            Assert.AreEqual("Key_Diamond", dot.sprite.name, S + lane + " 가운데 점 이미지");
            AssertColor(theme.NoteColor(lane), line.color, S + lane + " 마름모 테두리 라인 색");
            AssertColor(theme.NoteColor(lane), dot.color, S + lane + " 가운데 점 라인 색");
            Assert.IsTrue(line.enabled && dot.enabled, S + lane + " 마름모는 판 시작부터 보인다");
            float lineHalf = line.bounds.extents.y / px * 32f / 38f; // 이미지 76px 중 반대각 32px
            Assert.AreEqual(16f, lineHalf, 0.2f, S + lane + " 반대각 16px");
            Assert.AreEqual(6f, dot.bounds.extents.y / px * 32f / 38f, 0.2f, S + lane + " 가운데 점 반대각 6px");
            float centerYPx = (gear.ScreenTopY - (line.bounds.center.y - gear.transform.position.y)) / px;
            Assert.AreEqual(GameConstants.Play.KeyDiamondCenterYPx, centerYPx, 0.5f, S + lane + " 마름모 y 1004");
            Assert.AreEqual(gear.GetLaneX(lane), line.bounds.center.x - gear.transform.position.x, 1e-3f, S + lane + " 라인 가운데");
            Assert.IsTrue(label.enabled, S + lane + " 키 이름 늘 보임");
            Assert.AreEqual(bindingLabels[lane], label.text, S + lane + " 키 이름 = 입력 바인딩");
            Assert.AreEqual(GearView.KeyLabelFontSize(px), label.fontSize, 1e-4f, S + lane + " 키 이름 18px");
            float labelYPx = (gear.ScreenTopY - (label.transform.position.y - gear.transform.position.y)) / px;
            Assert.AreEqual(GameConstants.Play.KeyLabelCenterYPx, labelYPx, 0.5f, S + lane + " 키 이름 y 1048");
            AssertColor(theme.keyLabel, label.color, S + lane + " 평소 키 이름 흰색");

            gear.SetPressed(lane, true);
            Assert.IsFalse(line.enabled, S + "누르면 테두리를 끄고");
            AssertColor(Color.white, dot.color, S + lane + " 누름 흰색");
            Assert.AreEqual(16f, dot.bounds.extents.y / px * 32f / 38f, 0.2f, S + lane + " 누름 반대각 16px");
            AssertColor(theme.NoteColor(lane), gear.GetKeyCellColor(lane), S + lane + " 칸 = 라인 색");
            AssertColor(theme.NoteColor(lane), label.color, S + lane + " 누름 키 이름 라인 색");
            Assert.IsTrue(gear.GetKeySlotShine(lane).enabled, S + lane + " 누름 흰 그라데이션");
            AssertColor(Color.white, gear.GetKeyCellFrame(lane).color, S + lane + " 누름 테두리 흰색");
            AssertColor(GearView.LaneGlowColor(theme, lane), gear.GetLaneGlow(lane).color, S + lane + " 라인 빛 = 라인 색");
            keyLog.Append($"\n| {lane} {label.text} | 누름 | 칸 {Hex(gear.GetKeyCellColor(lane))} + 그라데이션 {gear.GetKeySlotShine(lane).enabled} | 테두리 {Hex(gear.GetKeyCellFrame(lane).color)} | 마름모 {Hex(dot.color)} 테두리선 {line.enabled} | 글자 {Hex(label.color)} | 빛 {Hex(gear.GetLaneGlow(lane).color)} |");
            gear.SetPressed(lane, false);
            Assert.IsTrue(line.enabled, S + lane + " 놓으면 테두리 다시 켬");
            AssertColor(theme.keyCell, gear.GetKeyCellColor(lane), S + lane + " 놓으면 칸 평소 색");
            Assert.IsFalse(gear.GetKeySlotShine(lane).enabled, S + lane + " 놓으면 그라데이션 끔");
            AssertColor(theme.keyLabel, label.color, S + lane + " 놓으면 키 이름 흰색");
            keyLog.Append($"\n| {lane} {label.text} | 놓음 | 칸 {Hex(gear.GetKeyCellColor(lane))} + 그라데이션 {gear.GetKeySlotShine(lane).enabled} | 테두리 {Hex(gear.GetKeyCellFrame(lane).color)} | 마름모 {Hex(dot.color)} 테두리선 {line.enabled} | 글자 {Hex(label.color)} | 빛 {Hex(gear.GetLaneGlow(lane).color)} |");
        }
        Debug.Log("[NoteFxPlayTest] F1 키 칸 누름 · 놓음 색" + keyLog);
        Debug.Log($"[NoteFxPlayTest] F1 키 칸: 키 이름 {string.Join(" ", bindingLabels)} (바인딩과 같음), 마름모 y {GameConstants.Play.KeyDiamondCenterYPx}, 키 이름 y {GameConstants.Play.KeyLabelCenterYPx}");

        // ── [4 노트 색] 노트 색 · 광택 (화면에 있는 숏노트 4개) ──
        S = "[4 노트 색] ";
        yield return WaitSongTime(timing.BeatToSeconds(1.2));
        int checkedShort = 0;
        foreach (NoteView view in layer.GetComponentsInChildren<NoteView>(false))
        {
            int lane = Mathf.RoundToInt(view.transform.localPosition.x / gear.LaneWidth + (GameConstants.Editor.LaneCount - 1) * 0.5f);
            AssertColor(theme.NoteColor(lane), view.BodyColor, S + "숏노트 라인 " + lane);
            AssertColor(theme.NoteGlowColor(lane), view.Glow.color, S + "빛 라인 " + lane);
            Assert.AreEqual(theme.noteGlowEnabled, view.Glow.enabled, S + "빛 켜짐 = UITheme.noteGlowEnabled, 라인 " + lane);
            AssertColor(theme.noteShine, view.Shine.color, S + "광택 흰색 75%");
            Vector2 noteSize = view.GetComponent<SpriteRenderer>().size;
            Assert.AreEqual(noteSize.x - 6f * px, view.Shine.size.x, 1e-4f, S + "광택 폭");
            Assert.AreEqual(4f * px, view.Shine.size.y, 1e-4f, S + "광택 두께");
            float shineTopPx = (noteSize.y * 0.5f - (view.Shine.transform.localPosition.y + view.Shine.size.y * 0.5f)) / px;
            Assert.AreEqual(2f, shineTopPx, 0.01f, S + "광택 위 끝 = 노트 위 끝 − 2px");
            log.Append($"| 숏노트 | {lane} | {Hex(view.BodyColor)} | 광택 {view.Shine.size.x / px:0.0}×{view.Shine.size.y / px:0.0}px, 위에서 {shineTopPx:0.0}px | 빛 {(view.Glow.enabled ? Hex(view.Glow.color) : "꺼짐")} |\n");
            checkedShort++;
        }
        Assert.AreEqual(4, checkedShort, S + "숏노트 4개");

        // ── [5 판정 이펙트] PERFECT · GREAT · GOOD · MISS 숏노트 ──
        S = "[5 판정 이펙트] ";
        IReadOnlyList<PlayNote> notes = judge.Notes;
        yield return PressAt(0, notes[0].Time);
        HitFx perfectFx = pool.GetFx(0, 0);
        yield return PressAt(1, notes[1].Time + 0.06);
        yield return PressAt(2, notes[2].Time + 0.10);
        yield return WaitSongTime(notes[3].Time + 0.3);  // 라인 3은 안 눌러 MISS
        Assert.AreEqual(1, pool.PlayCountByJudge[(int)JudgeType.Perfect], S + "PERFECT 1");
        Assert.AreEqual(1, pool.PlayCountByJudge[(int)JudgeType.Great], S + "GREAT 1");
        Assert.AreEqual(1, pool.PlayCountByJudge[(int)JudgeType.Good], S + "GOOD 1");
        Assert.AreEqual(0, pool.PlayCountByJudge[(int)JudgeType.Miss], S + "MISS 0");
        Assert.AreEqual(0, pool.GetPlayCount(3), S + "MISS 라인 이펙트 없음");
        AssertColor(theme.hitFxPerfect, perfectFx.Color, S + "PERFECT C");
        AssertColor(theme.hitFxGreat, pool.GetFx(1, 0).Color, S + "GREAT C");
        AssertColor(theme.hitFxGood, pool.GetFx(2, 0).Color, S + "GOOD C");
        Assert.IsFalse(perfectFx.IsPlaying, S + "0.38초 뒤 꺼짐");
        float fxCenterPx = (gear.ScreenTopY - (perfectFx.transform.position.y - gear.transform.position.y)) / px;
        float judgeLinePxShort = (gear.ScreenTopY - gear.JudgeLineY) / px;
        Assert.AreEqual(judgeLinePxShort, fxCenterPx, 0.5f, S + "이펙트 y = 판정선 높이");

        // ── [6 롱노트 이펙트] 2박 롱노트: 머리 PERFECT, 끝에서 뗌 ──
        S = "[6 롱노트 이펙트] ";
        PlayNote longNote = notes[4];
        Assert.IsTrue(longNote.IsLong, S + "다섯째 노트는 롱노트");
        yield return WaitSongTime(longNote.Time - 0.3);
        LongNoteView longView = FindLong(layer, gear, 1);
        Assert.IsNotNull(longView, S + "롱노트가 화면에 있다");
        Color inner = theme.NoteColor(1);
        AssertColor(inner, longView.BodyColor, S + "몸통 라인 색");
        AssertColor(inner, longView.HeadColor, S + "머리 라인 색");
        AssertColor(theme.longNoteCenterLine, longView.CenterLine.color, S + "가운데 선 흰색 78%");
        Assert.AreEqual(2f * px, longView.CenterLine.size.x, 1e-4f, S + "가운데 선 폭 2px");
        Assert.AreEqual(longView.Body.size.y, longView.CenterLine.size.y, 1e-4f, S + "가운데 선 = 몸통 길이");
        Assert.AreEqual(76f * px, longView.Body.size.x, 1e-4f, S + "몸통 폭 76");
        Assert.AreEqual("Square", longView.Body.sprite.name, S + "몸통 = Square 평평한 띠");
        Assert.AreEqual(0.70f, longView.AlphaAt(0f), 1e-4f, S + "몸통 아래 70%");
        Assert.AreEqual(0.45f, longView.AlphaAt(1f), 1e-4f, S + "몸통 위 45%");
        log.Append($"| 롱노트 | 1 | 몸통 {Hex(longView.BodyColor)} 폭 {longView.Body.size.x / px:0}px (위 45% → 아래 70%) · 머리 {Hex(longView.HeadColor)} | 머리 광택 {longView.HeadShine.size.x / px:0.0}×{longView.HeadShine.size.y / px:0.0}px | 가운데 선 {Hex(longView.CenterLine.color)} 폭 {longView.CenterLine.size.x / px:0.0}px |\n");

        int before = pool.PlayCount;
        int tickResults = 0;
        System.Action<JudgeResult> countTicks = r => { if (r.Kind == JudgeKind.Tick) tickResults++; };
        scene.TestJudgeObserver += countTicks;
        yield return PressAt(1, longNote.Time);
        yield return ReleaseAt(1, longNote.EndTime);
        yield return null;
        scene.TestJudgeObserver -= countTicks;
        int longFx = pool.PlayCount - before;
        Assert.AreEqual(7, tickResults, S + "유지 틱 7");
        Assert.AreEqual(9, longFx, S + "롱노트 이펙트 = 틱 7 + 머리 + 꼬리");
        Assert.AreEqual(10, pool.PlayCountByJudge[(int)JudgeType.Perfect], S + "PERFECT 색 10 (숏노트 1 + 롱노트 9)");

        yield return WaitSongTime(longNote.EndTime + 0.5);
        Assert.AreEqual(created, pool.CreatedCount, S + "판 도중 생성 0");
        Assert.AreEqual(childCount, pool.GetComponentsInChildren<Transform>(true).Length, S + "자식 수 그대로");
        StringBuilder maxLog = new StringBuilder();
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
            maxLog.Append($"라인 {lane}: 터짐 {pool.GetPlayCount(lane)} · 최대 동시 {pool.GetMaxActive(lane)} / ");
        Assert.LessOrEqual(pool.GetMaxActive(1), GameConstants.Play.HitFxPoolPerLane, S + "라인 1 최대 동시 ≤ 풀 크기");
        Debug.Log($"[NoteFxPlayTest] F1 노트 색 표\n{log}");
        Debug.Log($"[NoteFxPlayTest] F1 이펙트: 합계 {pool.PlayCount} (P {pool.PlayCountByJudge[0]} · G {pool.PlayCountByJudge[1]} · Go {pool.PlayCountByJudge[2]} · M {pool.PlayCountByJudge[3]}), " +
                  $"롱노트 틱 {tickResults} → 이펙트 {longFx}, 풀 {created}개 (판 도중 생성 {pool.CreatedCount - created}), {maxLog}, " +
                  $"색 C: P {Hex(theme.hitFxPerfect)} G {Hex(theme.hitFxGreat)} Go {Hex(theme.hitFxGood)}");

        // ── [7 롱노트 모양] (옛 F3) ──
        yield return LongNoteShapes(gear, pool, layer, notes[5], notes[6], timing);
    }

    /// <summary>1080 기준 px로 바꾼 y (화면 위에서)</summary>
    private static float PxY(GearView gear, float worldY) => (gear.ScreenTopY - (worldY - gear.transform.position.y)) / gear.UnitsPerReferencePx;

    /// <summary>라인 왼쪽 끝 기준 x (px)</summary>
    private static float PxX(GearView gear, int lane, float worldX) =>
        (worldX - (gear.transform.position.x + gear.GetLaneX(lane) - gear.LaneWidth * 0.5f)) / gear.UnitsPerReferencePx;

    private static LongNoteView FindLong(NoteLayer layer, GearView gear, int lane)
    {
        foreach (LongNoteView v in layer.GetComponentsInChildren<LongNoteView>(false))
            if (Mathf.Abs(v.transform.localPosition.x - gear.GetLaneX(lane)) < 1e-3f) return v;
        return null;
    }

    private struct LongShot
    {
        public string Name;
        public bool Visible, HeadVisible, ShineOn, LineOn, Missed;
        public float BodyLeft, BodyRight, Bottom, Top, LineLength, LineLeft, LineRight, HeadY, AlphaTop, AlphaBottom;
        public Color Color;
    }

    private static LongShot Shot(string name, LongNoteView v, GearView gear, int lane)
    {
        LongShot s = new LongShot { Name = name, Visible = v != null && v.gameObject.activeInHierarchy };
        if (!s.Visible) return s;
        float px = gear.UnitsPerReferencePx;
        Bounds body = v.Body.bounds;
        Bounds line = v.CenterLine.bounds;
        s.BodyLeft = PxX(gear, lane, body.min.x);
        s.BodyRight = PxX(gear, lane, body.max.x);
        s.Bottom = PxY(gear, body.min.y);
        s.Top = PxY(gear, body.max.y);
        s.LineLeft = PxX(gear, lane, line.min.x);
        s.LineRight = PxX(gear, lane, line.max.x);
        s.LineLength = v.CenterLine.size.y / px;
        s.HeadY = PxY(gear, v.Head.transform.position.y);
        s.HeadVisible = v.Head.enabled && v.Head.gameObject.activeInHierarchy;
        s.ShineOn = v.HeadShine.enabled;
        s.LineOn = v.CenterLine.enabled;
        s.Missed = v.IsMissed;
        s.AlphaTop = v.AlphaAt(1f);
        s.AlphaBottom = v.AlphaAt(0f);
        s.Color = v.BodyColor;
        return s;
    }

    private static string Row(LongShot s) => !s.Visible ? $"| {s.Name} | (사라짐) |" :
        $"| {s.Name} | {s.BodyRight - s.BodyLeft:0.0} (x+{s.BodyLeft:0.0}~{s.BodyRight:0.0}) | {s.Bottom:0.0} | {s.Top:0.0} | {s.LineLength:0.0} (x+{s.LineLeft:0.0}~{s.LineRight:0.0}) | {s.HeadY:0.0} | {(s.HeadVisible ? "보임" : "숨김")} | " +
        $"{s.AlphaTop:0.00} / {s.AlphaBottom:0.00} | {(s.Missed ? "회색 " : "라인 색 ")}{Hex(s.Color)} | 광택 {(s.ShineOn ? "켜짐" : "꺼짐")} · 선 {(s.LineOn ? "켜짐" : "꺼짐")} |";

    /// <summary>
    /// [7 롱노트 모양] 상태별 (11/20 정정, 옛 F3). HeldLane에 3박 롱노트(누르고 끝에서 뗌), MissedLane에 2박 롱노트(안 눌러 시작 MISS).
    /// ① 내려오는 중 ② 누르는 동안(틱 3번 뒤 · 5번 뒤) ③ 떼기 직전 ④ 시작 MISS로 지나가는 중.
    /// 앞 단계에서 HeldLane(라인 2)에 GOOD 이펙트 1번이 있으므로 이펙트 수는 이 단계 시작 때 값에서 센다. MissedLane(라인 3)은 앞에서 MISS라 0번.
    /// </summary>
    private IEnumerator LongNoteShapes(GearView gear, HitFxPool pool, NoteLayer layer, PlayNote held, PlayNote missed, TimingMap timing)
    {
        const string S = "[7 롱노트 모양] ";
        Assert.IsTrue(held.IsLong && held.Lane == HeldLane, S + "누를 롱노트");
        Assert.IsTrue(missed.IsLong && missed.Lane == MissedLane, S + "놓칠 롱노트");
        double quarter = timing.BeatToSeconds(HeldStart + 0.25) - timing.BeatToSeconds(HeldStart);
        float judgeLinePx = PxY(gear, gear.transform.position.y + gear.JudgeLineY);
        int heldFxBefore = pool.GetPlayCount(HeldLane);
        int missedFxBefore = pool.GetPlayCount(MissedLane);
        Assert.AreEqual(0, missedFxBefore, S + "라인 3은 앞 단계에서 MISS라 이펙트 0");
        List<LongShot> shots = new List<LongShot>();

        // ① 내려오는 중
        yield return WaitSongTime(held.Time - 0.3);
        LongShot s1 = Shot("① 내려오는 중", FindLong(layer, gear, HeldLane), gear, HeldLane);
        shots.Add(s1);
        Assert.IsTrue(s1.Visible, S + "① 보임");
        Assert.AreEqual(76f, s1.BodyRight - s1.BodyLeft, 0.05f, S + "몸통 폭 76");
        Assert.AreEqual(16f, s1.BodyLeft, 0.05f, S + "x+16");
        Assert.AreEqual(53f, s1.LineLeft, 0.05f, S + "선 x+53");
        Assert.AreEqual(55f, s1.LineRight, 0.05f, S + "선 x+55");
        Assert.AreEqual(s1.HeadY, s1.Bottom, 0.05f, S + "아래 끝 = 머리 가운데");
        Assert.AreEqual(s1.Bottom - s1.Top, s1.LineLength, 0.05f, S + "가운데 선 = 몸통 길이");
        Assert.Less(s1.HeadY, judgeLinePx, S + "아직 판정선 위");

        // ② 누르는 동안: 머리 판정선 고정, 위 끝만 내려옴
        yield return PressAt(HeldLane, held.Time);
        yield return WaitSongTime(held.Time + quarter * 3 + 0.02);
        LongShot s2 = Shot("② 누르는 동안 (틱 3번 뒤)", FindLong(layer, gear, HeldLane), gear, HeldLane);
        shots.Add(s2);
        HitFx tickFx = null;
        for (int i = 0; i < GameConstants.Play.HitFxPoolPerLane; i++) if (pool.GetFx(HeldLane, i).IsPlaying) tickFx = pool.GetFx(HeldLane, i);
        Assert.IsNotNull(tickFx, S + "누르는 동안 틱 이펙트가 보인다");
        float fxY = PxY(gear, tickFx.transform.position.y);
        float fxX = PxX(gear, HeldLane, tickFx.transform.position.x);
        Assert.AreEqual(PxY(gear, gear.transform.position.y + gear.JudgeLineY), fxY, 0.05f, S + "틱 이펙트 y = 판정선 높이");
        Assert.AreEqual(54f, fxX, 0.05f, S + "라인 가운데");

        yield return WaitSongTime(held.Time + quarter * 5 + 0.02);
        LongShot s2b = Shot("② 누르는 동안 (틱 5번 뒤)", FindLong(layer, gear, HeldLane), gear, HeldLane);
        shots.Add(s2b);
        foreach (LongShot s in new[] { s2, s2b })
        {
            Assert.IsTrue(s.Visible && s.HeadVisible, S + "누르는 동안 머리 보임");
            Assert.AreEqual(judgeLinePx, s.HeadY, 0.05f, S + "머리 = 판정선");
            Assert.AreEqual(judgeLinePx, s.Bottom, 0.05f, S + "몸통 아래 끝 = 판정선");
        }
        Assert.Greater(s2b.Top, s2.Top, S + "위 끝이 시간에 따라 내려온다 (y 증가)");

        // ③ 떼기 직전 → 뗌
        yield return WaitSongTime(held.EndTime - 0.08);
        LongShot s3 = Shot("③ 떼기 직전", FindLong(layer, gear, HeldLane), gear, HeldLane);
        shots.Add(s3);
        Assert.AreEqual(judgeLinePx, s3.HeadY, 0.05f, S + "③ 머리 = 판정선");
        Assert.AreEqual(judgeLinePx, s3.Bottom, 0.05f, S + "③ 몸통 아래 끝 = 판정선");
        Assert.Greater(s3.Top, s2b.Top, S + "더 내려옴");
        yield return ReleaseAt(HeldLane, held.EndTime);
        yield return null;
        Assert.IsNull(FindLong(layer, gear, HeldLane), S + "떼면 머리 · 몸통 사라짐");
        int fxTotal = pool.GetPlayCount(HeldLane) - heldFxBefore;
        int ticks = LongNoteTicks.Count(HeldStart, HeldEnd);

        // ④ 시작 MISS: 안 눌러 판정선을 그대로 지나감
        yield return WaitSongTime(missed.Time + 0.25);
        LongNoteView missedView = FindLong(layer, gear, MissedLane);
        LongShot s4 = Shot("④ 시작 MISS 지나가는 중", missedView, gear, MissedLane);
        shots.Add(s4);
        Assert.IsTrue(s4.Visible && s4.Missed, S + "시작 MISS 회색");
        AssertColor(UITheme.Current.longNoteMissed, missedView.HeadColor, S + "머리 회색");
        Assert.IsFalse(s4.ShineOn || s4.LineOn, S + "광택 · 선 끔");
        Assert.Greater(s4.HeadY, judgeLinePx + 5f, S + "머리가 판정선에 고정되지 않고 지나감");
        Assert.AreEqual(s4.HeadY, s4.Bottom, 0.05f, S + "④ 아래 끝 = 머리 가운데");
        Assert.AreEqual(0, pool.GetPlayCount(MissedLane), S + "시작 MISS 이펙트 없음");

        StringBuilder table = new StringBuilder("| 상태 | 몸통 폭 | 아래 끝 y | 위 끝 y | 가운데 선 길이 (x) | 머리 y | 머리 | 위/아래 알파 | 색 | 광택 · 선 |\n");
        foreach (LongShot s in shots) table.Append(Row(s)).Append('\n');
        Debug.Log($"[NoteFxPlayTest] F3 롱노트 상태별 (판정선 {judgeLinePx:0.0}px)\n{table}" +
                  $"3박 롱노트 유지 틱 {ticks}, 라인 {HeldLane} 이펙트 {fxTotal}번 (틱 + 머리 + 꼬리 = {ticks + 2}), 틱 이펙트 위치 x+{fxX:0.0} y {fxY:0.0}");
        Assert.AreEqual(ticks + 2, fxTotal, S + "틱 + 머리 + 꼬리");
    }
}
