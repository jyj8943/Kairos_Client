using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면 UI. TitleScene이 Init()을 호출한다.
/// - 버튼 OnClick은 인스펙터가 아니라 Init()에서 코드로 연결한다.
/// - 플레이 → 곡 선택, 에디터 → 곡 선택 나만의 채보 탭 (기획서 3-1, 11/18), 설정 → 공용 설정 창(GameManager.UI.OpenSettings), 종료 → 확인 팝업 → 게임 종료 (Unity 에디터에서는 플레이 모드 종료).
/// - 키보드 이동(↑↓, Enter)은 EventSystem이 맡는다. ESC(TitleScene.OnBack)는 종료 확인 팝업을 연다 (RequestQuit).
/// - 선택은 클릭 · ↑↓로만 바뀐다. 마우스를 올리기만 해서는 선택 · 강조 · 이동 소리가 바뀌지 않는다 (메뉴 버튼에 UISelectOnHover를 붙이지 않음, 곡 선택 채보 목록과 같게, 12/3).
/// - 아래쪽 키 안내 줄(KeyGuideBar): ↑↓ 이동 · Enter 선택 · ESC 종료.
/// - 메뉴 버튼은 한글 + 영문 작은 글씨(GameConstants.Title), 선택된 버튼만 UISelectHighlight로 강조한다 (기획서 3-2, 11/17 개편).
/// - 입장 연출 (11/30, 와이어프레임 22_Title_Intro): 부트 후 첫 입장에서만 (TitleScene이 진입 데이터로 정해 PrepareIntro · PlayIntro).
///   시계는 타이틀 BGM 재생 위치, 계산은 TitleIntroRules. 위치는 "처음 anchoredPosition + 오프셋", 알파는 요소마다 CanvasGroup, 배경은 localScale.
///   메뉴 버튼은 Menu(VerticalLayoutGroup) 아래 빈 칸(PlaySlot · EditorSlot · SettingsSlot · QuitSlot, 레이아웃 없음) 안에 있어 버튼을 옮겨도 레이아웃이 덮어쓰지 않는다.
///   선택 강조(Img_SelectBar)는 버튼 아래라 버튼 CanvasGroup과 같이 나타난다. 연출 중 아무 버튼 입력(InputSystem.onAnyButtonPress)은 끝 상태로 건너뛰기만 한다.
/// </summary>
public class Canvas_Title : UIBase
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button editorButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Tooltip("씬 이동을 시작하면 한 번에 막을 메뉴 버튼 (Btn_Play, Btn_Editor, Btn_Settings, Btn_Quit)")]
    [SerializeField] private Button[] menuButtons;

    [Tooltip("화면 아래쪽 키 안내 줄 (KeyGuideBar 프리팹)")]
    [SerializeField] private KeyGuideBar keyGuideBar;

    [Tooltip("로고 \"KAIROS\" (Txt_Logo). 글자 간격은 GameConstants.Title.LogoCharacterSpacing")]
    [SerializeField] private TMP_Text logoText;

    [Tooltip("메뉴 영문 작은 글씨 (Txt_PlayEn, Txt_EditorEn, Txt_SettingsEn, Txt_QuitEn)")]
    [SerializeField] private TMP_Text playEnText;
    [SerializeField] private TMP_Text editorEnText;
    [SerializeField] private TMP_Text settingsEnText;
    [SerializeField] private TMP_Text quitEnText;

    [Tooltip("메뉴 버튼 선택 강조 (Btn_Play, Btn_Editor, Btn_Settings, Btn_Quit의 UISelectHighlight)")]
    [SerializeField] private UISelectHighlight[] menuHighlights;

    [Header("입장 연출 (11/30)")]
    [Tooltip("배경 일러스트 (Img_Background). 크기는 localScale로 바꾼다")]
    [SerializeField] private RectTransform backgroundRect;
    [Tooltip("로고 밑줄 (Img_LogoLine). 로고와 같이 나타난다")]
    [SerializeField] private RectTransform logoLine;
    [Tooltip("맨 앞 검정 덮개 (Img_IntroBlack, 색은 UITheme.titleIntroBlack · 레이캐스트 끔). 평소에는 알파 0")]
    [SerializeField] private Image introBlack;
    [Tooltip("버전 표시 (Txt_Version). 키 안내 줄과 같이 나타난다. 글자는 Init에서 Application.version으로 채운다 (GameConstants.Title.VersionFormat)")]
    [SerializeField] private RectTransform versionRect;

    private bool isLeaving;

    /// <summary>
    /// 버튼 리스너와 키 안내 줄을 연결하고, 메뉴 글자와 선택 강조를 맞춘다.
    /// </summary>
    public void Init()
    {
        isLeaving = false;
        RemoveListeners();
        playButton.onClick.AddListener(OnClickPlay);
        editorButton.onClick.AddListener(OnClickEditor);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnClickSettings);
        else Debug.LogWarning("[Canvas_Title] settingsButton이 연결되지 않았습니다.", this);
        quitButton.onClick.AddListener(OnClickQuit);
        InitKeyGuide();
        InitMenuTexts();
        InitVersionText();
        SyncHighlights();
        InitIntroParts();
    }

    /// <summary>로고 글자 간격과 메뉴 영문 글자 (GameConstants.Title)</summary>
    private void InitMenuTexts()
    {
        if (logoText != null) logoText.characterSpacing = GameConstants.Title.LogoCharacterSpacing;
        SetEnText(playEnText, GameConstants.Title.PlayEn);
        SetEnText(editorEnText, GameConstants.Title.EditorEn);
        SetEnText(settingsEnText, GameConstants.Title.SettingsEn);
        SetEnText(quitEnText, GameConstants.Title.QuitEn);
    }

    /// <summary>
    /// 버전 표시(Txt_Version) 글자를 Player Settings의 Version(Application.version)으로 채운다 (GameConstants.Title.VersionFormat).
    /// 씬에는 버전 숫자를 적지 않는다. 입장 연출의 알파 · 위치는 versionRect(CanvasGroup)가 그대로 맡는다.
    /// </summary>
    private void InitVersionText()
    {
        TMP_Text text = versionRect != null ? versionRect.GetComponent<TMP_Text>() : null;
        if (text == null)
        {
            Debug.LogWarning("[Canvas_Title] 버전 표시(Txt_Version)의 TMP_Text를 찾지 못했습니다.", this);
            return;
        }
        text.text = string.Format(GameConstants.Title.VersionFormat, Application.version);
    }

    /// <summary>버전 표시 글자 (확인용, 없으면 빈 글자)</summary>
    public string VersionText
    {
        get
        {
            TMP_Text text = versionRect != null ? versionRect.GetComponent<TMP_Text>() : null;
            return text != null ? text.text : string.Empty;
        }
    }

    private void SetEnText(TMP_Text text, string value)
    {
        if (text == null)
        {
            Debug.LogWarning($"[Canvas_Title] 영문 메뉴 글자({value})가 연결되지 않았습니다.", this);
            return;
        }
        text.text = value;
        text.characterSpacing = GameConstants.Title.MenuEnCharacterSpacing;
    }

    /// <summary>
    /// 선택 강조를 EventSystem의 지금 선택에 맞춘다. 처음 선택(Btn_Play)은 EventSystem First Selected가 정하고,
    /// 그 뒤 선택이 바뀌면 각 UISelectHighlight가 스스로 따라간다.
    /// </summary>
    private void SyncHighlights()
    {
        if (menuHighlights == null) return;
        foreach (UISelectHighlight highlight in menuHighlights)
        {
            if (highlight != null) highlight.Sync();
        }
    }

    /// <summary>메뉴 버튼 선택 강조 (확인용)</summary>
    public IReadOnlyList<UISelectHighlight> MenuHighlights => menuHighlights;

    /// <summary>키 안내 줄: ↑↓ 이동 · Enter 선택 · ESC 종료 (모두 UI 맵 키라 고정 글자)</summary>
    private void InitKeyGuide()
    {
        if (keyGuideBar == null)
        {
            Debug.LogWarning("[Canvas_Title] keyGuideBar가 연결되지 않았습니다.", this);
            return;
        }

        keyGuideBar.Init(new List<KeyGuideEntry>
        {
            new KeyGuideEntry(GameConstants.KeyGuide.Move, KeyGuideKey.Fixed(GameConstants.KeyGuide.UpDownKeys)),
            new KeyGuideEntry(GameConstants.KeyGuide.Select, KeyGuideKey.Fixed(GameConstants.KeyGuide.EnterKey)),
            new KeyGuideEntry(GameConstants.KeyGuide.Quit, KeyGuideKey.Fixed(GameConstants.KeyGuide.EscKey))
        });
    }

    /// <summary>키 안내 줄 (확인용)</summary>
    public KeyGuideBar KeyGuide => keyGuideBar;

    /// <summary>
    /// ESC (TitleScene.OnBack): 종료 확인 팝업을 연다. 씬을 떠나는 중이면 무시한다.
    /// 다른 팝업이 열려 있으면 UIManager가 그 팝업을 먼저 처리하므로 여기까지 오지 않는다.
    /// </summary>
    public void RequestQuit()
    {
        if (isLeaving) return;
        OnClickQuit();
    }

    private void OnDestroy()
    {
        RemoveListeners();
        StopIntroInput();
    }

    // ───── 입장 연출 (11/30) ─────

    /// <summary>연출에서 움직이는 요소 하나 (CanvasGroup 알파 · 처음 위치)</summary>
    private struct IntroPart
    {
        public RectTransform Rect;
        public CanvasGroup Group;
        public Vector2 BasePosition;
    }

    private enum IntroState
    {
        /// <summary>연출 없음 · 끝남 (끝 상태)</summary>
        None,
        /// <summary>Init에서 0초 상태로 두고 PlayIntro를 기다림</summary>
        Pending,
        /// <summary>재생 중</summary>
        Playing
    }

    private IntroPart logoPart, logoLinePart, blackPart, keyGuidePart, versionPart;
    private readonly IntroPart[] buttonParts = new IntroPart[TitleIntroRules.ButtonCount];
    private Vector3 backgroundBaseScale = Vector3.one;
    private IntroState introState = IntroState.None;
    private double introTime;
    private double introStartRealtime;
    private bool introUsesBgm;
    private int introSkippedFrame = -1;
    private bool isInputHeld;
    private bool savedNavigation = true;
    private IDisposable anyButtonListener;

    /// <summary>입장 연출을 재생 중이면 true (메뉴 조작을 받지 않는다)</summary>
    public bool IsIntroPlaying => introState == IntroState.Playing;

    /// <summary>입장 연출을 OnEnter에서 시작할 차례면 true</summary>
    public bool IsIntroPending => introState == IntroState.Pending;

    /// <summary>지금 연출 시간 (초, BGM 위치 기준. 끝났거나 없으면 마지막 값)</summary>
    public double IntroTime => introTime;

    /// <summary>연출 시계가 타이틀 BGM 위치면 true (BGM이 없어 unscaled 시간으로 대신 재면 false, 확인용)</summary>
    public bool IntroUsesBgm => introUsesBgm;

    /// <summary>메뉴 조작을 막고 있으면 true (연출 중 · 건너뛴 그 프레임, 확인용)</summary>
    public bool IsIntroInputHeld => isInputHeld;

    /// <summary>요소 값 (확인용): 검정 · 로고 · 버튼 i · 키 안내 · 버전의 CanvasGroup, 배경 크기</summary>
    public CanvasGroup IntroBlackGroup => blackPart.Group;
    public CanvasGroup LogoGroup => logoPart.Group;
    public CanvasGroup LogoLineGroup => logoLinePart.Group;
    public CanvasGroup KeyGuideGroup => keyGuidePart.Group;
    public CanvasGroup VersionGroup => versionPart.Group;
    public CanvasGroup ButtonGroup(int index) => buttonParts[index].Group;
    public RectTransform ButtonRect(int index) => buttonParts[index].Rect;
    public Vector2 ButtonBasePosition(int index) => buttonParts[index].BasePosition;
    public RectTransform LogoRect => logoPart.Rect;
    public Vector2 LogoBasePosition => logoPart.BasePosition;
    public RectTransform KeyGuideRect => keyGuidePart.Rect;
    public Vector2 KeyGuideBasePosition => keyGuidePart.BasePosition;
    public Vector3 BackgroundScale => backgroundRect != null ? backgroundRect.localScale : Vector3.one;

    /// <summary>
    /// 연출 요소의 CanvasGroup을 마련하고 처음 위치를 기억한 뒤 끝 상태(연출 없는 처음 상태)로 둔다.
    /// 메뉴 버튼은 VerticalLayoutGroup(Menu) 바로 아래가 아니라 레이아웃이 없는 빈 칸(PlaySlot 등) 안에 있어, 버튼 자신의 anchoredPosition을 옮겨도 레이아웃이 덮어쓰지 않는다.
    /// </summary>
    private void InitIntroParts()
    {
        UITheme theme = UITheme.Current;
        if (introBlack != null)
        {
            introBlack.color = theme.titleIntroBlack;
            introBlack.raycastTarget = false;
        }

        logoPart = MakePart(logoText != null ? logoText.rectTransform : null);
        logoLinePart = MakePart(logoLine);
        blackPart = MakePart(introBlack != null ? introBlack.rectTransform : null);
        keyGuidePart = MakePart(keyGuideBar != null ? (RectTransform)keyGuideBar.transform : null);
        versionPart = MakePart(versionRect);
        Button[] buttons = { playButton, editorButton, settingsButton, quitButton };
        for (int i = 0; i < buttonParts.Length; i++)
            buttonParts[i] = MakePart(buttons[i] != null ? (RectTransform)buttons[i].transform : null);
        if (backgroundRect != null) backgroundBaseScale = backgroundRect.localScale;

        introState = IntroState.None;
        introSkippedFrame = -1;
        ApplyIntroEnd();
    }

    private static IntroPart MakePart(RectTransform rect)
    {
        if (rect == null) return default;
        CanvasGroup group = rect.GetComponent<CanvasGroup>();
        if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
        return new IntroPart { Rect = rect, Group = group, BasePosition = rect.anchoredPosition };
    }

    /// <summary>
    /// 입장 연출을 준비한다 (TitleScene.Init). play면 0초 상태(검정 · 요소 숨김)로 두고 OnEnter의 PlayIntro를 기다린다. 아니면 끝 상태 그대로.
    /// </summary>
    public void PrepareIntro(bool play)
    {
        if (!play)
        {
            introState = IntroState.None;
            ApplyIntroEnd();
            return;
        }
        introState = IntroState.Pending;
        introTime = 0;
        ApplyIntro(0);
        SetMenuRaycasts(false);
    }

    /// <summary>
    /// 입장 연출을 시작한다 (TitleScene.OnEnter, PlayBgm 뒤). 시계는 타이틀 BGM 재생 위치 (BGM이 없으면 경고 후 unscaled 시간).
    /// 끝날 때까지 메뉴 이동 · Enter(EventSystem 전달 끔) · 마우스(버튼 레이캐스트 끔)를 받지 않고, 아무 버튼 입력은 건너뛰기로만 쓴다.
    /// </summary>
    public void PlayIntro()
    {
        if (introState != IntroState.Pending) return;
        introState = IntroState.Playing;
        introStartRealtime = Time.realtimeSinceStartupAsDouble;
        introTime = 0;
        SoundManager sound = SoundManager.HasInstance ? GameManager.Sound : null;
        introUsesBgm = sound != null && sound.TitleBgmClip != null && sound.BgmClip == sound.TitleBgmClip;
        if (!introUsesBgm) Debug.LogWarning("[Canvas_Title] 타이틀 BGM이 재생 중이 아니라 입장 연출을 unscaled 시간으로 잽니다.", this);

        HoldInput(true);
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && playButton != null) eventSystem.SetSelectedGameObject(playButton.gameObject); // 코드 선택이라 이동 소리 없음 (버튼과 함께 숨김)
        anyButtonListener?.Dispose();
        anyButtonListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPress);
        Debug.Log($"[Canvas_Title] 입장 연출 시작 (시계: {(introUsesBgm ? "타이틀 BGM 위치" : "unscaled 시간")}, 끝 {TitleIntroRules.EndTime:0.000}초)", this);
        StepIntro();
    }

    /// <summary>
    /// 연출 중이면 끝 상태로 건너뛰고 true (그 입력은 메뉴에 쓰지 않는다). 건너뛴 그 프레임의 다른 입력도 true.
    /// 메뉴 조작은 다음 프레임부터, 건너뛰기에 쓴 키 · 마우스 버튼을 뗀 뒤에 받는다 (그 프레임의 Submit · Cancel, 누르고 있는 ↓가 메뉴로 가지 않게). 소리는 내지 않는다.
    /// </summary>
    public bool TryConsumeIntroSkip()
    {
        if (introSkippedFrame == Time.frameCount) return true;
        if (introState != IntroState.Playing) return false;
        introSkippedFrame = Time.frameCount;
        Debug.Log($"[Canvas_Title] 입장 연출 건너뜀: {introTime:0.000}초에 끝 상태로", this);
        FinishIntro(false);
        return true;
    }

    /// <summary>씬을 떠날 때 (TitleScene.OnExit): 연출 중이면 끝 상태로 두고 입력 구독 · 막기를 바로 푼다</summary>
    public void StopIntro()
    {
        if (introState == IntroState.Playing) FinishIntro(true);
        introState = IntroState.None;
        StopIntroInput();
        if (isInputHeld) HoldInput(false);
    }

    private void Update()
    {
        if (introState == IntroState.Playing) StepIntro();
        else if (isInputHeld && introState == IntroState.None && Time.frameCount > introSkippedFrame && !IsAnyButtonHeld()) HoldInput(false);
    }

    /// <summary>
    /// 건너뛰기에 쓴 키 · 마우스 버튼을 아직 누르고 있으면 true. 누른 채로 메뉴 조작을 열면 그 키(↓ 등)가 메뉴 이동으로 이어지므로, 뗄 때까지 막아 둔다.
    /// </summary>
    private static bool IsAnyButtonHeld()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.isPressed) return true;
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.enabled && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed)) return true;
        return false;
    }

    private void StepIntro()
    {
        double fallback = Time.realtimeSinceStartupAsDouble - introStartRealtime;
        bool hasBgm = introUsesBgm && SoundManager.HasInstance && GameManager.Sound.BgmClip == GameManager.Sound.TitleBgmClip;
        introTime = TitleIntroRules.NextTime(introTime, hasBgm, hasBgm ? GameManager.Sound.BgmPosition : 0, fallback);
        ApplyIntro(introTime);
        if (TitleIntroRules.IsOver(introTime))
        {
            Debug.Log($"[Canvas_Title] 입장 연출 끝: {introTime:0.000}초", this);
            FinishIntro(true);
        }
    }

    /// <summary>끝 상태를 적용하고 Btn_Play를 선택한다. releaseNow면 메뉴 조작을 바로, 아니면 다음 프레임에 연다 (건너뛰기)</summary>
    private void FinishIntro(bool releaseNow)
    {
        introState = IntroState.None;
        StopIntroInput();
        ApplyIntroEnd();
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null && playButton != null) eventSystem.SetSelectedGameObject(playButton.gameObject);
        if (releaseNow) HoldInput(false);
    }

    private void OnAnyButtonPress(InputControl control)
    {
        TryConsumeIntroSkip();
    }

    private void StopIntroInput()
    {
        anyButtonListener?.Dispose();
        anyButtonListener = null;
    }

    /// <summary>메뉴 조작을 막거나 연다: EventSystem 방향키 · Enter 전달(sendNavigationEvents, UI 맵은 그대로)과 버튼 마우스 레이캐스트</summary>
    private void HoldInput(bool hold)
    {
        if (hold == isInputHeld) return;
        isInputHeld = hold;
        EventSystem eventSystem = EventSystem.current;
        if (hold)
        {
            savedNavigation = eventSystem == null || eventSystem.sendNavigationEvents;
            if (eventSystem != null) eventSystem.sendNavigationEvents = false;
        }
        else if (eventSystem != null)
        {
            eventSystem.sendNavigationEvents = savedNavigation;
        }
        SetMenuRaycasts(!hold);
    }

    private void SetMenuRaycasts(bool on)
    {
        foreach (IntroPart part in buttonParts)
        {
            if (part.Group == null) continue;
            part.Group.blocksRaycasts = on;
            part.Group.interactable = true; // 끄면 버튼이 비활성 색으로 바뀐다 (보이는 동안 막기는 레이캐스트 · 전달 끄기로)
        }
    }

    /// <summary>끝 상태: 처음 값 그대로 (오프셋 0 · 크기 1 · 알파 1, 검정 0)</summary>
    private void ApplyIntroEnd()
    {
        ApplyIntro(TitleIntroRules.EndTime + 1.0);
        SetMenuRaycasts(true);
    }

    /// <summary>시각 t(초)의 값을 요소에 옮긴다 (TitleIntroRules)</summary>
    private void ApplyIntro(double t)
    {
        SetPart(blackPart, TitleIntroRules.BlackAlpha(t), Vector2.zero);
        if (backgroundRect != null) backgroundRect.localScale = backgroundBaseScale * TitleIntroRules.BackgroundScale(t);
        float logoAlpha = TitleIntroRules.LogoAlpha(t);
        Vector2 logoOffset = TitleIntroRules.LogoOffset(t);
        SetPart(logoPart, logoAlpha, logoOffset);
        SetPart(logoLinePart, logoAlpha, logoOffset);
        for (int i = 0; i < buttonParts.Length; i++) SetPart(buttonParts[i], TitleIntroRules.ButtonAlpha(i, t), TitleIntroRules.ButtonOffset(i, t));
        float keyAlpha = TitleIntroRules.KeyGuideAlpha(t);
        Vector2 keyOffset = TitleIntroRules.KeyGuideOffset(t);
        SetPart(keyGuidePart, keyAlpha, keyOffset);
        SetPart(versionPart, keyAlpha, keyOffset);
    }

    private static void SetPart(IntroPart part, float alpha, Vector2 offset)
    {
        if (part.Rect == null) return;
        part.Group.alpha = alpha;
        part.Rect.anchoredPosition = part.BasePosition + offset;
    }

    private void RemoveListeners()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OnClickPlay);
        if (editorButton != null) editorButton.onClick.RemoveListener(OnClickEditor);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OnClickSettings);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnClickQuit);
    }

    /// <summary>
    /// 곡 선택을 공식 채보 탭으로 연다 (마지막 선택의 공식 칸: 마지막으로 플레이한 공식 곡·난이도, 기획서 2-4 11/18). 로드를 시작했으면 메뉴 버튼을 막아 중복 실행을 막는다.
    /// </summary>
    private void OnClickPlay()
    {
        if (GameManager.Scene.LoadWithLoading(GameConstants.Scenes.SongSelect, new SongSelectEntryData { chartType = ChartType.Official }))
            BeginLeave();
    }

    /// <summary>
    /// 곡 선택으로 로드를 시작한 프레임에 부른다: 메뉴 버튼을 막고, 타이틀 BGM을 Bgm.LeaveFadeOut(0.3초)으로 줄이기 시작한다
    /// (결과 · 곡 선택에서 떠날 때와 같게, 로딩 화면 동안 BGM이 남지 않게). TitleScene.OnExit의 StopBgm(FadeOut)은 안전장치.
    /// </summary>
    private void BeginLeave()
    {
        SetMenuInteractable(false);
        if (!SoundManager.HasInstance) return;
        GameManager.Sound.StopBgm(GameConstants.Bgm.LeaveFadeOut);
        Debug.Log($"[Canvas_Title] 타이틀 BGM 줄이기 시작 ({GameConstants.Bgm.LeaveFadeOut}초, 프레임 {Time.frameCount})", this);
    }

    /// <summary>
    /// 설정 창을 연다. 씬을 옮기지 않으므로 메뉴 버튼은 그대로 둔다 (설정 창이 열린 동안은 팝업이 뒤 화면 조작을 막는다).
    /// </summary>
    private void OnClickSettings()
    {
        GameManager.UI.OpenSettings();
    }

    /// <summary>
    /// 곡 선택을 나만의 채보 탭으로 연다 (마지막 선택의 나만의 채보 칸: 채보 · 없으면 그 곡의 + 줄 · 칸이 비었으면 첫 줄, 기획서 2-4 11/18). 로드를 시작했으면 메뉴 버튼을 막아 중복 실행을 막는다.
    /// </summary>
    private void OnClickEditor()
    {
        if (GameManager.Scene.LoadWithLoading(GameConstants.Scenes.SongSelect, new SongSelectEntryData { chartType = ChartType.Custom }))
            BeginLeave();
    }

    /// <summary>
    /// 확인 팝업을 띄우고, 확인하면 게임을 끝낸다.
    /// </summary>
    private void OnClickQuit()
    {
        GameManager.UI.Confirm(GameConstants.Confirm.QuitMessage, GameConstants.Confirm.QuitLabel, Quit, null, GameConstants.Confirm.QuitIsDanger);
    }

    /// <summary>
    /// 게임을 끝낸다. Unity 에디터에서는 플레이 모드를 끝낸다.
    /// </summary>
    private void Quit()
    {
        Debug.Log("[Canvas_Title] 게임 종료");
        SetMenuInteractable(false);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetMenuInteractable(bool interactable)
    {
        isLeaving = !interactable;
        foreach (Button button in menuButtons)
        {
            if (button != null) button.interactable = interactable;
        }
    }
}
