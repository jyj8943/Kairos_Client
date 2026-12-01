using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// 설정 창 오프셋 측정 버튼 "준비 중" (12/1 데모 피드백) PlayMode 확인 (EnterPlayMode, 타이틀에서 설정 창을 연다).
/// GameConstants.Settings.MeasureOffsetAvailable = false일 때만 확인한다 (기능이 생기면 건너뜀).
/// - 꺼짐 · 라벨 "준비 중" · 바탕 / 글자 색 = UITheme 꺼진 버튼 색 (Button 틴트 흰색) · 글자 넘침 없음
/// - 마우스 올림 · 클릭 · Enter: 선택 · 소리 · 로그 · 팝업 변화 없음
/// - ↑↓ 이동 · 탭 전환 · 설정 창 다시 열기에서 선택이 꺼진 버튼에 가지 않음
/// </summary>
public class MeasureOffsetComingSoonPlayTests
{
    [UnityTest]
    public IEnumerator MO1_ComingSoon_DisabledGray_NoReaction()
    {
        if (Popup_Settings.IsMeasureOffsetAvailable) Assert.Ignore("오프셋 측정 기능이 켜져 있어 확인하지 않는다");

        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return LoadAndWait(GameConstants.Scenes.Title);
        EventSystem es = EventSystem.current;
        SoundManager sound = GameManager.Sound;
        UITheme theme = UITheme.Current;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        Button measure = settings.MeasureOffsetButton;
        StringBuilder log = new StringBuilder("[MeasureOffsetComingSoonTest] MO1\n| 항목 | 결과 |\n|---|---|\n");

        Assert.IsTrue(GameManager.UI.OpenSettings());
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Game; i++) { settings.ShowNextTab(); yield return null; }
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab);
        yield return null;

        // 꺼짐 · 라벨 · 색
        Assert.IsFalse(measure.interactable, "버튼 꺼짐");
        Assert.AreEqual(GameConstants.Settings.MeasureOffsetComingSoonLabel, settings.MeasureOffsetText.text, "라벨 = 준비 중");
        UIThemePaint.GetPopupButtonColors(theme, PopupButtonStyle.Disabled, out Color fill, out _, out Color label);
        Assert.AreEqual(theme.popupButtonDisabled, fill, "Disabled 스타일 바탕 = UITheme.popupButtonDisabled");
        Assert.AreEqual(theme.popupButtonDisabledText, label, "Disabled 스타일 글자 = UITheme.popupButtonDisabledText");
        Assert.AreEqual(fill, measure.image.color, "버튼 바탕 = 꺼진 회색");
        Assert.AreEqual(label, settings.MeasureOffsetText.color, "라벨 = 흐린 회색");
        Color tint = measure.image.canvasRenderer.GetColor();
        Assert.AreEqual(Color.white, tint, "Button 틴트가 회색을 바꾸지 않음 (disabledColor 흰색)");
        settings.MeasureOffsetText.ForceMeshUpdate();
        Assert.IsFalse(settings.MeasureOffsetText.isTextOverflowing, "\"준비 중\" 넘침 없음");
        log.Append($"| interactable | {measure.interactable} |\n| 라벨 | \"{settings.MeasureOffsetText.text}\" |\n");
        log.Append($"| 바탕 · 라벨 색 | {Hex(measure.image.color)} · {Hex(settings.MeasureOffsetText.color)} (UITheme {Hex(theme.popupButtonDisabled)} · {Hex(theme.popupButtonDisabledText)}), 틴트 {Hex(tint)} |\n");
        log.Append($"| isTextOverflowing | {settings.MeasureOffsetText.isTextOverflowing} |\n");

        // ↓ 순서: 게임 탭 → 판정 오프셋 → 크레딧 → 게임 탭 (꺼진 버튼을 지나지 않음)
        GameObject tabButton = es.currentSelectedGameObject;
        StringBuilder order = new StringBuilder(tabButton.name);
        for (int i = 0; i < 3; i++)
        {
            Move(es, MoveDirection.Down); yield return null;
            Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, "↓ 꺼진 버튼으로 가지 않음");
            order.Append(" → ").Append(es.currentSelectedGameObject.name);
        }
        Assert.AreEqual(tabButton, es.currentSelectedGameObject, "↓ 세 번이면 게임 탭으로 돌아옴 (항목 2개)");
        Move(es, MoveDirection.Down); yield return null;
        Move(es, MoveDirection.Down); yield return null;
        Assert.AreEqual(settings.CreditsButton.gameObject, es.currentSelectedGameObject);
        Move(es, MoveDirection.Up); yield return null;
        Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, "크레딧에서 ↑ = 판정 오프셋");
        order.Append(" | 크레딧 ↑ → ").Append(es.currentSelectedGameObject.name);
        log.Append($"| ↓ 순서 | {order} |\n");

        // 마우스 올림 · 클릭 · Enter: 반응 없음
        GameObject before = es.currentSelectedGameObject;
        int move0 = sound.UiMovePlayCount, click0 = sound.UiClickPlayCount;
        UIPopup top0 = GameManager.UI.TopPopup;
        int measureLogs = 0;
        void OnLog(string message, string stack, LogType type) { if (message.Contains("[Popup_Settings] 오프셋 측정")) measureLogs++; }
        Application.logMessageReceived += OnLog;
        PointerEventData pointer = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(measure.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
        yield return WaitRealtime(0.05f);
        ExecuteEvents.Execute(measure.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(0.05f);
        ExecuteEvents.Execute(measure.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(0.05f);
        Application.logMessageReceived -= OnLog;
        Assert.AreEqual(before, es.currentSelectedGameObject, "마우스 올림 · 클릭 · Enter로 선택이 바뀌지 않음");
        Assert.AreEqual(0, sound.UiMovePlayCount - move0, "이동 소리 없음");
        Assert.AreEqual(0, sound.UiClickPlayCount - click0, "클릭 소리 없음");
        Assert.AreEqual(0, measureLogs, "오프셋 측정 로그 없음");
        Assert.AreSame(top0, GameManager.UI.TopPopup, "새 팝업 없음");
        Assert.AreEqual(Color.white, measure.image.canvasRenderer.GetColor(), "올림 · 누름 강조 없음 (틴트 그대로)");
        log.Append($"| 마우스 올림 · 클릭 · Enter | 선택 {es.currentSelectedGameObject.name} 그대로, 소리 이동 {sound.UiMovePlayCount - move0} · 클릭 {sound.UiClickPlayCount - click0}, 측정 로그 {measureLogs}, 맨 위 팝업 {GameManager.UI.TopPopup.name} |\n");

        // 탭 전환 · 다시 열기: 선택은 탭 버튼, 꺼진 버튼 아님
        settings.ShowNextTab(); yield return null;
        settings.ShowNextTab(); yield return null;
        settings.ShowNextTab(); yield return null;
        Assert.AreEqual(SettingsTab.Game, settings.CurrentTab);
        Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, "탭 전환 뒤");
        settings.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsTrue(GameManager.UI.OpenSettings());
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreNotEqual(measure.gameObject, es.currentSelectedGameObject, "다시 열기 뒤");
        Assert.IsFalse(measure.interactable, "다시 열어도 꺼짐");
        Assert.AreEqual(theme.popupButtonDisabled, measure.image.color, "다시 열어도 회색");
        log.Append($"| 탭 전환 · 다시 열기 뒤 선택 | {es.currentSelectedGameObject.name} |\n");
        settings.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Debug.Log(log.ToString());
        yield return new ExitPlayMode();
    }

    private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

    private static void Move(EventSystem es, MoveDirection dir)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = dir }, ExecuteEvents.moveHandler);
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    private static IEnumerator LoadAndWait(string sceneName)
    {
        float deadline = TestSpeed.Deadline(20f);
        while (!GameManager.IsInitialized || GameManager.Scene.IsLoading)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "전역 매니저 대기 시간 초과");
            yield return null;
        }
        if (SceneManager.GetActiveScene().name != sceneName) Assert.IsTrue(GameManager.Scene.Load(sceneName, null), $"{sceneName} 불러오기 시작");
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName || GameManager.Scene.Current == null || !GameManager.Scene.Current.IsEntered)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{sceneName} 대기 시간 초과");
            yield return null;
        }
    }
}
