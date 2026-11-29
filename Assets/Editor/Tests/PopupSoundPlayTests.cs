using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// 확인 팝업 · 설정 창 UI 효과음 PlayMode 확인 (11/29, EnterPlayMode 방식, 타이틀에서 연다 · 씬 이동 없음). 소리 횟수는 UiMovePlayCount · UiClickPlayCount 증가량.
/// - C1 확인 팝업: 열기 0 · ←→ 1 (끝 0) · 마우스 올림 1 · 취소(Enter) 클릭 1 · 닫힘 선택 복원 0 · ESC 클릭 1 · 위험 표시 확인 클릭 1 (콜백 1회) ·
///   설정 창 위에 연 확인 팝업 확인 클릭 1
/// - S1 설정 창: 열기(저장값 채우기) 0 · Tab 키 1 · 지금 탭 다시 클릭 0 · 다른 탭 클릭 1 · ↓ 항목 1 ·
///   효과음 슬라이더 값 1 (바뀐 음량으로 재생) · ◀ 1 · 0에서 ◀ 0 · 슬라이더 1초 끌기 = 0.08초 간격 이하로 안 남 ·
///   오프셋 ▶ 1 · 끝값 ▶ 0 · 드롭다운 열기 클릭 1 · 목록 안 ↓ 1 · 같은 값 0 · 다른 값 클릭 1 · ESC 닫기 클릭 1 · 닫힘 선택 복원 0
/// 음량 · 오프셋 · 화면은 처음 값으로 되돌린다 (닫을 때 PlayerData.json에 저장되므로).
/// </summary>
public class PopupSoundPlayTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    /// <summary>최소 간격(0.03초)을 넘기도록 동작 사이에 두는 시간</summary>
    private const float Gap = 0.05f;

    private SoundManager sound;
    private int move0;
    private int click0;

    [UnityTest]
    public IEnumerator C1_Confirm_MoveClick()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return LoadAndWait(GameConstants.Scenes.Title);
        sound = GameManager.Sound;
        EventSystem es = EventSystem.current;
        GameObject titleSelected = es.currentSelectedGameObject;
        Popup_Confirm confirm = GameManager.UI.Get<Popup_Confirm>();

        Mark();
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, false));
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(confirm.CancelButton.gameObject, es.currentSelectedGameObject, "첫 선택 = 취소");
        AssertSounds(0, 0, "확인 팝업 열기");

        Mark();
        Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
        Assert.AreEqual(confirm.ConfirmButton.gameObject, es.currentSelectedGameObject);
        Move(es, MoveDirection.Right); yield return WaitRealtime(Gap);
        Move(es, MoveDirection.Left); yield return WaitRealtime(Gap);
        Assert.AreEqual(confirm.CancelButton.gameObject, es.currentSelectedGameObject);
        AssertSounds(2, 0, "→ 확인 · 끝에서 → · ← 취소");

        Mark();
        Hover(es, confirm.ConfirmButton.gameObject); yield return WaitRealtime(Gap);
        Hover(es, confirm.ConfirmButton.gameObject); yield return WaitRealtime(Gap);
        AssertSounds(1, 0, "마우스 올림 (다른 버튼 1, 같은 버튼 0)");

        // 취소 Enter → 클릭 1, 닫힘 선택 복원 0
        es.SetSelectedGameObject(confirm.CancelButton.gameObject);
        yield return null;
        Mark();
        ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.IsFalse(GameManager.UI.HasOpenPopup);
        Assert.AreEqual(titleSelected, es.currentSelectedGameObject, "닫힘 뒤 타이틀 선택 복원");
        AssertSounds(0, 1, "취소 Enter");

        // ESC → 클릭 1
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, null, null, false));
        yield return WaitRealtime(Gap);
        Mark();
        GameManager.UI.TopPopup.OnCancelRequested();
        GameManager.UI.TopPopup?.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        AssertSounds(0, 1, "ESC 취소 (두 번 불러도 한 번)");

        // 위험 표시 확인 클릭 → 클릭 1, 콜백 1
        int confirmed = 0;
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.InGameExitMessage, GameConstants.Confirm.InGameExitLabel, () => confirmed++, null,
            GameConstants.Confirm.InGameExitIsDanger));
        yield return WaitRealtime(Gap);
        Assert.IsTrue(confirm.IsDanger);
        Mark();
        ExecuteEvents.Execute(confirm.ConfirmButton.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Assert.AreEqual(1, confirmed);
        AssertSounds(0, 1, "위험 확인 클릭");

        // 다른 팝업(설정 창) 위의 확인 팝업: 확인 Enter → 클릭 1 (닫힌 뒤 아래 팝업이 맨 위가 되어도 소리가 난다)
        Assert.IsTrue(GameManager.UI.OpenSettings());
        yield return WaitRealtime(Gap);
        Assert.IsTrue(GameManager.UI.Confirm(GameConstants.Confirm.OffsetRestart, GameConstants.Confirm.OffsetRestartLabel, () => confirmed++, null, false));
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        Mark();
        ExecuteEvents.Execute(confirm.ConfirmButton.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
        yield return WaitRealtime(Gap);
        Assert.AreEqual(2, confirmed);
        Assert.IsTrue(GameManager.UI.TopPopup is Popup_Settings, "아래 설정 창이 맨 위");
        AssertSounds(0, 1, "설정 창 위 확인 팝업 확인");
        GameManager.UI.TopPopup.OnCancelRequested();
        yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator S1_Settings_MoveClick()
    {
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return LoadAndWait(GameConstants.Scenes.Title);
        sound = GameManager.Sound;
        EventSystem es = EventSystem.current;
        Popup_Settings settings = GameManager.UI.Get<Popup_Settings>();
        float savedMaster = sound.MasterVolume, savedMusic = sound.MusicVolume, savedSfx = sound.SfxVolume;
        int savedOffset = GameManager.Settings.OffsetMs;

        try
        {
            // 열기: 저장값 채우기 · 첫 선택 소리 없음
            Mark();
            Assert.IsTrue(GameManager.UI.OpenSettings());
            yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
            AssertSounds(0, 0, "설정 창 열기");

            // 사운드 탭으로 (Tab 키 = ShowNextTab, 한 번에 1)
            for (int i = 0; i < 3 && settings.CurrentTab != SettingsTab.Sound; i++)
            {
                Mark();
                settings.ShowNextTab(); yield return WaitRealtime(Gap);
                AssertSounds(1, 0, "Tab 키 탭 전환");
            }
            Assert.AreEqual(SettingsTab.Sound, settings.CurrentTab);
            Mark();
            Btn(settings, "soundTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(0, 0, "지금 탭 다시 클릭");
            Btn(settings, "gameTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(1, 0, "다른 탭 클릭");
            Btn(settings, "soundTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);

            // ↓ 항목 이동 (탭 버튼 → 메인 음량 → 음악 음량)
            Mark();
            Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
            Move(es, MoveDirection.Down); yield return WaitRealtime(Gap);
            Assert.AreEqual(settings.MusicVolumeSlider.gameObject, es.currentSelectedGameObject);
            AssertSounds(2, 0, "↓ 항목 2번");

            // 효과음 음량: 값 50 → ◀ 45 → ◀ 40, 소리는 바뀐 음량으로
            Slider sfx = settings.SfxVolumeSlider;
            sfx.value = 60; yield return WaitRealtime(0.1f);
            Mark();
            sfx.value = 50; yield return WaitRealtime(0.1f);
            Assert.AreEqual(sound.MasterVolume * 0.5f, sound.SfxSourceVolume, 1e-4f, "효과음 50 적용 뒤 재생");
            Btn(settings, "sfxVolumeDownButton").onClick.Invoke(); yield return WaitRealtime(0.1f);
            Assert.AreEqual(sound.MasterVolume * 0.45f, sound.SfxSourceVolume, 1e-4f, "효과음 45");
            Btn(settings, "sfxVolumeDownButton").onClick.Invoke(); yield return WaitRealtime(0.1f);
            Assert.AreEqual(sound.MasterVolume * 0.40f, sound.SfxSourceVolume, 1e-4f, "효과음 40");
            AssertSounds(3, 0, "효과음 50 · ◀ · ◀");
            sfx.value = 0; yield return WaitRealtime(0.1f);
            Mark();
            Btn(settings, "sfxVolumeDownButton").onClick.Invoke(); yield return WaitRealtime(0.1f);
            AssertSounds(0, 0, "효과음 0에서 ◀ (안 바뀜)");
            sfx.value = 0; yield return WaitRealtime(0.1f);
            AssertSounds(0, 0, "같은 값 다시 넣기");

            // 슬라이더 1초 끌기 (매 프레임 값 바꿈): 0.08초 간격보다 잦지 않게
            Slider master = settings.MasterVolumeSlider;
            Mark();
            float start = Time.realtimeSinceStartup;
            int frames = 0;
            while (Time.realtimeSinceStartup - start < 1f)
            {
                master.value = 50 + (frames % 40);
                frames++;
                yield return null;
            }
            int dragSounds = sound.UiMovePlayCount - move0;
            Debug.Log($"[PopupSoundPlayTests] 슬라이더 1초 끌기: 값 변경 {frames}번, 이동 소리 {dragSounds}회");
            Assert.LessOrEqual(dragSounds, Mathf.FloorToInt(1f / GameConstants.Sound.UiSliderSfxMinInterval) + 1, "0.08초 간격 이하로 나지 않는다");
            Assert.GreaterOrEqual(dragSounds, 5, "끄는 동안 소리가 난다");

            // 게임 탭: 오프셋 ▶ 1, 끝값 ▶ 0
            Btn(settings, "gameTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            GameManager.Settings.OffsetMs = 0;
            Mark();
            Btn(settings, "offsetUpButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(1, 0, "오프셋 ▶");
            GameManager.Settings.OffsetMs = GameConstants.Settings.MaxOffsetMs;
            Mark();
            Btn(settings, "offsetUpButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(0, 0, "오프셋 끝값 ▶");
            Mark();
            Btn(settings, "measureOffsetButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            AssertSounds(0, 1, "오프셋 측정 버튼");

            // 화면 탭: 드롭다운 열기 클릭 1 · 목록 안 ↓ 1 · 같은 값 0 · 다른 값 1
            Btn(settings, "screenTabButton").onClick.Invoke(); yield return WaitRealtime(Gap);
            TMP_Dropdown mode = settings.WindowModeDropdown;
            int modeValue = mode.value;
            Mark();
            ExecuteEvents.Execute(mode.gameObject, Pointer(es), ExecuteEvents.pointerClickHandler);
            yield return WaitRealtime(0.3f);
            Assert.IsTrue(mode.IsExpanded, "목록 열림");
            AssertSounds(0, 1, "드롭다운 열기");
            Mark();
            GameObject before = es.currentSelectedGameObject;
            Move(es, modeValue == 0 ? MoveDirection.Down : MoveDirection.Up); yield return WaitRealtime(Gap);
            Assert.AreNotEqual(before, es.currentSelectedGameObject, "목록 안 이동");
            AssertSounds(1, 0, "목록 안 이동");
            mode.Hide();
            yield return WaitRealtime(0.3f);
            Mark();
            mode.value = modeValue; yield return WaitRealtime(Gap);
            AssertSounds(0, 0, "같은 값");
            mode.value = modeValue == 0 ? 1 : 0; yield return WaitRealtime(Gap);
            AssertSounds(0, 1, "다른 값 고르기");
            mode.value = modeValue; yield return WaitRealtime(Gap);

            // ESC 닫기: 클릭 1, 선택 복원 0
            Mark();
            GameManager.UI.TopPopup.OnCancelRequested();
            yield return WaitRealtime(GameConstants.UI.TransitionSeconds + 0.1f);
            Assert.IsFalse(GameManager.UI.HasOpenPopup);
            AssertSounds(0, 1, "ESC 닫기");
        }
        finally
        {
            sound.MasterVolume = savedMaster;
            sound.MusicVolume = savedMusic;
            sound.SfxVolume = savedSfx;
            GameManager.Settings.OffsetMs = savedOffset;
            if (PlayerDataManager.HasInstance) GameManager.PlayerData.Save();
        }
        yield return new ExitPlayMode();
    }

    // ───── 도우미 ─────

    private void Mark()
    {
        move0 = sound.UiMovePlayCount;
        click0 = sound.UiClickPlayCount;
    }

    private void AssertSounds(int move, int click, string what)
    {
        Assert.AreEqual(move, sound.UiMovePlayCount - move0, $"{what}: 이동 소리");
        Assert.AreEqual(click, sound.UiClickPlayCount - click0, $"{what}: 클릭 소리");
    }

    private static Button Btn(Popup_Settings settings, string field)
    {
        return (Button)typeof(Popup_Settings).GetField(field, Private).GetValue(settings);
    }

    private static void Move(EventSystem es, MoveDirection dir)
    {
        ExecuteEvents.Execute(es.currentSelectedGameObject, new AxisEventData(es) { moveDir = dir }, ExecuteEvents.moveHandler);
    }

    private static PointerEventData Pointer(EventSystem es) => new PointerEventData(es) { button = PointerEventData.InputButton.Left };

    private static void Hover(EventSystem es, GameObject target)
    {
        ExecuteEvents.Execute(target, Pointer(es), ExecuteEvents.pointerEnterHandler);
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
        Assert.IsTrue(GameManager.Scene.Load(sceneName, null), $"{sceneName} 불러오기 시작");
        while (GameManager.Scene.IsLoading || SceneManager.GetActiveScene().name != sceneName)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, $"{sceneName} 대기 시간 초과");
            yield return null;
        }
        yield return WaitRealtime(0.2f);
    }
}
