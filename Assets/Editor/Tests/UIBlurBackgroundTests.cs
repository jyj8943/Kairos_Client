using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 흐린 배경 (UIBlurBackground, 기획서 3-3 ⑨) EditMode 확인.
/// - 같은 입력이면 다시 처리하지 않는다
/// - RenderTexture는 처음 만든 3장(결과 2 + 중간 1)을 계속 다시 쓴다
/// - 처음·instant는 페이드 없이 앞 RawImage만, 입력이 바뀌면 앞·뒤를 섞는다 (앞 = 새 결과, 뒤 = 이전 결과)
/// - 16:9가 아닌 입력은 가운데를 잘라 맞춘다 (GetCrop)
/// </summary>
public class UIBlurBackgroundTests
{
    private GameObject root;
    private Texture2D textureA;
    private Texture2D textureB;

    [TearDown]
    public void TearDown()
    {
        UIBlurBackground.ScreenOverride = null;
        if (root != null) Object.DestroyImmediate(root);
        if (textureA != null) Object.DestroyImmediate(textureA);
        if (textureB != null) Object.DestroyImmediate(textureB);
    }

    private UIBlurBackground Create()
    {
        root = new GameObject("Background", typeof(RectTransform));
        GameObject back = new GameObject("Img_BackgroundBack", typeof(RectTransform), typeof(RawImage));
        back.transform.SetParent(root.transform, false);
        GameObject front = new GameObject("Img_BackgroundFront", typeof(RectTransform), typeof(RawImage));
        front.transform.SetParent(root.transform, false);

        UIBlurBackground blur = front.AddComponent<UIBlurBackground>();
        SerializedObject so = new SerializedObject(blur);
        so.FindProperty("blurMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/UIBlur.mat");
        so.FindProperty("backImage").objectReferenceValue = back.GetComponent<RawImage>();
        so.ApplyModifiedPropertiesWithoutUndo();

        textureA = new Texture2D(64, 36);
        textureB = new Texture2D(32, 32);
        return blur;
    }

    [Test]
    public void SameSource_NotProcessedAgain_TexturesReused()
    {
        UIBlurBackground blur = Create();
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/UIBlur.mat"), "블러 머티리얼 에셋");

        blur.SetSource(textureA, true);
        Assert.AreEqual(1, blur.ProcessCount);
        Assert.AreEqual(3, blur.CreatedTextureCount, "결과 2장 + 중간 1장");
        Assert.IsTrue(blur.FrontImage.texture is RenderTexture);
        Assert.AreEqual(new Vector2Int(480, 270), blur.ResultSize, "1920×1080의 1/4");
        Assert.AreEqual(480, blur.FrontImage.texture.width);
        Assert.AreEqual(1f, blur.FrontImage.color.a, 1e-4f, "처음은 페이드 없이 바로");
        Assert.IsFalse(blur.BackImage.enabled);

        blur.SetSource(textureA, false);
        blur.SetSource(textureA, true);
        Assert.AreEqual(1, blur.ProcessCount, "같은 입력은 다시 처리하지 않음");

        Texture firstResult = blur.FrontImage.texture;
        blur.SetSource(textureB, false);
        Assert.AreEqual(2, blur.ProcessCount);
        Assert.AreEqual(3, blur.CreatedTextureCount, "RenderTexture를 새로 만들지 않음");
        Assert.IsTrue(blur.IsFading, "입력이 바뀌면 크로스페이드");
        Assert.AreNotSame(firstResult, blur.FrontImage.texture, "새 결과는 다른 한 장에");
        Assert.AreSame(firstResult, blur.BackImage.texture, "뒤에는 이전 결과");
        Assert.IsTrue(blur.BackImage.enabled);
        Assert.AreEqual(0f, blur.FrontImage.color.a, 1e-4f, "새 결과는 0에서 시작");

        blur.SetSource(textureA, true);
        Assert.AreEqual(3, blur.ProcessCount);
        Assert.AreEqual(3, blur.CreatedTextureCount, "번갈아 다시 씀");
        Assert.AreSame(firstResult, blur.FrontImage.texture, "결과 2장을 번갈아 쓴다");
        Assert.IsFalse(blur.IsFading, "instant는 페이드 없음");
        Assert.IsFalse(blur.BackImage.enabled);
    }

    [Test]
    public void GetCrop_CentersToTargetAspect()
    {
        float target = 16f / 9f;
        UIBlurBackground.GetCrop(target, target, out Vector2 scale, out Vector2 offset);
        Assert.AreEqual(Vector2.one, scale);
        Assert.AreEqual(Vector2.zero, offset);

        // 정사각 앨범: 세로를 9/16만 쓰고 가운데
        UIBlurBackground.GetCrop(1f, target, out scale, out offset);
        Assert.AreEqual(1f, scale.x, 1e-5f);
        Assert.AreEqual(0.5625f, scale.y, 1e-5f);
        Assert.AreEqual(0.21875f, offset.y, 1e-5f);

        // 더 넓은 입력: 가로를 잘라 가운데
        UIBlurBackground.GetCrop(32f / 9f, target, out scale, out offset);
        Assert.AreEqual(0.5f, scale.x, 1e-5f);
        Assert.AreEqual(0.25f, offset.x, 1e-5f);
        Assert.AreEqual(1f, scale.y, 1e-5f);
    }

    [Test]
    public void ColorGrade_UsesRuntimeCopy_AssetUnchanged()
    {
        UIBlurBackground blur = Create();
        Material asset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/UIBlur.mat");
        float assetSaturation = asset.GetFloat("_Saturation");
        float assetBrightness = asset.GetFloat("_Brightness");

        blur.SetColorGrade(0.45f, 1.2f);
        Assert.AreEqual(new Vector2(0.45f, 1.2f), blur.ColorGrade);
        blur.SetSource(textureA, true);
        Assert.AreEqual(1, blur.ProcessCount);
        Assert.AreEqual(assetSaturation, asset.GetFloat("_Saturation"), 1e-6f, "에셋 머티리얼 채도는 그대로 (실행용 사본에 넣는다)");
        Assert.AreEqual(assetBrightness, asset.GetFloat("_Brightness"), 1e-6f, "에셋 머티리얼 밝기는 그대로");
        Assert.AreEqual(3, asset.shader.passCount, "가로 · 세로 · 세로+색 보정 패스");
    }

    [Test]
    public void GetReprocessReason_Rules()
    {
        UIBlurBackground.ScreenState a = new UIBlurBackground.ScreenState(1920, 1080, FullScreenMode.FullScreenWindow);
        UIBlurBackground.ScreenState sizeChanged = new UIBlurBackground.ScreenState(1280, 720, FullScreenMode.FullScreenWindow);
        UIBlurBackground.ScreenState modeChanged = new UIBlurBackground.ScreenState(1920, 1080, FullScreenMode.ExclusiveFullScreen);

        Assert.AreEqual(UIBlurBackground.ReprocessReason.None, UIBlurBackground.GetReprocessReason(false, false, a, sizeChanged), "결과가 없으면 할 일 없음");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.None, UIBlurBackground.GetReprocessReason(true, true, a, a), "그대로면 다시 처리 안 함");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.TextureLost, UIBlurBackground.GetReprocessReason(true, false, a, a), "RT가 없으면 손실");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.TextureLost, UIBlurBackground.GetReprocessReason(true, false, a, sizeChanged), "손실이 화면 변화보다 먼저");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.ScreenChanged, UIBlurBackground.GetReprocessReason(true, true, a, sizeChanged), "크기 변화");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.ScreenChanged, UIBlurBackground.GetReprocessReason(true, true, a, modeChanged), "창 모드 변화");
    }

    [Test]
    public void SameSource_LostOrScreenChanged_ReprocessedOnce()
    {
        UIBlurBackground blur = Create();
        UIBlurBackground.ScreenOverride = new UIBlurBackground.ScreenState(1920, 1080, FullScreenMode.FullScreenWindow);
        blur.SetSource(textureA, true);
        Assert.AreEqual(1, blur.ProcessCount, "[처음] 한 번 처리");

        // 내용 손실 흉내: 결과 RT 해제
        blur.FrontResult.Release();
        Assert.AreEqual(UIBlurBackground.ReprocessReason.TextureLost, blur.PendingReprocessReason, "[손실] 판단");
        blur.SetSource(textureA, true);
        Assert.AreEqual(2, blur.ProcessCount, "[손실] 같은 입력이어도 다시 처리");
        Assert.IsTrue(blur.FrontResult.IsCreated(), "[손실] RT 다시 만듦");
        Assert.AreEqual(3, blur.CreatedTextureCount, "[손실] 새 RT 객체를 만들지 않고 다시 Create");
        Assert.AreEqual(1, blur.ReprocessCount);
        Assert.AreEqual(UIBlurBackground.ReprocessReason.TextureLost, blur.LastReprocessReason);
        blur.SetSource(textureA, true);
        blur.SetSource(textureA, true);
        Assert.AreEqual(2, blur.ProcessCount, "[손실] 다시 처리는 한 번만");

        // 화면 변화 흉내 (Screen.SetResolution · 전체 화면 전환)
        UIBlurBackground.ScreenOverride = new UIBlurBackground.ScreenState(1920, 1080, FullScreenMode.ExclusiveFullScreen);
        Assert.AreEqual(UIBlurBackground.ReprocessReason.ScreenChanged, blur.PendingReprocessReason, "[화면] 판단");
        blur.SetSource(textureA, false);
        Assert.AreEqual(3, blur.ProcessCount, "[화면] 다시 처리");
        Assert.IsFalse(blur.IsFading, "[화면] 다시 처리는 페이드 없이");
        Assert.AreEqual(1f, blur.FrontImage.color.a, 1e-4f);
        blur.SetSource(textureA, false);
        Assert.IsFalse(blur.ReprocessIfNeeded(), "[화면] 이미 처리했으면 필요 없음");
        Assert.AreEqual(3, blur.ProcessCount, "[화면] 다시 처리는 한 번만");
        Assert.AreEqual(UIBlurBackground.ReprocessReason.None, blur.PendingReprocessReason);

        // 강제 다시 처리 (곡 로딩 Open)
        blur.ProcessAgain();
        Assert.AreEqual(4, blur.ProcessCount, "[강제] ProcessAgain");
        Assert.AreEqual(2, blur.ReprocessCount, "[강제] 손실 다시 처리 횟수에는 안 셈");
    }

    [Test]
    public void CaptureResult_NotReprocessedFromSetSource()
    {
        UIBlurBackground blur = Create();
        UIBlurBackground.ScreenOverride = new UIBlurBackground.ScreenState(1920, 1080, FullScreenMode.FullScreenWindow);
        blur.ProcessNow(textureA, false);
        Assert.AreEqual(1, blur.ProcessCount);
        blur.FrontResult.Release();
        Assert.IsFalse(blur.ReprocessIfNeeded(), "화면 캡처 결과는 입력도 날아갔을 수 있어 다시 처리하지 않음");
        Assert.AreEqual(1, blur.ProcessCount);
    }

    [Test]
    public void NullSource_ShowsBlack_NoProcess()
    {
        UIBlurBackground blur = Create();
        blur.SetSource((Texture)null, true);
        Assert.AreEqual(0, blur.ProcessCount);
        Assert.AreEqual(0, blur.CreatedTextureCount);
        Assert.IsNull(blur.FrontImage.texture);
    }
}
