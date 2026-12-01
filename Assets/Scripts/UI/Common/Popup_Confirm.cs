using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 어디서든 쓰는 공용 확인 팝업 (기획서 3-7 ②). UIManager 오버레이 Canvas 아래에 두고, UIManager가 Init()을 호출한다.
/// - 호출하는 쪽은 GameManager.UI.Confirm(문구, 확인 버튼 이름, 확인 콜백, 취소 콜백, 위험 표시) 한 줄만 쓴다.
/// - 모양 (11/18 팝업 공통 톤): 폭 560, 위에서부터 "!" 원(44) → 문구(21 굵게, 1~3줄) → 보조 문구(15, 흐린 글자, 없으면 숨김) → 취소 · 확인 버튼 → 키 안내 줄.
///   패널(Img_Panel)은 VerticalLayoutGroup + ContentSizeFitter라 높이가 문구 줄 수에 맞춰 늘어난다.
/// - 위험 표시(isDanger, 나가기·삭제): 확인 버튼 = 위험 빨강 채움, 선택 링 = 빨강, "!" 원 = 빨강. 아니면 모두 포인트색(하늘색).
/// - 문구에 GameConstants.Confirm.SubSeparator가 있으면 그 뒤를 보조 문구로 쓴다.
/// - 처음 선택은 Btn_Cancel (Enter를 연타해도 실수로 진행되지 않게). ←→로 두 버튼을 오가고, Enter는 선택한 버튼, ESC는 취소.
/// - 바깥 클릭은 무시한다 (closeOnOutsideClick 꺼 둠).
/// - 버튼을 누르면 먼저 팝업을 닫고 콜백을 한 번만 부른다 (연타로 두 번 불리지 않는다).
/// - 이미 열려 있을 때 새 요청이 오면 무시하고 경고 로그를 남긴다.
/// - 알림 모드 (12/1, GameManager.UI.Alert → ShowAlert): 같은 팝업을 다시 쓴다. 취소 버튼을 숨기고 [확인] 하나(강조 하늘색, 처음 선택, 폭 240 가운데),
///   성공 알림이면 "!" 대신 하늘색 체크(Img_IconCheck), 폭 520, 키 안내 Enter 확인 · ESC 닫기. Enter · ESC · 클릭 모두 닫고 닫힘 콜백을 한 번 부른다.
///   확인 모드(Show)로 열면 원래 모양(폭 560 · 두 버튼 · "!" · ←→ 키 안내)으로 되돌린다.
/// - UI 효과음 (11/29): 두 버튼의 UIButtonSound가 버튼 사이 이동(키 · 마우스)에 이동 소리, 클릭 · Enter에 클릭 소리를 낸다. ESC 취소의 클릭 소리는 OnCancelRequested가 낸다.
///   열 때 첫 선택(Btn_Cancel) · 닫힘 뒤 선택 복원은 코드 선택이라 소리 없음. 위험 표시여도 같은 소리. SoundManager가 DontDestroy라 확인 뒤 씬이 바뀌어도 끊기지 않는다.
/// </summary>
public class Popup_Confirm : UIPopup
{
    [SerializeField] private TMP_Text messageText;
    [Tooltip("보조 문구 (Txt_SubMessage, 15 흐린 글자). 없으면 숨긴다")]
    [SerializeField] private TMP_Text subMessageText;
    [Tooltip("\"!\" 원 (Img_Icon, 포인트색 18% · 위험이면 빨강 16%)")]
    [SerializeField] private Image iconImage;
    [Tooltip("\"!\" 글자 (Img_Icon/Txt_Icon, 포인트색 · 위험이면 빨강)")]
    [SerializeField] private TMP_Text iconText;
    [Tooltip("알림 모드 성공 체크 (Img_Icon/Img_IconCheck, 포인트색). 평소에는 꺼 둔다")]
    [SerializeField] private Image iconCheckImage;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text cancelText;
    [Tooltip("취소 버튼 테두리 (Btn_Cancel/Img_Border, 구분선 색)")]
    [SerializeField] private Image cancelBorder;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text confirmText;
    [Tooltip("확인 버튼 테두리 (Btn_Confirm/Img_Border, 채움 버튼이라 숨김)")]
    [SerializeField] private Image confirmBorder;
    [Tooltip("높이를 문구에 맞출 패널 (Img_Panel)")]
    [SerializeField] private RectTransform panelRect;
    [Tooltip("아래 키 안내 줄 (←→ 선택 · Enter 결정 · ESC 취소)")]
    [SerializeField] private KeyGuideBar keyGuideBar;

    private Action onConfirm;
    private Action onCancel;
    private bool isAnswered;
    private bool isDanger;
    private bool isAlert;

    /// <summary>키 안내 줄이 알림 모드 내용이면 true (모드가 바뀔 때만 다시 만든다)</summary>
    private bool isAlertKeyGuide;

    /// <summary>지금 알림 모드 (확인용)</summary>
    public bool IsAlert => isAlert;

    /// <summary>알림 체크 아이콘 (확인용)</summary>
    public Image IconCheckImage => iconCheckImage;

    /// <summary>지금 위험 표시 (확인용)</summary>
    public bool IsDanger => isDanger;

    /// <summary>"!" 원 (확인용)</summary>
    public Image IconImage => iconImage;

    /// <summary>"!" 글자 (확인용)</summary>
    public TMP_Text IconText => iconText;

    /// <summary>확인 버튼 (확인용)</summary>
    public Button ConfirmButton => confirmButton;

    /// <summary>취소 버튼 (확인용)</summary>
    public Button CancelButton => cancelButton;

    /// <summary>문구 (확인용)</summary>
    public TMP_Text MessageText => messageText;

    /// <summary>보조 문구 (확인용)</summary>
    public TMP_Text SubMessageText => subMessageText;

    /// <summary>패널 (확인용)</summary>
    public RectTransform Panel => panelRect;

    /// <summary>
    /// 버튼 리스너와 ←→ 이동을 연결하고 닫힌 상태로 둔다.
    /// </summary>
    public void Init()
    {
        InitPopupTone();
        if (iconText != null) iconText.text = GameConstants.Confirm.IconText;
        InitKeyGuide(false);
        ApplyDanger(false);

        cancelButton.onClick.RemoveListener(OnClickCancel);
        cancelButton.onClick.AddListener(OnClickCancel);
        confirmButton.onClick.RemoveListener(OnClickConfirm);
        confirmButton.onClick.AddListener(OnClickConfirm);

        ApplyAlertMode(false, false);

        onConfirm = null;
        onCancel = null;
        isAnswered = true;
        HideImmediate();
    }

    /// <summary>
    /// 문구와 버튼 이름을 채우고 연다.
    /// </summary>
    /// <param name="isDanger">true면 확인 버튼·선택 링·"!" 원을 위험 빨강으로 (나가기·삭제)</param>
    /// <returns>열었으면 true. 이미 열려 있으면 false (새 요청은 무시)</returns>
    public bool Show(string message, string confirmLabel, string cancelLabel, Action onConfirm, Action onCancel, bool isDanger = false)
    {
        if (IsOpen)
        {
            Debug.LogWarning($"[Popup_Confirm] 이미 열려 있어 새 요청을 무시합니다: \"{message}\"", this);
            return false;
        }

        SplitMessage(message, out string body, out string sub);
        messageText.text = body;
        if (subMessageText != null)
        {
            subMessageText.text = sub;
            subMessageText.gameObject.SetActive(sub.Length > 0);
        }
        confirmText.text = confirmLabel;
        cancelText.text = cancelLabel;
        this.onConfirm = onConfirm;
        this.onCancel = onCancel;
        isAnswered = false;
        ApplyAlertMode(false, false);
        ApplyDanger(isDanger);

        Open();
        // 문구 줄 수에 맞춰 패널 높이를 바로 맞춘다 (ContentSizeFitter)
        if (panelRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
        Debug.Log($"[Popup_Confirm] 열림: \"{message.Replace("\n", " ")}\" (확인 버튼: {confirmLabel}{(isDanger ? ", 위험" : "")})", this);
        return true;
    }

    /// <summary>
    /// 알림 모드로 연다 (GameManager.UI.Alert): [확인] 하나. Enter · ESC · 클릭 모두 닫고 onClosed를 한 번 부른다.
    /// </summary>
    /// <param name="isSuccess">true면 "!" 대신 하늘색 체크 (완료 알림), false면 "!" (실패 알림)</param>
    /// <returns>열었으면 true. 이미 열려 있으면 false (새 요청은 무시)</returns>
    public bool ShowAlert(string message, string okLabel, Action onClosed, bool isSuccess)
    {
        if (IsOpen)
        {
            Debug.LogWarning($"[Popup_Confirm] 이미 열려 있어 알림을 무시합니다: \"{message}\"", this);
            return false;
        }

        SplitMessage(message, out string body, out string sub);
        messageText.text = body;
        if (subMessageText != null)
        {
            subMessageText.text = sub;
            subMessageText.gameObject.SetActive(sub.Length > 0);
        }
        confirmText.text = okLabel;
        onConfirm = onClosed;
        onCancel = onClosed;
        isAnswered = false;
        ApplyDanger(false);
        ApplyAlertMode(true, isSuccess);

        Open();
        // 취소 버튼이 숨어 있으므로 처음 선택은 [확인]
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
        if (panelRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
        Debug.Log($"[Popup_Confirm] 알림 열림: \"{message.Replace("\n", " ")}\" ({(isSuccess ? "완료" : "실패")})", this);
        return true;
    }

    /// <summary>
    /// 본문 글꼴(21 굵게)로 잰 한 줄 폭 (TMP GetPreferredValues). 채보 이름 말줄임(TextEllipsisRules)에 쓴다.
    /// </summary>
    public float MeasureMessageWidth(string text)
    {
        return messageText != null ? messageText.GetPreferredValues(text ?? string.Empty).x : 0f;
    }

    /// <summary>
    /// 확인 모드 / 알림 모드 모양: 취소 버튼 · 버튼 사이 이동 · 패널 폭 · 확인 버튼 폭(가운데) · "!" / 체크 · 키 안내.
    /// </summary>
    private void ApplyAlertMode(bool alert, bool success)
    {
        isAlert = alert;
        cancelButton.gameObject.SetActive(!alert);
        cancelButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = confirmButton };
        confirmButton.navigation = alert
            ? new Navigation { mode = Navigation.Mode.None }
            : new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancelButton };

        float width = alert ? GameConstants.Confirm.AlertWidth : GameConstants.Confirm.Width;
        if (panelRect != null) panelRect.sizeDelta = new Vector2(width, panelRect.sizeDelta.y);

        // 확인 버튼 하나일 때는 버튼 줄 좌우 여백으로 폭 240을 가운데에 둔다
        HorizontalLayoutGroup buttons = confirmButton.transform.parent != null ? confirmButton.transform.parent.GetComponent<HorizontalLayoutGroup>() : null;
        VerticalLayoutGroup panelLayout = panelRect != null ? panelRect.GetComponent<VerticalLayoutGroup>() : null;
        if (buttons != null)
        {
            int side = 0;
            if (alert && panelLayout != null)
                side = Mathf.Max(0, Mathf.RoundToInt((width - panelLayout.padding.horizontal - GameConstants.Confirm.AlertButtonWidth) / 2f));
            buttons.padding = new RectOffset(side, side, buttons.padding.top, buttons.padding.bottom);
        }

        bool check = alert && success && iconCheckImage != null;
        if (iconText != null) iconText.gameObject.SetActive(!check);
        if (iconCheckImage != null)
        {
            iconCheckImage.gameObject.SetActive(check);
            iconCheckImage.color = UITheme.Current.accent;
        }
        InitKeyGuide(alert);
    }

    /// <summary>키 안내 줄: 확인 = ←→ 선택 · Enter 결정 · ESC 취소, 알림 = Enter 확인 · ESC 닫기. 모드가 바뀔 때만 다시 만든다</summary>
    private void InitKeyGuide(bool alert)
    {
        if (keyGuideBar == null || (keyGuideBar.ItemCount > 0 && isAlertKeyGuide == alert)) return;
        isAlertKeyGuide = alert;
        keyGuideBar.Init(alert
            ? new List<KeyGuideEntry>
            {
                new KeyGuideEntry(GameConstants.KeyGuide.AlertConfirm, KeyGuideKey.Fixed(GameConstants.KeyGuide.EnterKey)),
                new KeyGuideEntry(GameConstants.KeyGuide.AlertClose, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey))
            }
            : new List<KeyGuideEntry>
            {
                new KeyGuideEntry(GameConstants.KeyGuide.ConfirmSelect, KeyGuideKey.Fixed(GameConstants.KeyGuide.LeftRightKeys)),
                new KeyGuideEntry(GameConstants.KeyGuide.ConfirmDecide, KeyGuideKey.Fixed(GameConstants.KeyGuide.EnterKey)),
                new KeyGuideEntry(GameConstants.KeyGuide.ConfirmCancel, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey))
            });
    }

    /// <summary>
    /// 문구를 본문과 보조 문구로 나눈다 (순수 함수). SubSeparator가 없으면 전부 본문, 보조 문구는 빈 문자열.
    /// 여러 개면 마지막 SubSeparator에서 나눈다 (본문에 들어가는 채보 이름에 '|'가 있어도 보조 문구가 앞당겨지지 않게, 12/1).
    /// </summary>
    public static void SplitMessage(string message, out string body, out string sub)
    {
        message = message ?? string.Empty;
        int index = message.LastIndexOf(GameConstants.Confirm.SubSeparator);
        if (index < 0)
        {
            body = message;
            sub = string.Empty;
            return;
        }
        body = message.Substring(0, index).TrimEnd();
        sub = message.Substring(index + 1).Trim();
    }

    /// <summary>
    /// 위험 표시에 맞춰 칠한다: 취소 = 기본 버튼, 확인 = 강조(하늘색) 또는 위험(빨강), "!" 원·선택 링도 같은 색.
    /// </summary>
    private void ApplyDanger(bool danger)
    {
        isDanger = danger;
        UITheme theme = UITheme.Current;
        UIThemePaint.PopupButton(cancelButton.targetGraphic, cancelBorder, cancelText, PopupButtonStyle.Normal);
        UIThemePaint.PopupButton(confirmButton.targetGraphic, confirmBorder, confirmText, danger ? PopupButtonStyle.Danger : PopupButtonStyle.Accent);

        if (iconImage != null) iconImage.color = danger ? theme.DangerSelectedBackground : theme.SelectedBackground;
        if (iconText != null) iconText.color = theme.AccentOrDanger(danger);
        if (messageText != null) messageText.color = theme.textPrimary;
        if (subMessageText != null) subMessageText.color = theme.textMuted;

        UIPopupSelect cancelSelect = cancelButton.GetComponent<UIPopupSelect>();
        if (cancelSelect != null) cancelSelect.SetDanger(false);
        UIPopupSelect confirmSelect = confirmButton.GetComponent<UIPopupSelect>();
        if (confirmSelect != null) confirmSelect.SetDanger(danger);
    }

    /// <summary>ESC = 취소. 클릭 소리는 여기서 낸다 (확인 · 취소 버튼의 클릭 소리는 버튼의 UIButtonSound가 낸다)</summary>
    public override void OnCancelRequested()
    {
        if (!isAnswered && IsOpen && SoundManager.HasInstance) GameManager.Sound.PlayUiClick();
        Answer(false);
    }

    private void OnDestroy()
    {
        if (cancelButton != null) cancelButton.onClick.RemoveListener(OnClickCancel);
        if (confirmButton != null) confirmButton.onClick.RemoveListener(OnClickConfirm);
    }

    private void OnClickCancel()
    {
        Answer(false);
    }

    private void OnClickConfirm()
    {
        Answer(true);
    }

    /// <summary>
    /// 한 번만 답한다: 먼저 닫고 콜백을 부른다.
    /// </summary>
    private void Answer(bool confirmed)
    {
        if (isAnswered || !IsOpen) return;

        isAnswered = true;
        Action callback = confirmed ? onConfirm : onCancel;
        onConfirm = null;
        onCancel = null;

        Close();
        Debug.Log($"[Popup_Confirm] {(confirmed ? "확인" : "취소")}", this);
        callback?.Invoke();
    }
}
