using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 어느 씬에서 플레이를 시작해도 첫 씬이 로드되기 전에
/// 전역 매니저 프리팹(Managers_DontDestroy)을 만들고 매니저를 정해진 순서로 초기화한다.
/// 매니저 Init 전에 프레임 설정(FrameRateRules.Apply: VSync 기본, 주사율 60Hz 미만이면 60프레임 목표)을 한 번 한다.
/// 첫 씬이 타이틀이면(부트 후 첫 타이틀 입장) 입장 연출을 켜는 진입 데이터(TitleEntryData)를 넘긴다 (11/30).
/// </summary>
public static class Bootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        GameManager.IsInitialized = false;
        FrameRateRules.Apply("게임 시작");

        GameObject prefab = Resources.Load<GameObject>(GameConstants.ResourcePaths.ManagersPrefab);

        if (prefab == null)
        {
            Debug.LogError($"[Bootstrapper] Resources/{GameConstants.ResourcePaths.ManagersPrefab} 프리팹이 없습니다. " +
                           "매니저가 자동 생성되며 인스펙터 값이 비어 있을 수 있습니다.");
        }
        else
        {
            GameObject root = Object.Instantiate(prefab);
            root.name = prefab.name;
            Object.DontDestroyOnLoad(root);
        }

        InitManagers();
    }

    private static void InitManagers()
    {
        Init(GameManager.Settings); // 설정 값 (다른 매니저·씬이 읽기 전에)
        Init(GameManager.Songs);  // 곡 목록 검사 (씬이 곡을 찾기 전에)
        Init(GameManager.Sound);  // 노래·효과음 준비
        Init(GameManager.PlayerData); // PlayerData.json 불러와 설정 적용 (SoundManager·SettingsManager 다음)
        Init(GameManager.UI);     // 오버레이 Canvas·공용 팝업·ESC (씬이 Canvas를 등록하기 전에)
        if (GameManager.UI != null && GameManager.UI.SongLoading != null) GameManager.UI.SongLoading.Init(); // 곡 로딩 오버레이 (숨김)
        if (GameManager.UI != null && GameManager.UI.Loading != null) GameManager.UI.Loading.Init();         // 일반 로딩 오버레이 (숨김)
        if (GameManager.UI != null && GameManager.UI.FadeLoading != null) GameManager.UI.FadeLoading.Init(); // 암전 로딩 오버레이 (숨김)
        Init(GameManager.Scene);  // 씬 전환 준비 (마지막)

        // 첫 씬이 타이틀이면 입장 연출을 재생하도록 진입 데이터를 넘긴다 (다른 씬에서 돌아올 때는 데이터가 없어 연출 없음)
        string firstScene = SceneManager.GetActiveScene().name;
        if (firstScene == GameConstants.Scenes.Title && GameManager.Scene != null)
            GameManager.Scene.SetFirstSceneData(new TitleEntryData { playIntro = true });

        GameManager.IsInitialized = true;
        Debug.Log("[Bootstrapper] 전역 매니저 초기화 완료");
    }

    private static void Init(IGameModule module)
    {
        module?.Init();
    }
}