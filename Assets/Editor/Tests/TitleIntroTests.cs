using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 타이틀 입장 연출 계산 (TitleIntroRules, 11/30) EditMode 확인.
/// 마디 시각 · 반 박 · 요소별 시작 시각 · OutCubic 경계 · 시각별 알파 · 오프셋 · 배경 크기 · IsOver · 시계(NextTime).
/// </summary>
public class TitleIntroTests
{
    /// <summary>와이어프레임 표의 숫자와 계산값 허용 차 (표는 BPM 122.5를 소수 둘째 자리로 적은 값이라 최대 약 0.02초 다르다)</summary>
    private const float TableTolerance = 0.02f;

    [Test]
    public void BarTimes_HalfBeat()
    {
        Assert.AreEqual(0.86f, TitleIntroRules.BarStart(1), 1e-5f, "1마디 = 첫 박");
        Assert.AreEqual(2.81f, TitleIntroRules.BarStart(2), TableTolerance, "2마디");
        Assert.AreEqual(4.76f, TitleIntroRules.BarStart(3), TableTolerance, "3마디");
        Assert.AreEqual(6.72f, TitleIntroRules.BarStart(4), TableTolerance, "4마디");
        Assert.AreEqual(0.245f, TitleIntroRules.HalfBeat, 0.001f, "반 박");
        Assert.AreEqual(4 * 60f / 122.5f, TitleIntroRules.BarStart(3) - TitleIntroRules.BarStart(2), 1e-5f, "한 마디 = 4박");
        Debug.Log($"[TitleIntroTest] 마디 {TitleIntroRules.BarStart(1):0.000} / {TitleIntroRules.BarStart(2):0.000} / {TitleIntroRules.BarStart(3):0.000} / {TitleIntroRules.BarStart(4):0.000}, 반 박 {TitleIntroRules.HalfBeat:0.0000}");
    }

    [Test]
    public void ElementStartTimes()
    {
        Assert.AreEqual(TitleIntroRules.BarStart(2), TitleIntroRules.LogoStart, 1e-6f, "로고 = 2마디");
        float[] table = { 4.76f, 5.01f, 5.25f, 5.50f };
        for (int i = 0; i < TitleIntroRules.ButtonCount; i++)
        {
            Assert.AreEqual(TitleIntroRules.BarStart(3) + TitleIntroRules.HalfBeat * i, TitleIntroRules.ButtonStart(i), 1e-5f, $"버튼 {i}");
            Assert.AreEqual(table[i], TitleIntroRules.ButtonStart(i), TableTolerance, $"버튼 {i} 표 시각");
        }
        Assert.AreEqual(TitleIntroRules.BarStart(3) + TitleIntroRules.HalfBeat * 4, TitleIntroRules.KeyGuideStart, 1e-5f, "키 안내 = 3마디 + 반 박 × 4");
        Assert.AreEqual(5.74f, TitleIntroRules.KeyGuideStart, TableTolerance);
        Assert.AreEqual(TitleIntroRules.KeyGuideStart + 0.35f, TitleIntroRules.EndTime, 1e-5f, "끝 = 키 안내 + 0.35초");
    }

    [Test]
    public void OutCubic_Boundaries()
    {
        Assert.AreEqual(0f, TitleIntroRules.OutCubic(0f));
        Assert.AreEqual(1f, TitleIntroRules.OutCubic(1f));
        Assert.AreEqual(0.875f, TitleIntroRules.OutCubic(0.5f), 1e-6f, "1 − 0.5³");
        Assert.AreEqual(0f, TitleIntroRules.OutCubic(-1f), "0 아래는 0");
        Assert.AreEqual(1f, TitleIntroRules.OutCubic(2f), "1 위는 1");
        Assert.AreEqual(0f, TitleIntroRules.Progress(1.0, 2f, 0.5f), "시작 전 0");
        Assert.AreEqual(0.5f, TitleIntroRules.Progress(2.25, 2f, 0.5f), 1e-6f);
        Assert.AreEqual(1f, TitleIntroRules.Progress(9.0, 2f, 0.5f), "끝 뒤 1");
        Assert.AreEqual(1f, TitleIntroRules.Progress(2.0, 2f, 0f), "길이 0은 시작부터 1");
    }

    [Test]
    public void Background_FadeAndScale()
    {
        Assert.AreEqual(1f, TitleIntroRules.BlackAlpha(0), "처음 검정");
        Assert.AreEqual(0.5f, TitleIntroRules.BlackAlpha(0.4), 1e-6f, "0.4초 절반 (직선)");
        Assert.AreEqual(0f, TitleIntroRules.BlackAlpha(0.8), "0.8초 끝");
        Assert.AreEqual(1.04f, TitleIntroRules.BackgroundScale(0), 1e-6f, "처음 1.04");
        float mid = TitleIntroRules.BackgroundScale(TitleIntroRules.LogoStart * 0.5);
        Assert.AreEqual(1.04f - 0.04f * 0.875f, mid, 1e-5f, "절반 시각 = OutCubic 0.875");
        Assert.AreEqual(1f, TitleIntroRules.BackgroundScale(TitleIntroRules.LogoStart), 1e-6f, "2마디에 1.0");
        Assert.AreEqual(1f, TitleIntroRules.BackgroundScale(100), 1e-6f);
    }

    [Test]
    public void Logo_AlphaOffset()
    {
        float s = TitleIntroRules.LogoStart;
        Assert.AreEqual(0f, TitleIntroRules.LogoAlpha(s - 0.01), "시작 전 0");
        Assert.AreEqual(new Vector2(0f, -14f), TitleIntroRules.LogoOffset(s - 0.01), "시작 전 아래 14px");
        Assert.Greater(TitleIntroRules.LogoAlpha(s + 0.01), 0f, "시작 직후 0을 넘음");
        Assert.AreEqual(1f, TitleIntroRules.LogoAlpha(s + 0.55), "0.55초 뒤 1");
        Assert.AreEqual(Vector2.zero, TitleIntroRules.LogoOffset(s + 0.55), "제자리");
    }

    [Test]
    public void Buttons_KeyGuide_AlphaOffset()
    {
        for (int i = 0; i < TitleIntroRules.ButtonCount; i++)
        {
            float s = TitleIntroRules.ButtonStart(i);
            Assert.AreEqual(0f, TitleIntroRules.ButtonAlpha(i, s - 0.001), $"버튼 {i} 시작 전 0");
            Assert.AreEqual(new Vector2(-30f, -24f), TitleIntroRules.ButtonOffset(i, s - 0.001), $"버튼 {i} 왼쪽 30 · 아래 24");
            Assert.Greater(TitleIntroRules.ButtonAlpha(i, s + 0.001), 0f);
            Assert.AreEqual(0.875f, TitleIntroRules.ButtonAlpha(i, s + 0.175), 1e-4f, $"버튼 {i} 절반 OutCubic");
            Assert.AreEqual(1f, TitleIntroRules.ButtonAlpha(i, s + 0.35), $"버튼 {i} 끝 1");
            Assert.AreEqual(Vector2.zero, TitleIntroRules.ButtonOffset(i, s + 0.35), $"버튼 {i} 제자리");
        }
        float k = TitleIntroRules.KeyGuideStart;
        Assert.AreEqual(0f, TitleIntroRules.KeyGuideAlpha(k - 0.001));
        Assert.AreEqual(new Vector2(0f, -24f), TitleIntroRules.KeyGuideOffset(k - 0.001));
        Assert.AreEqual(1f, TitleIntroRules.KeyGuideAlpha(k + 0.35));
        Assert.AreEqual(Vector2.zero, TitleIntroRules.KeyGuideOffset(k + 0.35));
    }

    [Test]
    public void IsOver_And_EndStateEqualsRest()
    {
        Assert.IsFalse(TitleIntroRules.IsOver(0));
        Assert.IsFalse(TitleIntroRules.IsOver(TitleIntroRules.EndTime - 0.001));
        Assert.IsTrue(TitleIntroRules.IsOver(TitleIntroRules.EndTime));
        double end = TitleIntroRules.EndTime;
        Assert.AreEqual(0f, TitleIntroRules.BlackAlpha(end));
        Assert.AreEqual(1f, TitleIntroRules.BackgroundScale(end));
        Assert.AreEqual(1f, TitleIntroRules.LogoAlpha(end));
        for (int i = 0; i < TitleIntroRules.ButtonCount; i++) Assert.AreEqual(1f, TitleIntroRules.ButtonAlpha(i, end));
        Assert.AreEqual(1f, TitleIntroRules.KeyGuideAlpha(end));
    }

    [Test]
    public void NextTime_BgmOrFallback_NeverBackward()
    {
        Assert.AreEqual(0.0, TitleIntroRules.NextTime(0, true, 0, 5), "BGM 시작 직후 위치 0 = 0초 (대신 시간 무시)");
        Assert.AreEqual(1.5, TitleIntroRules.NextTime(1.2, true, 1.5, 9), "BGM 위치");
        Assert.AreEqual(1.5, TitleIntroRules.NextTime(1.5, true, 0.1, 9), "위치가 줄면 앞 값 유지 (반복)");
        Assert.AreEqual(2.0, TitleIntroRules.NextTime(1.0, false, 0, 2.0), "BGM이 없으면 대신 잰 시간");
    }

    [Test]
    public void Constants()
    {
        Assert.AreEqual(122.5f, GameConstants.TitleIntro.Bpm);
        Assert.AreEqual(0.86f, GameConstants.TitleIntro.FirstBeat);
        Assert.AreEqual(0.8f, GameConstants.TitleIntro.BackgroundFadeSeconds);
        Assert.AreEqual(1.04f, GameConstants.TitleIntro.BackgroundStartScale);
        Assert.AreEqual(0.55f, GameConstants.TitleIntro.LogoSeconds);
        Assert.AreEqual(14f, GameConstants.TitleIntro.LogoRise);
        Assert.AreEqual(0.35f, GameConstants.TitleIntro.ButtonSeconds);
        Assert.AreEqual(30f, GameConstants.TitleIntro.ButtonFromLeft);
        Assert.AreEqual(24f, GameConstants.TitleIntro.ButtonRise);
        Assert.AreEqual(0.35f, GameConstants.TitleIntro.KeyGuideSeconds);
        Assert.AreEqual(24f, GameConstants.TitleIntro.KeyGuideRise);
    }
}
