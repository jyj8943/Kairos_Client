using NUnit.Framework;
using UnityEngine.EventSystems;

/// <summary>
/// UI 버튼 효과음 규칙 EditMode 확인 (11/29, 순수 함수).
/// - 사용자 선택(키 내비게이션 AxisEventData · 포인터 PointerEventData)에만 이동 소리, 코드 선택(BaseEventData · null)은 소리 없음
/// - 로딩 중 · 팝업에 막힌 버튼은 이동 소리 없음
/// - 클릭 소리는 interactable이고 팝업에 막히지 않았을 때만
/// - 같은 UI 효과음 최소 간격 (GameConstants.Sound.UiSfxMinInterval)
/// </summary>
public class UIButtonSoundTests
{
    [Test]
    public void B1_UserSelectionOnly()
    {
        Assert.IsTrue(UIButtonSound.IsUserSelection(new AxisEventData(null)), "↑↓ 키 내비게이션");
        Assert.IsTrue(UIButtonSound.IsUserSelection(new PointerEventData(null)), "마우스를 올려 선택");
        Assert.IsFalse(UIButtonSound.IsUserSelection(new BaseEventData(null)), "코드 선택 (SetSelectedGameObject)");
        Assert.IsFalse(UIButtonSound.IsUserSelection(null));
    }

    [Test]
    public void B2_MoveBlockedByLoadingOrPopup()
    {
        var axis = new AxisEventData(null);
        Assert.IsTrue(UIButtonSound.ShouldPlayMove(axis, false, false));
        Assert.IsFalse(UIButtonSound.ShouldPlayMove(axis, true, false), "로딩 중");
        Assert.IsFalse(UIButtonSound.ShouldPlayMove(axis, false, true), "팝업에 막힌 뒤 화면 버튼");
        Assert.IsFalse(UIButtonSound.ShouldPlayMove(new BaseEventData(null), false, false), "코드 선택");

        // 마우스로 눌러 바뀐 선택: 클릭 소리 버튼이면 이동 0 (뗄 때 클릭 하나), 클릭 소리를 끈 버튼 · 입력칸은 이동 1. 올리기만 한 선택은 그대로 1
        PointerEventData press = new PointerEventData(null) { eligibleForClick = true };
        PointerEventData hover = new PointerEventData(null) { eligibleForClick = false };
        Assert.IsTrue(UIButtonSound.IsPressSelection(press));
        Assert.IsFalse(UIButtonSound.IsPressSelection(hover));
        Assert.IsFalse(UIButtonSound.IsPressSelection(new AxisEventData(null)));
        Assert.IsFalse(UIButtonSound.ShouldPlayMove(press, false, false, true), "눌러 선택 · 클릭 소리 버튼");
        Assert.IsTrue(UIButtonSound.ShouldPlayMove(press, false, false, false), "눌러 선택 · 클릭 소리 없는 버튼");
        Assert.IsTrue(UIButtonSound.ShouldPlayMove(hover, false, false, true), "올려 선택 (UISelectOnHover)");
        Assert.IsTrue(UIButtonSound.ShouldPlayMove(new AxisEventData(null), false, false, true), "↑↓");
    }

    [Test]
    public void B3_ClickNeedsInteractableAndNoPopup()
    {
        Assert.IsTrue(UIButtonSound.ShouldPlayClick(true, false));
        Assert.IsFalse(UIButtonSound.ShouldPlayClick(false, false), "interactable 아님");
        Assert.IsFalse(UIButtonSound.ShouldPlayClick(true, true), "팝업에 막힘");
    }

    [Test]
    public void B4_MinInterval()
    {
        float min = GameConstants.Sound.UiSfxMinInterval;
        Assert.AreEqual(0.03f, min, 1e-6f);
        Assert.IsTrue(SoundManager.CanPlayUiSfx(float.NegativeInfinity, 0f, min), "처음은 낸다");
        Assert.IsFalse(SoundManager.CanPlayUiSfx(1f, 1f, min), "같은 순간");
        Assert.IsFalse(SoundManager.CanPlayUiSfx(1f, 1.02f, min), "0.02초 뒤");
        Assert.IsTrue(SoundManager.CanPlayUiSfx(1f, 1.031f, min), "0.03초 넘게 뒤");
        Assert.IsTrue(SoundManager.CanPlayUiSfx(1f, 1.5f, min));
    }
}
