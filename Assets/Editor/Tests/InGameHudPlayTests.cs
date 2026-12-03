using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 인게임 배치 개정(기획서 3-4, 11/13) 실제 씬 확인 (ComboPlayTests와 같은 방식: EnterPlayMode + Bootstrapper, 코드로 만든 채보, 자동 플레이).
/// - 나만의 채보 테스트 플레이: CUSTOM 뱃지·채보 이름·Lv.·테스트 플레이(자동 플레이) 표시
/// - 진행 시계가 오르고, 일시정지 중에는 멈춘다. 일시정지 중에 진행 0 · 0.37 · 1의 호 · 바늘 · 퍼센트, FAST/SLOW 막대 0/0 · 1/0 · 31/24,
///   큰 숫자(100.00% · 1000000 · 9999) 넘침 없음, 정보 카드 3장 위치를 본다 (12/3 리디자인)
/// - 자동 플레이가 노트를 칠 때 키 칸이 밝아지고, 일시정지하면 꺼진다
/// - 일찍 쳐 GREAT면 판정 글자 위 FAST와 판정 패널 GREAT·FAST 개수가 오르고, 다음 PERFECT가 나도 FAST는 남은 시간(0.47초 유지)만큼 남는다
/// </summary>
public class InGameHudPlayTests
{
    private const string Song = TestCharts.OfficialSongId;
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    private InGameScene scene;
    private Canvas_InGame canvas;
    private GearView gear;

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

    private static TValue Get<TValue>(object target, string field)
    {
        FieldInfo info = target.GetType().GetField(field, Private);
        Assert.IsNotNull(info, $"필드 {field}가 없습니다");
        return (TValue)info.GetValue(target);
    }

    private static InGameEntryData Entry(bool autoPlay = true)
    {
        List<NoteData> notes = new List<NoteData>();
        for (int i = 0; i < 24; i++) notes.Add(new NoteData { beat = 6f + i * 0.5f, lane = i % 4, type = NoteData.TypeShort });
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            songId = Song,
            type = ChartData.TypeCustom,
            chartName = "배치 확인용 나만의 채보",
            keyCount = GameConstants.Editor.LaneCount,
            level = 7,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = notes
        };
        return new InGameEntryData
        {
            songId = Song,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            scrollMultiplier = 1f,
            testPlay = new TestPlayData { songId = Song, chart = chart, startBeat = 0f, autoPlay = autoPlay }
        };
    }

    private IEnumerator Load(bool autoPlay = true)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저·씬 로딩 대기 시간 초과");
            yield return null;
        }
        Assert.IsTrue(GameManager.Scene.Load(GameConstants.Scenes.InGame, Entry(autoPlay)));
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "인게임 시작 대기 시간 초과");
            scene = Object.FindFirstObjectByType<InGameScene>();
            if (scene != null && !GameManager.Scene.IsLoading && Get<bool>(scene, "isPlaying")) break;
            yield return null;
        }
        canvas = Get<Canvas_InGame>(scene, "canvas");
        gear = Get<GearView>(scene, "gear");
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    /// <summary>H1: 곡 정보 패널(나만의 채보·자동 테스트 플레이), 진행 바, 키 칸 눌림, 일시정지 중 멈춤</summary>
    /// <summary>라인 빛 기둥 4개: 아래 끝 = 받침 위 끝 − 1px(받침이 위에 그려져 덮음), 위 끝 = 판정선 + 324px (실제 씬, 1080 기준 px로 보고)</summary>
    private void AssertLaneGlowSpan()
    {
        float unit = gear.UnitsPerReferencePx;
        float plateTop = gear.KeyPlate.bounds.max.y - gear.transform.position.y;
        System.Text.StringBuilder sb = new System.Text.StringBuilder($"[InGameHudPlayTest] 라인 빛 기둥 (화면 {Screen.width}×{Screen.height}, 1080 기준 위에서 px): ");
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
        {
            SpriteRenderer glow = gear.GetLaneGlow(lane);
            float bottom = glow.transform.localPosition.y;
            float top = bottom + glow.transform.localScale.y * glow.sprite.bounds.size.y;
            Assert.AreEqual(gear.KeyPlateTopY, plateTop, 1e-4f, "받침 위 끝 = GearView.KeyPlateTopY");
            Assert.AreEqual(-GameConstants.Play.LaneGlowPlateOverlapPx, (bottom - plateTop) / unit, 1e-2f, $"라인 {lane} 아래 끝 = 받침 위 끝 − 1px");
            Assert.AreEqual(GameConstants.Play.LaneGlowAboveJudgePx, (top - gear.JudgeLineY) / unit, 1e-2f, $"라인 {lane} 위 끝 = 판정선 + 324px");
            Assert.Less(glow.sortingOrder, gear.KeyPlate.sortingOrder, "받침이 빛 기둥 위에 그려진다");
            if (lane == 0)
                sb.Append($"아래 끝 {540f - bottom / unit:0.##} · 위 끝 {540f - top / unit:0.##} · 판정선 {540f - gear.JudgeLineY / unit:0.##} · 받침 위 끝 {540f - plateTop / unit:0.##} · 틈 {(bottom - plateTop) / unit:0.##}px · 그리는 순서 빛 {glow.sortingOrder} < 받침 {gear.KeyPlate.sortingOrder}");
        }
        Debug.Log(sb.ToString());
    }

    [UnityTest]
    public IEnumerator H1_SongInfoProgressAndKeyCells()
    {
        yield return Load();
        AssertLaneGlowSpan();

        Assert.AreEqual("CUSTOM", Get<TMP_Text>(canvas, "chartBadgeText").text);
        TMP_Text chartName = Get<TMP_Text>(canvas, "chartNameText");
        Assert.IsTrue(chartName.gameObject.activeInHierarchy, "나만의 채보 이름 보임");
        Assert.AreEqual("배치 확인용 나만의 채보", chartName.text);
        Assert.AreEqual("Lv.7", Get<TMP_Text>(canvas, "levelText").text);
        Assert.IsTrue(Get<GameObject>(canvas, "testPlayBadge").activeInHierarchy, "테스트 플레이 표시 켜짐");
        Assert.AreEqual(GameConstants.Play.AutoTestPlayLabel, Get<TMP_Text>(canvas, "testPlayText").text);
        Assert.AreEqual("x1.0", canvas.SpeedBrightnessCard.SpeedText, "배속·밝기 카드 배속");

        // 첫 노트(약 2.4초) 뒤까지 기다리며 키 칸이 밝아지는지 본다
        NoteJudge judge = Get<NoteJudge>(scene, "judge");
        bool sawPressed = false;
        float deadline = TestSpeed.Deadline(15f);
        while (judge.JudgedCount < 8)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "자동 플레이 대기 시간 초과");
            for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++) sawPressed |= gear.IsKeyCellPressed(lane);
            yield return null;
        }
        Assert.IsTrue(sawPressed, "자동 플레이가 칠 때 키 칸이 밝아짐");
        float progress = canvas.Progress;
        Assert.Greater(progress, 0f, "진행 시계가 오름");
        Assert.Less(progress, 1f);

        MethodInfo pause = typeof(InGameScene).GetMethod("RequestPause", Private);
        pause.Invoke(scene, new object[] { "배치 테스트" });
        Assert.IsTrue(Get<bool>(scene, "isPaused"));
        for (int lane = 0; lane < GameConstants.Editor.LaneCount; lane++)
            Assert.IsFalse(gear.IsKeyCellPressed(lane), $"일시정지하면 키 칸 꺼짐 (라인 {lane})");
        float pausedProgress = canvas.Progress;
        yield return WaitRealtime(1f);
        Assert.AreEqual(pausedProgress, canvas.Progress, 1e-6f, "일시정지 중 진행 시계 멈춤");

        // ── 12/3 정보 카드 확인 (일시정지 중이라 Update가 값을 덮어쓰지 않는다) ──
        System.Text.StringBuilder card = new System.Text.StringBuilder();
        foreach (float ratio in new[] { 0f, 0.37f, 1f })
        {
            canvas.SetProgress(ratio);
            Assert.AreEqual(InGameHudRules.ClockFill(ratio), canvas.ProgressArc.fillAmount, 1e-6f, ratio + " fillAmount");
            Assert.AreEqual(Mathf.DeltaAngle(0f, InGameHudRules.ClockHandAngle(ratio)), Mathf.DeltaAngle(0f, canvas.ProgressHandAngle), 1e-3f, ratio + " 바늘 각도");
            Assert.AreEqual(InGameHudRules.ClockPercent(ratio) + "%", canvas.ProgressText, ratio + " 퍼센트");
            card.Append($"진행 {ratio}: fill {canvas.ProgressArc.fillAmount:0.000}, 바늘 z {canvas.ProgressHandAngle:0.0}° ({InGameHudRules.ClockHandAngle(ratio):0.0}), \"{canvas.ProgressText}\" / ");
        }
        Assert.AreEqual(UnityEngine.UI.Image.Type.Filled, canvas.ProgressArc.type);
        Assert.AreEqual(UnityEngine.UI.Image.FillMethod.Radial360, canvas.ProgressArc.fillMethod);
        Assert.AreEqual((int)UnityEngine.UI.Image.Origin360.Top, canvas.ProgressArc.fillOrigin);
        Assert.IsTrue(canvas.ProgressArc.fillClockwise);
        Assert.Greater(canvas.ProgressHand.transform.GetSiblingIndex(), canvas.ProgressLabel.transform.GetSiblingIndex(), "바늘이 퍼센트 글자 위");

        Img_JudgePanel panel = canvas.JudgePanel;
        int[,] fastSlow = { { 0, 0 }, { 1, 0 }, { 31, 24 } };
        for (int i = 0; i < 3; i++)
        {
            panel.SetFastSlowGauge(fastSlow[i, 0], fastSlow[i, 1]);
            bool has = ResultFormat.TryGetFastRatio(fastSlow[i, 0], fastSlow[i, 1], out float fr);
            Assert.AreEqual(has ? fr : 0f, panel.FastFillRatio, 1e-6f, "FAST 채움");
            Assert.AreEqual(has ? 1f - fr : 0f, panel.SlowFillRatio, 1e-6f, "SLOW 채움");
            card.Append($"FAST/SLOW {fastSlow[i, 0]}/{fastSlow[i, 1]}: FAST {panel.FastFillRatio:0.0000} · SLOW {panel.SlowFillRatio:0.0000} / ");
        }
        Assert.AreEqual(UITheme.Current.judgeFast, panel.FastCountText.color, "FAST 개수 글자색");
        Assert.AreEqual(UITheme.Current.judgeSlow, panel.SlowCountText.color, "SLOW 개수 글자색");

        // 큰 숫자 넘침 (100.00% · 1000000 · 9999)
        string[] overflowNames = { "Txt_Rate", "Txt_Score", "Txt_PerfectCount", "Txt_GreatCount", "Txt_GoodCount", "Txt_MissCount", "Txt_FastCount", "Txt_SlowCount", "Txt_Progress" };
        string[] overflowTexts = { "100.00%", "1000000", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "<mspace=0.62em>9999</mspace>", "100%" };
        for (int i = 0; i < overflowNames.Length; i++)
        {
            TMP_Text t = FindText(canvas.transform, overflowNames[i]);
            Assert.IsNotNull(t, overflowNames[i]);
            t.text = overflowTexts[i];
            t.ForceMeshUpdate();
            Assert.IsFalse(t.isTextOverflowing, overflowNames[i] + " 넘침");
            Assert.LessOrEqual(t.preferredWidth, t.rectTransform.rect.width + 0.5f, overflowNames[i] + " 글자 폭 ≤ 칸 폭");
            card.Append($"{overflowNames[i]} {t.preferredWidth:0.0}/{t.rectTransform.rect.width:0}px / ");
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
            Assert.AreEqual(60f, x0, 0.5f, cards[i] + " 왼쪽"); Assert.AreEqual(680f, x1, 0.5f, cards[i] + " 오른쪽");
            Assert.AreEqual(tops[i], y0, 0.5f, cards[i] + " 위"); Assert.AreEqual(bottoms[i], y1, 0.5f, cards[i] + " 아래");
            card.Append($"{cards[i]} ({x0:0},{y0:0})~({x1:0},{y1:0}) / ");
        }
        Debug.Log("[InGameHudPlayTest] H1 정보 카드: " + card);

        Debug.Log($"[InGameHudPlayTest] H1: 뱃지 CUSTOM, 채보 이름 보임, 진행 시계 {progress:0.000} ({canvas.ProgressText}, 바늘 {canvas.ProgressHandAngle:0.0}°) → 일시정지 1초 뒤 {canvas.Progress:0.000}, 키 칸 눌림 봄 {sawPressed}");
    }

    /// <summary>H2: 일찍 쳐 GREAT → FAST 표시·판정 패널 GREAT 1·FAST 1·정확도, 0.2초 뒤 PERFECT → FAST 그대로·PERFECT 1, 판정 글자는 PERFECT로 처음부터 다시</summary>
    [UnityTest]
    public IEnumerator H2_FastSlowAndJudgePanel()
    {
        yield return Load(false);
        NoteJudge judge = Get<NoteJudge>(scene, "judge");
        Img_JudgePanel panel = Get<Img_JudgePanel>(canvas, "judgePanel");
        Assert.AreEqual(FastSlow.None, canvas.FastSlowShown, "시작: FAST/SLOW 없음");
        Assert.AreEqual("0.00%", Get<TMP_Text>(panel, "rate").text, "판정 전 RATE 0% (기획서 3-4, 11/14)");

        double greatEarly = (GameConstants.Play.DefaultPerfectMs + GameConstants.Play.DefaultGreatMs) * 0.5 / 1000.0;
        PlayNote first = judge.Notes[0];
        PlayNote second = judge.Notes[1];
        float deadline = TestSpeed.Deadline(15f);
        while (GameManager.Sound.SongTime < first.Time - greatEarly)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "첫 노트 대기 시간 초과");
            yield return null;
        }
        Assert.IsFalse(Get<bool>(scene, "isPaused"), "에디터 포커스를 잃어 일시정지되면 안 된다");
        scene.TestPress(first.Lane, first.Time - greatEarly);
        Assert.AreEqual(FastSlow.Fast, canvas.FastSlowShown, "GREAT 일찍 → FAST");
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "greatCount").text);
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "fastCount").text);
        StringAssert.Contains(">0<", Get<TMP_Text>(panel, "slowCount").text);
        Assert.AreEqual("70.00%", Get<TMP_Text>(panel, "rate").text, "GREAT 1개 → 70%");

        while (GameManager.Sound.SongTime < second.Time)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "둘째 노트 대기 시간 초과");
            yield return null;
        }
        float fastElapsedBefore = canvas.FastSlowImage.Animation.Elapsed;
        scene.TestPress(second.Lane, second.Time);
        Assert.AreEqual(FastSlow.Fast, canvas.FastSlowShown, "다음 PERFECT가 나도 FAST는 남음");
        Assert.AreEqual(fastElapsedBefore, canvas.FastSlowImage.Animation.Elapsed, 1e-6f, "FAST 시간은 다시 세지 않음");
        Assert.AreEqual(JudgeType.Perfect, canvas.JudgeShown);
        Assert.AreSame(JudgeSprites.Get(JudgeType.Perfect), canvas.Judge.ShownSprite, "PERFECT 이미지");
        Assert.AreEqual(0f, canvas.Judge.Animation.Elapsed, 1e-6f, "판정 글자는 처음부터 다시");
        StringAssert.Contains(">1<", Get<TMP_Text>(panel, "perfectCount").text);
        Assert.AreEqual("85.00%", Get<TMP_Text>(panel, "rate").text, "(100 + 70) ÷ 2");
        Debug.Log($"[InGameHudPlayTest] H2: GREAT FAST → 패널 {Get<TMP_Text>(panel, "greatCount").text} / {Get<TMP_Text>(panel, "fastCount").text}, PERFECT 뒤 FAST/SLOW '{canvas.FastSlowShown}' (경과 {canvas.FastSlowImage.Animation.Elapsed:0.000}초), RATE {Get<TMP_Text>(panel, "rate").text}");
    }
}
