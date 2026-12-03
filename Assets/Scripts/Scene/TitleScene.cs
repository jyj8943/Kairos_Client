using System.Collections;
using UnityEngine;

/// <summary>
/// 타이틀 씬 진입점. TitleScene.unity 루트의 "TitleScene" 오브젝트에 붙인다.
/// - 타이틀 BGM: OnEnter에서 PlayBgm. 곡 선택으로 로드를 시작한 프레임에 Canvas_Title이 StopBgm(Bgm.LeaveFadeOut 0.3초)으로 줄이기 시작하고 (12/3),
///   OnExit의 StopBgm(FadeOut)은 안전장치 (이미 줄이는 중이면 짧은 쪽 유지).
/// - 입장 연출 (11/30): 진입 데이터 TitleEntryData.playIntro가 true일 때만 (부트 후 첫 입장, Bootstrapper가 넘김). 데이터가 없으면(다른 씬에서 돌아옴) 연출 없이 끝 상태.
///   Init에서 0초 상태를 만들고 OnEnter(PlayBgm 뒤)에서 시작한다. 연출 중 ESC(OnBack)는 건너뛰기만 한다.
/// </summary>
public class TitleScene : SceneBase
{
    [SerializeField] private Canvas_Title canvasTitle;

#if UNITY_EDITOR
    /// <summary>
    /// 테스트 전용 (Unity 에디터): true면 첫 입장이어도 입장 연출 없이 끝 상태로 시작한다 (타이틀에 들를 때마다 약 6초 늘지 않게).
    /// TestSpeedRunCallback이 테스트 실행 동안 켜고, 입장 연출 테스트만 끈다.
    /// </summary>
    public static bool SkipTitleIntroForTests;
#endif

    private static bool IsIntroSkippedForTests
    {
        get
        {
#if UNITY_EDITOR
            return SkipTitleIntroForTests;
#else
            return false;
#endif
        }
    }

    /// <summary>타이틀 화면 (확인용)</summary>
    public Canvas_Title Canvas => canvasTitle;

    /// <summary>
    /// 타이틀 씬 초기화. 타이틀 화면 UI(Canvas_Title)를 초기화하고, 진입 데이터로 입장 연출 여부를 정한다.
    /// </summary>
    protected override IEnumerator Init()
    {
        Debug.Log("[TitleScene] Init");
        TitleEntryData data = GameManager.Scene.TakeSceneData<TitleEntryData>();

        if (canvasTitle == null)
        {
            Debug.LogError("[TitleScene] canvasTitle이 연결되지 않았습니다.", this);
            yield break;
        }

        canvasTitle.Init();
        bool playIntro = data != null && data.playIntro && !IsIntroSkippedForTests;
        canvasTitle.PrepareIntro(playIntro);
        Debug.Log($"[TitleScene] 입장 연출 {(playIntro ? "재생" : "없음")} (진입 데이터 {(data != null ? $"playIntro={data.playIntro}" : "없음")})", this);
    }

    /// <summary>
    /// 초기화가 끝난 뒤 호출된다. 타이틀 BGM을 재생하고, 준비된 입장 연출을 시작한다 (연출 시계 = BGM 위치).
    /// </summary>
    protected override void OnEnter()
    {
        Debug.Log("[TitleScene] OnEnter");
        // 타이틀 BGM (같은 곡이 이미 재생 중이면 그대로 이어진다)
        GameManager.Sound.PlayBgm(GameManager.Sound.TitleBgmClip, GameConstants.Bgm.FadeIn);
        if (canvasTitle != null && canvasTitle.IsIntroPending) canvasTitle.PlayIntro();
    }

    /// <summary>
    /// 씬을 떠날 때(로딩 화면이 다 덮은 뒤) 입장 연출의 입력 구독을 끊는다. 타이틀 BGM은 누른 순간 이미 줄이는 중이면 그대로 이어지고, 아니면 여기서 줄인다 (안전장치).
    /// </summary>
    public override void OnExit()
    {
        if (canvasTitle != null) canvasTitle.StopIntro();
        GameManager.Sound.StopBgm(GameConstants.Bgm.FadeOut);
    }

    /// <summary>
    /// ESC (팝업이 없을 때 UIManager가 부름): 입장 연출 중이면 건너뛰기만 하고, 아니면 게임 종료 확인 팝업을 연다.
    /// </summary>
    public override void OnBack()
    {
        if (canvasTitle == null) return;
        if (canvasTitle.TryConsumeIntroSkip()) return;
        canvasTitle.RequestQuit();
    }
}
