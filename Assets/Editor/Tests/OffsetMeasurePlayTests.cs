using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static PlayTestUtil;

/// <summary>
/// 오프셋 측정 팝업 PlayMode 확인 (와이어프레임 27_Popup_OffsetMeasure, EnterPlayMode 방식). 한 테스트로 묶는다.
/// 측정은 재생 배율과 상관없이 실제 시간(약 12.5초)으로 돈다.
/// - [1 안내] 타이틀 설정 창 게임 탭 [오프셋 측정하기] Enter → 위에 한 겹 더, 안내 · [측정 시작] 선택, 음악 계수 0 (BGM 위치는 계속), Tab 막힘, 배치 · 넘침
/// - [2 Esc 경로] 측정 시작 → 준비: 버튼 숨김 · 선택 없음 · 닫기 꺼짐, Enter 무시, 준비 중 키 입력 버림 → ESC = 안내 (이 팝업 박 예약 0)
/// - [3 측정 · 적용] 가짜 입력(측정 박 + 40ms 안팎)으로 20박 + 실제 Space 한 번 → 결과 적용(+40ms) · 배치 · 넘침 → [적용] Enter →
///   설정 값 · 설정 창 줄 · 선택 복귀 · 음악 계수 1
/// - [4 같음 · 실패 화면] 상태 기계에 바로 입력을 넣어 같음 · 실패 화면 배치 · 넘침 (박 소리 없이)
/// - [5 인게임 막음] 인게임 일시정지 → 설정 게임 탭: 측정 버튼 꺼짐 · "게임 중 측정 불가" · 설명 바꿔 끼움 · ↓ 판정 오프셋 → 크레딧,
///   올림 · 클릭 · Enter 반응 · 소리 없음, OpenOffsetMeasure 거절 · 우회로 열려도 바로 닫힘 (경고 로그), 판정 오프셋 ▶ → 설정 닫기 → 재시작 확인 → 취소 = 일시정지
/// - [6 곡 선택에서 다시] 인게임에서 연 뒤 곡 선택에서 다시 열면 켜짐 · 평소 문구 (열 때마다 판단)
/// - 타이틀에서 연 측정 줄도 [1 안내]에서 같은 표로 확인한다
/// PlayerData.json은 [PlayerDataGuard]가 되돌리고, 메모리의 판정 오프셋은 끝에 처음 값으로 되돌린다.
/// </summary>
[PlayerDataGuard]
public class OffsetMeasurePlayTests
{
    private const string Log = "[OffsetMeasurePlayTests]";
    /// <summary>가짜 입력 지연 (ms): 측정 박 + 40 + 흔들림</summary>
    private const double LateMs = 40.0;
    private static readonly double[] Jitter = { -2, 1, 0, 2, -1, 1, -2, 0, 2, -1, 0, 1, -1, 2, 0, -2, 1, 0, -1, 2 };

    private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
    private InputSettings.BackgroundBehavior savedBackground;
    private int savedOffset;
    private readonly StringBuilder layoutTable = new StringBuilder();
    private readonly StringBuilder rowTable = new StringBuilder("| 연 곳 | 측정 버튼 | 버튼 라벨 | 설명 줄 | ↓ 이동 순서 | 넘침 · 겹침 |\n|---|---|---|---|---|---|\n");
    private float descFontSize = -1f;
    private Color descColor;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        savedBackground = InputSystem.settings.backgroundBehavior;
        yield return new EnterPlayMode();
        PrepareInput();
        if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ReleaseAll();
        if (SettingsManager.HasInstance) GameManager.Settings.OffsetMs = savedOffset;
        InGameScene.IgnoreFocusPauseForTests = false;
        foreach (InputDevice device in InputSystem.devices)
            if (device is Mouse && !device.enabled) InputSystem.EnableDevice(device);
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
        InputSystem.settings.backgroundBehavior = savedBackground;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator OffsetMeasure_GuideEscMeasureApply_SameFail_InGameBlocked()
    {
        yield return LoadAndWait(GameConstants.Scenes.Title);
        yield return WaitRealtime(0.2f);
        savedOffset = GameManager.Settings.OffsetMs;
        GameManager.Settings.OffsetMs = 0;
        layoutTable.Append("| 상태 | 패널 안 | 글자 넘침 |\n|---|---|---|\n");

        yield return Guide();
        yield return EscPath();
        yield return MeasureAndApply();
        yield return SameAndFailScreens();
        yield return InGameBlocked();

        Debug.Log($"{Log} 배치 표\n{layoutTable}");
        Debug.Log($"{Log} 설정 창 오프셋 측정 줄\n{rowTable}");
    }

    // ───── 1 ─────

    private IEnumerator Guide()
    {
        const string S = "[1 안내] ";
        SoundManager sound = GameManager.Sound;
        Assert.IsTrue(GameManager.UI.OpenSettings(), S + "설정 창");
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        while (settings.CurrentTab != SettingsTab.Game) settings.ShowNextTab();
        yield return null;
        MeasureRow(settings, "타이틀", true, S);

        EventSystem es = EventSystem.current;
        Assert.IsTrue(settings.MeasureOffsetButton.interactable, S + "버튼 켜짐");
        Assert.AreEqual(GameConstants.Settings.MeasureOffsetLabel, settings.MeasureOffsetText.text, S + "라벨 \"오프셋 측정하기\"");
        CollectionAssert.Contains(settings.GetTabItems(SettingsTab.Game), settings.MeasureOffsetButton, S + "↑↓ 항목에 들어감");
        es.SetSelectedGameObject(settings.MeasureOffsetButton.gameObject);
        yield return null;
        double bgmBefore = sound.BgmPosition;
        Submit(es);
        yield return null;

        Popup_OffsetMeasure popup = GameManager.UI.Get<Popup_OffsetMeasure>();
        Assert.IsNotNull(popup, S + "등록됨");
        Assert.AreEqual(popup, GameManager.UI.TopPopup, S + "설정 창 위 맨 위 팝업");
        Assert.IsTrue(settings.IsOpen, S + "설정 창은 뒤에 그대로");
        Assert.AreEqual(OffsetMeasureState.Guide, popup.State);
        Assert.AreEqual(popup.StartButton.gameObject, es.currentSelectedGameObject, S + "[측정 시작] 선택");
        Assert.AreEqual(0f, sound.MeasureMusicMultiplier, S + "음악 계수 0");
        if (sound.IsBgmPlaying) Assert.AreEqual(0f, sound.BgmSourceVolume(sound.BgmActiveIndex), 1e-4, S + "BGM 소리 0");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        if (sound.IsBgmPlaying) Assert.Greater(sound.BgmPosition, bgmBefore, S + "BGM은 멈추지 않고 위치가 흐른다");

        Assert.AreEqual(880f, popup.Panel.rect.width, 0.01f, S + "폭");
        Assert.AreEqual(660f, popup.Panel.rect.height, 0.01f, S + "높이");
        Assert.AreEqual("Enter 시작 · ESC 닫기", string.Join(" · ", popup.KeyGuide.Describe()), S + "키 안내");
        Assert.AreEqual(sound.MasterVolume * sound.SfxVolume <= 0f, popup.SfxWarningText.gameObject.activeSelf, S + "효과음 0 경고 줄");
        CheckLayout(popup, "01 안내");

        // ←→ 버튼 이동 (취소 ↔ 측정 시작), 뒤 설정 창 Tab은 막힘
        Assert.AreEqual(popup.CancelButton, popup.StartButton.FindSelectableOnLeft(), S + "← 취소");
        Assert.IsNull(popup.CancelButton.FindSelectableOnLeft(), S + "끝에서 멈춤");
        SettingsTab tabBefore = settings.CurrentTab;
        yield return Tap(Key.Tab);
        Assert.AreEqual(tabBefore, settings.CurrentTab, S + "측정 팝업이 열린 동안 설정 창 Tab 막힘");
    }

    // ───── 2 ─────

    private IEnumerator EscPath()
    {
        const string S = "[2 Esc 경로] ";
        Popup_OffsetMeasure popup = GameManager.UI.Get<Popup_OffsetMeasure>();
        EventSystem es = EventSystem.current;
        Submit(es);   // [측정 시작]
        yield return null;
        Assert.AreEqual(OffsetMeasureState.Ready, popup.State, S + "Enter → 준비");
        Assert.IsNull(es.currentSelectedGameObject, S + "선택 없음");
        Assert.IsFalse(popup.StartButton.gameObject.activeInHierarchy, S + "버튼 숨김");
        Assert.IsFalse(popup.CloseButton.interactable, S + "닫기 꺼짐");
        Assert.AreEqual("ESC 취소", string.Join(" · ", popup.KeyGuide.Describe()), S + "키 안내");
        CheckLayout(popup, "02 준비");

        Submit(es);
        yield return null;
        Assert.AreEqual(OffsetMeasureState.Ready, popup.State, S + "준비 중 Enter 무시");
        yield return Tap(Key.A);
        Assert.AreEqual(0, popup.Flow.PressCount, S + "준비 중 입력 버림");
        yield return WaitRealtime(0.4f);
        Assert.Greater(GameManager.Sound.CountScheduledSfx(popup.BeatClip), 0, S + "박 예약됨");

        yield return Tap(Key.Escape);
        Assert.AreEqual(OffsetMeasureState.Guide, popup.State, S + "ESC → 안내");
        Assert.AreEqual(0, GameManager.Sound.CountScheduledSfx(popup.BeatClip), S + "이 팝업 박 예약 취소");
        Assert.IsTrue(popup.IsOpen, S + "팝업은 열려 있음");
        Assert.AreEqual(popup.StartButton.gameObject, es.currentSelectedGameObject, S + "[측정 시작] 다시 선택");
    }

    // ───── 3 ─────

    private IEnumerator MeasureAndApply()
    {
        const string S = "[3 측정 · 적용] ";
        Popup_OffsetMeasure popup = GameManager.UI.Get<Popup_OffsetMeasure>();
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        SoundManager sound = GameManager.Sound;
        EventSystem es = EventSystem.current;

        Submit(es);
        yield return null;
        Assert.AreEqual(OffsetMeasureState.Ready, popup.State, S + "준비");
        double first = OffsetMeasureRules.FirstMeasureBeatDsp(popup.Flow.FirstBeatDsp);

        int k = 0;
        bool realTapDone = false, enterChecked = false;
        float deadline = Time.realtimeSinceStartup + 20f;
        while (popup.State != OffsetMeasureState.Result)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, S + "결과 대기 시간 초과");
            double now = sound.DspNow;
            while (k < GameConstants.OffsetMeasure.MeasureBeats)
            {
                double input = first + k * OffsetMeasureRules.BeatInterval + (LateMs + Jitter[k]) / 1000.0;
                if (now < input) break;
                Assert.IsTrue(popup.HandleTap(input, "가짜 입력"), $"{S}가짜 입력 {k}");
                k++;
            }

            if (popup.State == OffsetMeasureState.Measuring && k == 3 && !realTapDone)
            {
                // 실제 키 입력(Space)도 액션 → DSP 변환 → 모으기까지 가는지
                int before = popup.Flow.PressCount;
                yield return Tap(Key.Space);
                Assert.AreEqual(before + 1, popup.Flow.PressCount, S + "실제 Space 입력이 모임");
                realTapDone = true;
                Assert.AreEqual($"{string.Join(" ", GameConstants.OffsetMeasure.TapKeyFallbacks, 0, 4)} · Space 누르기 · ESC 취소",
                    string.Join(" · ", popup.KeyGuide.Describe()), S + "측정 키 안내");
                CheckLayout(popup, "03 측정");
                AssertLastDotBorderBehind(popup, S);
                continue;
            }
            if (popup.State == OffsetMeasureState.Measuring && k == 6 && !enterChecked)
            {
                Submit(es);
                yield return null;
                Assert.AreEqual(OffsetMeasureState.Measuring, popup.State, S + "측정 중 Enter 무시");
                Assert.IsNull(es.currentSelectedGameObject, S + "측정 중 선택 없음");
                enterChecked = true;
                Debug.Log($"{Log} 측정 중 Enter: 상태 {popup.State}, 선택 없음, 누른 횟수 {popup.Flow.PressCount}");
                continue;
            }
            yield return null;
        }

        Assert.IsTrue(realTapDone && enterChecked, S + "실제 입력 · Enter 단계");
        Assert.AreEqual(GameConstants.OffsetMeasure.MeasureBeats, k, S + "가짜 입력 20개");
        OffsetMeasureResult r = popup.Result;
        Assert.AreEqual(OffsetMeasureOutcome.Apply, r.Outcome, S + "적용 결과");
        Assert.AreEqual(40, r.RecommendedMs, S + "+40 권장 (늦게 눌렀다 → +)");
        Assert.AreEqual(GameConstants.OffsetMeasure.MeasureBeats + 1, r.PressCount, S + "누른 횟수 = 가짜 20 + Space 1");
        Assert.AreEqual(popup.ApplyButton.gameObject, es.currentSelectedGameObject, S + "[적용] 선택");
        Assert.IsTrue(popup.CloseButton.interactable, S + "닫기 다시 켜짐");
        Assert.AreEqual(0, sound.CountScheduledSfx(popup.BeatClip), S + "박 예약 남지 않음 (24박 다 울림)");
        CheckLayout(popup, "04 결과 적용");

        Submit(es);   // [적용]
        yield return null;
        Assert.IsFalse(popup.IsOpen, S + "적용하면 닫힘");
        Assert.AreEqual(40, GameManager.Settings.OffsetMs, S + "설정 값 +40");
        Assert.AreEqual(Popup_Settings.FormatOffset(40), Get<TMP_Text>(settings, "offsetText").text, S + "설정 창 오프셋 줄 바로 바뀜");
        Assert.AreEqual(settings, GameManager.UI.TopPopup, S + "설정 창으로");
        Assert.AreEqual(settings.MeasureOffsetButton.gameObject, es.currentSelectedGameObject, S + "[오프셋 측정하기]로 선택 복귀");
        Assert.AreEqual(1f, sound.MeasureMusicMultiplier, S + "음악 계수 1");
    }

    // ───── 4 ─────

    private IEnumerator SameAndFailScreens()
    {
        const string S = "[4 같음 · 실패] ";
        Popup_OffsetMeasure popup = GameManager.UI.Get<Popup_OffsetMeasure>();
        Assert.IsTrue(GameManager.UI.OpenOffsetMeasure(null), S + "다시 열기");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);

        // 같음: 모두 +40 → 지금 값 40과 같음
        yield return ForceResult(popup, i => 40.0);
        Assert.AreEqual(OffsetMeasureOutcome.Same, popup.Result.Outcome, S + "같음");
        Assert.AreEqual(popup.OkButton.gameObject, EventSystem.current.currentSelectedGameObject, S + "[확인] 선택");
        Assert.IsTrue(popup.RetryButton.gameObject.activeInHierarchy && !popup.CancelButton.gameObject.activeInHierarchy, S + "[다시 측정][확인]");
        CheckLayout(popup, "05 같음");

        // 실패: 흩어짐 큼
        yield return ForceResult(popup, i => i % 2 == 0 ? 90.0 : -90.0);
        Assert.AreEqual(OffsetMeasureOutcome.Fail, popup.Result.Outcome, S + "실패");
        Assert.AreEqual(popup.RetryButton.gameObject, EventSystem.current.currentSelectedGameObject, S + "[다시 측정] 선택");
        Assert.IsTrue(popup.CancelButton.gameObject.activeInHierarchy && !popup.ApplyButton.gameObject.activeInHierarchy, S + "[취소][다시 측정]");
        CheckLayout(popup, "06 실패");

        yield return Tap(Key.Escape);
        Assert.IsFalse(popup.IsOpen, S + "결과 ESC = 닫기");
        Assert.AreEqual(40, GameManager.Settings.OffsetMs, S + "값 그대로");
        Assert.AreEqual(1f, GameManager.Sound.MeasureMusicMultiplier, S + "음악 계수 1");
        GameManager.UI.TopPopup.OnCancelRequested(); // 설정 창 닫기
        yield return null;
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S + "모두 닫힘");
    }

    /// <summary>박 소리 없이 상태 기계에 바로 입력을 넣어 결과 화면을 띄운다 (측정 구간 한가운데로 시작해 20개를 넣고 끝을 지나게 한다)</summary>
    private static IEnumerator ForceResult(Popup_OffsetMeasure popup, System.Func<int, double> deltaMs)
    {
        double now = GameManager.Sound.DspNow;
        OffsetMeasureFlow flow = popup.Flow;
        // 결과 화면이면 Start가 다시 준비로 간다. 첫 박을 과거로 두고 예약은 끝난 것으로 해 박 소리가 나지 않게 한다
        Assert.IsTrue(flow.Start(now - 100, GameManager.Settings.OffsetMs));
        Set(popup, "nextBeatIndex", OffsetMeasureRules.TotalBeats);
        flow.Tick(OffsetMeasureRules.MeasureStartDsp(flow.FirstBeatDsp));
        double first = OffsetMeasureRules.FirstMeasureBeatDsp(flow.FirstBeatDsp);
        for (int i = 0; i < GameConstants.OffsetMeasure.MeasureBeats; i++)
            flow.Press(first + i * OffsetMeasureRules.BeatInterval + deltaMs(i) / 1000.0, out _);
        Call(popup, "ShowState");
        yield return null;   // Update: 구간 끝을 지나 결과
        Assert.AreEqual(OffsetMeasureState.Result, popup.State, "결과로");
        Set(popup, "nextBeatIndex", 0);
    }

    // ───── 5 ─────

    private IEnumerator InGameBlocked()
    {
        const string S = "[5 인게임 막음] ";
        InGameScene.IgnoreFocusPauseForTests = true;
        yield return LoadAndWait(GameConstants.Scenes.InGame, CreateTestPlayEntry());
        yield return WaitUntil(() =>
        {
            InGameScene s = Object.FindFirstObjectByType<InGameScene>();
            return s != null && !GameManager.Scene.IsLoading && Get<bool>(s, "isPlaying");
        }, 20f, S + "인게임 시작");
        yield return WaitRealtime(0.3f);
        InGameScene scene = Object.FindFirstObjectByType<InGameScene>();
        SoundManager sound = GameManager.Sound;
        EventSystem es = EventSystem.current;

        scene.OnBack();
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Pause, S + "일시정지");
        double songTime = sound.SongTime;

        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        yield return OpenGameTab(settings, S);
        MeasureRow(settings, "인게임 일시정지", false, S);

        // 마우스 올림 · 클릭 · Enter: 반응 · 소리 없음
        Button measure = settings.MeasureOffsetButton;
        Popup_OffsetMeasure popup = GameManager.UI.Get<Popup_OffsetMeasure>();
        GameObject before = es.currentSelectedGameObject;
        int move0 = sound.UiMovePlayCount, click0 = sound.UiClickPlayCount;
        PointerEventData pointer = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(measure.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        yield return WaitRealtime(0.05f);
        ExecuteEvents.Execute(measure.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(0.05f);
        ExecuteEvents.Execute(measure.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(0.05f);
        Assert.AreEqual(before, es.currentSelectedGameObject, S + "올림 · 클릭 · Enter로 선택 그대로");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, S + "이동 소리 없음");
        Assert.AreEqual(0, sound.UiClickPlayCount - click0, S + "클릭 소리 없음");
        Assert.IsFalse(popup.IsOpen, S + "측정 팝업 안 열림");
        Assert.AreSame(settings, GameManager.UI.TopPopup, S + "맨 위는 설정 창");
        Assert.AreEqual(Color.white, measure.image.canvasRenderer.GetColor(), S + "올림 · 누름 강조 없음");
        rowTable.Append($"| (인게임) 올림 · 클릭 · Enter | 반응 없음 | 선택 {es.currentSelectedGameObject.name} 그대로 | 소리 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0} | 측정 팝업 열림 {popup.IsOpen} | |\n");

        // 다른 경로로 열기: 거절 + 경고 로그
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Popup_OffsetMeasure\] 인게임에서는 오프셋 측정을 열지 않습니다"));
        Assert.IsFalse(GameManager.UI.OpenOffsetMeasure(null), S + "OpenOffsetMeasure 거절");
        Assert.IsFalse(popup.IsOpen, S + "거절 뒤 닫힘");
        // 열린 채 인게임이면(경로 우회) 다음 프레임에 닫고 경고 로그
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Popup_OffsetMeasure\] 인게임에서 열려 있어 바로 닫습니다"));
        Call(popup, "Open");
        Assert.IsTrue(popup.IsOpen, S + "우회로 열림");
        yield return null;
        Assert.IsFalse(popup.IsOpen, S + "우회로 열린 것은 바로 닫힘");
        Assert.AreSame(settings, GameManager.UI.TopPopup, S + "설정 창으로");
        Assert.AreEqual(1f, sound.MeasureMusicMultiplier, S + "노래 계수 그대로 1");
        Assert.AreEqual(songTime, sound.SongTime, 1e-9, S + "곡 시간 그대로");

        // 판정 오프셋 ± 직접 조절은 그대로 → 설정 창 닫으면 재시작 확인 → 취소 = 일시정지 메뉴
        int offset0 = GameManager.Settings.OffsetMs;
        Get<Button>(settings, "offsetUpButton").onClick.Invoke();
        yield return null;
        Assert.AreEqual(offset0 + GameConstants.Settings.OffsetStepMs, GameManager.Settings.OffsetMs, S + "오프셋 ▶ 그대로 동작");
        Assert.AreEqual(Popup_Settings.FormatOffset(GameManager.Settings.OffsetMs), Get<TMP_Text>(settings, "offsetText").text, S + "오프셋 줄");
        settings.OnCancelRequested();
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Confirm, S + "설정 창을 닫으면 재시작 확인");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return null;
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Pause, S + "취소 → 일시정지 메뉴");
        Assert.AreEqual(songTime, sound.SongTime, 1e-9, S + "곡 시간 그대로");
        Debug.Log($"{Log} 인게임 오프셋 ▶: {offset0:+0;-0;0} → {GameManager.Settings.OffsetMs:+0;-0;0}ms, 설정 닫기 → 재시작 확인 → 취소 → 일시정지, 곡 시간 {songTime:0.####} → {sound.SongTime:0.####}");

        // 인게임에서 연 뒤 닫고 곡 선택에서 다시 열기 → 켜짐 · 평소 문구
        const string S2 = "[6 곡 선택에서 다시] ";
        InGameScene.IgnoreFocusPauseForTests = false;
        yield return LoadAndWait(GameConstants.Scenes.SongSelect);
        yield return WaitRealtime(0.3f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup, S2 + "팝업 없음");
        yield return OpenGameTab(settings, S2);
        MeasureRow(settings, "인게임 뒤 곡 선택", true, S2);
        settings.OnCancelRequested();
        yield return null;
    }

    /// <summary>설정 창을 열고 게임 탭으로 간다 (열 때 게임 탭이면 그대로)</summary>
    private static IEnumerator OpenGameTab(Popup_Settings settings, string step)
    {
        Assert.IsTrue(GameManager.UI.OpenSettings(), step + "설정 창");
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.05f);
        for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Game; i++) { settings.ShowNextTab(); yield return null; }
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab, step + "게임 탭");
        yield return null;
    }

    /// <summary>
    /// 설정 창 오프셋 측정 줄 (표 한 줄): 켜짐 · 라벨 · 설명 · ↓ 순서 · 꺼진 색 · 글자 넘침 · 설명과 버튼 겹침.
    /// 설명 글자 크기 · 색은 처음 줄(평소)과 같아야 한다 (바꿔 끼우기만).
    /// </summary>
    private void MeasureRow(Popup_Settings settings, string place, bool expectEnabled, string step)
    {
        Canvas.ForceUpdateCanvases();
        Button button = settings.MeasureOffsetButton;
        TMP_Text label = settings.MeasureOffsetText;
        TMP_Text desc = settings.MeasureDescriptionText;
        Assert.IsNotNull(desc, step + "설명 줄 연결");

        Assert.AreEqual(expectEnabled, button.interactable, step + "버튼 켜짐");
        Assert.AreEqual(expectEnabled, settings.IsMeasureOffsetEnabled, step + "IsMeasureOffsetEnabled");
        Assert.AreEqual(expectEnabled ? GameConstants.Settings.MeasureOffsetLabel : GameConstants.Settings.MeasureOffsetInGameLabel, label.text, step + "버튼 라벨");
        Assert.AreEqual(expectEnabled ? GameConstants.Settings.MeasureOffsetDescription : GameConstants.Settings.MeasureOffsetInGameDescription, desc.text, step + "설명 줄");

        UITheme theme = UITheme.Current;
        UIThemePaint.GetPopupButtonColors(theme, expectEnabled ? PopupButtonStyle.Accent : PopupButtonStyle.Disabled, out Color fill, out _, out Color labelColor);
        Assert.AreEqual(fill, button.image.color, step + "버튼 바탕 색 (UITheme)");
        Assert.AreEqual(labelColor, label.color, step + "버튼 라벨 색 (UITheme)");
        if (!expectEnabled)
        {
            Assert.AreEqual(theme.popupButtonDisabled, fill, step + "꺼진 회색 = popupButtonDisabled (준비 중과 같은 값)");
            Assert.AreEqual(Color.white, button.image.canvasRenderer.GetColor(), step + "Button 틴트 없음");
            Assert.AreEqual(Navigation.Mode.None, button.navigation.mode, step + "꺼진 버튼 Navigation None");
        }

        // 설명 글자 크기 · 색은 평소와 같다
        if (descFontSize < 0f) { descFontSize = desc.fontSize; descColor = desc.color; }
        Assert.AreEqual(descFontSize, desc.fontSize, step + "설명 글자 크기 같음");
        Assert.AreEqual(descColor, desc.color, step + "설명 색 같음 (회색)");

        // ↓ 순서
        List<Selectable> items = settings.GetTabItems(SettingsTab.Game);
        Selectable offsetRow = Get<Selectable>(settings, "offsetRow");
        List<Selectable> expected = expectEnabled
            ? new List<Selectable> { offsetRow, button, settings.CreditsButton }
            : new List<Selectable> { offsetRow, settings.CreditsButton };
        CollectionAssert.AreEqual(expected, items, step + "↑↓ 항목");
        Assert.AreEqual(expected[1], offsetRow.FindSelectableOnDown(), step + "판정 오프셋 ↓");
        if (!expectEnabled) Assert.AreEqual(offsetRow, settings.CreditsButton.FindSelectableOnUp(), step + "크레딧 ↑ = 판정 오프셋");
        else Assert.AreEqual(button, settings.CreditsButton.FindSelectableOnUp(), step + "크레딧 ↑ = 오프셋 측정");
        StringBuilder order = new StringBuilder(GameConstants.Settings.OffsetLabel);
        for (int i = 1; i < items.Count; i++)
            order.Append(" → ").Append(items[i] == button ? GameConstants.Settings.MeasureOffsetRowLabel : GameConstants.Settings.CreditsRowLabel);

        // 넘침 · 겹침
        label.ForceMeshUpdate();
        desc.ForceMeshUpdate();
        bool labelOver = label.isTextOverflowing || label.textBounds.size.x > label.rectTransform.rect.width + 2f;
        bool descOver = desc.isTextOverflowing || desc.textBounds.size.x > desc.rectTransform.rect.width + 2f;
        Rect descRect = WorldRect(desc.rectTransform);
        Rect textRect = WorldRect(desc.rectTransform, desc.textBounds);
        Rect buttonRect = WorldRect((RectTransform)button.transform);
        bool overlap = descRect.Overlaps(buttonRect) || textRect.Overlaps(buttonRect);
        Assert.IsFalse(labelOver, $"{step}버튼 라벨 넘침 \"{label.text}\" {label.textBounds.size.x:0}>{label.rectTransform.rect.width:0}");
        Assert.IsFalse(descOver, $"{step}설명 줄 넘침 \"{desc.text}\" {desc.textBounds.size.x:0}>{desc.rectTransform.rect.width:0}");
        Assert.IsFalse(overlap, $"{step}설명 줄이 버튼과 겹침 (설명 {descRect} · 글자 {textRect} · 버튼 {buttonRect})");

        rowTable.Append($"| {place} | {(button.interactable ? "켜짐" : "꺼짐 (회색)")} | {label.text} | {desc.text} | {order} | " +
                        $"라벨 넘침 {labelOver} · 설명 넘침 {descOver} (글자 폭 {desc.textBounds.size.x:0}/{desc.rectTransform.rect.width:0}) · 버튼과 겹침 {overlap} |\n");
    }

    /// <summary>RectTransform(또는 그 안 글자 테두리)의 화면 사각형</summary>
    private static Rect WorldRect(RectTransform rect, Bounds? local = null)
    {
        Vector3 min, max;
        if (local.HasValue)
        {
            min = rect.TransformPoint(local.Value.min);
            max = rect.TransformPoint(local.Value.max);
        }
        else
        {
            Vector3[] c = new Vector3[4];
            rect.GetWorldCorners(c);
            min = c[0];
            max = c[2];
        }
        return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
    }

    // ───── 도우미 ─────

    /// <summary>마지막 점 흰 테두리가 마지막 점 바로 뒤(아래)에 그려지는지 (위에 오면 점을 덮어 흰 원만 보인다)</summary>
    private static void AssertLastDotBorderBehind(Popup_OffsetMeasure popup, string step)
    {
        UnityEngine.UI.Image border = Get<UnityEngine.UI.Image>(popup, "barLastDotBorder");
        List<UnityEngine.UI.Image> dots = Get<List<UnityEngine.UI.Image>>(popup, "barDots");
        UnityEngine.UI.Image last = null;
        foreach (UnityEngine.UI.Image dot in dots)
            if (dot.gameObject.activeSelf && (last == null || dot.transform.GetSiblingIndex() > last.transform.GetSiblingIndex())) last = dot;
        Assert.IsNotNull(last, step + "막대 점 있음");
        Assert.IsTrue(border.gameObject.activeSelf, step + "마지막 점 테두리 보임");
        Assert.AreSame(border.transform.parent, last.transform.parent, step + "테두리와 점이 같은 부모");
        Assert.AreEqual(last.transform.GetSiblingIndex() - 1, border.transform.GetSiblingIndex(), step + "테두리는 마지막 점 바로 아래 (점을 덮지 않음)");
        Assert.Greater(border.rectTransform.rect.width, last.rectTransform.rect.width, step + "테두리가 점보다 큼");
        Assert.AreEqual(last.rectTransform.anchoredPosition, border.rectTransform.anchoredPosition, step + "같은 자리");
        Debug.Log($"{Log} 마지막 점 테두리: 점 순서 {last.transform.GetSiblingIndex()} · 테두리 순서 {border.transform.GetSiblingIndex()}, 크기 {last.rectTransform.rect.width}/{border.rectTransform.rect.width}");
    }

    /// <summary>패널 안 보이는 RectTransform이 패널 안에 있는지, 보이는 TMP 글자가 넘치지 않는지 (표 한 줄)</summary>
    private void CheckLayout(Popup_OffsetMeasure popup, string state)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform panel = popup.Panel;
        Vector3[] p = new Vector3[4];
        panel.GetWorldCorners(p);
        float scale = panel.lossyScale.x;
        List<string> outside = new List<string>();
        List<string> overflow = new List<string>();
        foreach (RectTransform rect in panel.GetComponentsInChildren<RectTransform>(false))
        {
            if (rect == panel || rect.name == "Img_Shadow" || rect.name == "Img_FocusRing" || rect.name == "Img_FocusRingInner") continue;
            if (rect.rect.width <= 0 || rect.rect.height <= 0) continue;
            Vector3[] c = new Vector3[4];
            rect.GetWorldCorners(c);
            float tol = 0.5f * scale;
            if (c[0].x < p[0].x - tol || c[2].x > p[2].x + tol || c[0].y < p[0].y - tol || c[2].y > p[2].y + tol) outside.Add(rect.name);
        }
        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(false))
        {
            text.ForceMeshUpdate();
            if (text.isTextOverflowing) overflow.Add($"{text.name}(\"{text.text}\")");
            // 글자 실제 폭이 칸보다 넓으면 넘침으로 본다 (넘침 허용 모드도 잡는다).
            // 레이아웃이 선호 폭으로 맞춘 칸은 글자 테두리와 1px 안팎 차이가 나므로 2px까지 봐준다
            else if (text.textInfo.characterCount > 0 && text.textBounds.size.x > text.rectTransform.rect.width + 2f) overflow.Add($"{text.name} 폭 {text.textBounds.size.x:0}>{text.rectTransform.rect.width:0}");
        }
        layoutTable.Append($"| {state} | {(outside.Count == 0 ? "예" : "아니오: " + string.Join(", ", outside))} | {(overflow.Count == 0 ? "없음" : string.Join(", ", overflow))} |\n");
        Assert.IsEmpty(outside, $"[{state}] 패널 밖: {string.Join(", ", outside)}");
        Assert.IsEmpty(overflow, $"[{state}] 글자 넘침: {string.Join(", ", overflow)}");
    }

    /// <summary>노트 하나짜리 테스트 플레이 (파일을 읽지 않고, 기록 · 마지막 배속을 저장하지 않는다)</summary>
    private static InGameEntryData CreateTestPlayEntry()
    {
        ChartData chart = new ChartData
        {
            version = GameConstants.Chart.CurrentVersion,
            songId = TestCharts.OfficialSongId,
            type = ChartData.TypeCustom,
            chartName = "오프셋 측정 확인",
            keyCount = GameConstants.Editor.LaneCount,
            level = 1,
            timingPoints = new List<TimingPointData> { new TimingPointData { beat = 0f, bpm = 150.61f } },
            notes = new List<NoteData> { new NoteData { beat = 64f, lane = 0, type = NoteData.TypeShort } }
        };
        return new InGameEntryData
        {
            songId = chart.songId,
            chartType = ChartType.Custom,
            mode = InGameMode.TestPlay,
            testPlay = new TestPlayData { songId = chart.songId, chart = chart, startBeat = 0f }
        };
    }
}
