/// <summary>
/// 타이틀 씬으로 넘기는 데이터 (11/30). GameManager.Scene 씬 데이터로 넘기고 TitleScene Init에서 TakeSceneData로 받는다.
/// 부트 후 첫 타이틀 입장에서만 Bootstrapper가 playIntro = true로 넘긴다. 데이터가 없으면(다른 씬에서 돌아옴) 입장 연출 없이 끝 상태로 시작한다.
/// </summary>
public class TitleEntryData
{
    /// <summary>입장 연출을 재생하면 true (부트 후 첫 입장)</summary>
    public bool playIntro;
}
