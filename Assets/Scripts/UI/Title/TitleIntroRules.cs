using UnityEngine;

/// <summary>
/// 타이틀 입장 연출 계산 (11/30, 순수 함수). 시각 t는 타이틀 BGM 재생 위치(초)다. EditMode로 확인한다.
/// 시간표 (와이어프레임 22_Title_Intro):
/// - 0 ~ BackgroundFadeSeconds: 검정 덮개 1 → 0 (직선)
/// - 0 ~ 2마디: 배경 크기 BackgroundStartScale → 1 (OutCubic)
/// - 2마디: 로고 + 밑줄 알파 0 → 1 · 아래 LogoRise → 0 (LogoSeconds, OutCubic)
/// - 3마디 + 반 박 × i (i = 0 ~ 3): 메뉴 버튼 i 알파 0 → 1 · 왼쪽 ButtonFromLeft · 아래 ButtonRise → 0 (ButtonSeconds, OutCubic)
/// - 3마디 + 반 박 × KeyGuideHalfBeats: 키 안내 줄 + 버전 표시 알파 0 → 1 · 아래 KeyGuideRise → 0 (KeyGuideSeconds, OutCubic). 이것이 끝나면 연출 끝(IsOver)
/// 오프셋은 "처음 위치 + 오프셋"으로 더하는 값이다 (아래 = y 음수, 왼쪽 = x 음수). 시작 전에는 알파 0, 끝나면 알파 1 · 오프셋 0 · 크기 1.
/// </summary>
public static class TitleIntroRules
{
    /// <summary>메뉴 버튼 수 (플레이 · 에디터 · 설정 · 종료)</summary>
    public const int ButtonCount = 4;

    /// <summary>한 박 (초) = 60 / Bpm</summary>
    public static float Beat => 60f / GameConstants.TitleIntro.Bpm;

    /// <summary>반 박 (초) = 30 / Bpm</summary>
    public static float HalfBeat => 30f / GameConstants.TitleIntro.Bpm;

    /// <summary>마디 시작 시각 (초) = FirstBeat + BeatsPerBar × 한 박 × (마디 − 1)</summary>
    public static float BarStart(int bar)
    {
        return GameConstants.TitleIntro.FirstBeat + GameConstants.TitleIntro.BeatsPerBar * Beat * (bar - 1);
    }

    /// <summary>로고 시작 시각 (2마디)</summary>
    public static float LogoStart => BarStart(GameConstants.TitleIntro.LogoBar);

    /// <summary>메뉴 버튼 i 시작 시각 (3마디 + 반 박 × i)</summary>
    public static float ButtonStart(int index)
    {
        return BarStart(GameConstants.TitleIntro.MenuBar) + HalfBeat * index;
    }

    /// <summary>키 안내 줄 + 버전 표시 시작 시각 (3마디 + 반 박 × 4)</summary>
    public static float KeyGuideStart => BarStart(GameConstants.TitleIntro.MenuBar) + HalfBeat * GameConstants.TitleIntro.KeyGuideHalfBeats;

    /// <summary>연출이 끝나는 시각 (키 안내 줄이 다 나타남)</summary>
    public static float EndTime => KeyGuideStart + GameConstants.TitleIntro.KeyGuideSeconds;

    /// <summary>연출이 끝났으면 true (이때부터 메뉴 조작)</summary>
    public static bool IsOver(double t)
    {
        return t >= EndTime;
    }

    /// <summary>구간 진행률 0 ~ 1 (start 전 0, start + duration 뒤 1, 길이 0 이하면 start부터 1)</summary>
    public static float Progress(double t, float start, float duration)
    {
        if (duration <= 0f) return t >= start ? 1f : 0f;
        return Mathf.Clamp01((float)((t - start) / duration));
    }

    /// <summary>OutCubic: 1 − (1 − p)³ (p는 0 ~ 1로 맞춘다)</summary>
    public static float OutCubic(float p)
    {
        float c = 1f - Mathf.Clamp01(p);
        return 1f - c * c * c;
    }

    /// <summary>검정 덮개 알파 (1 → 0, 직선)</summary>
    public static float BlackAlpha(double t)
    {
        return 1f - Progress(t, 0f, GameConstants.TitleIntro.BackgroundFadeSeconds);
    }

    /// <summary>배경 크기 (BackgroundStartScale → 1, 0 ~ 로고 마디, OutCubic)</summary>
    public static float BackgroundScale(double t)
    {
        float e = OutCubic(Progress(t, 0f, LogoStart));
        return Mathf.Lerp(GameConstants.TitleIntro.BackgroundStartScale, 1f, e);
    }

    /// <summary>로고 + 밑줄 알파</summary>
    public static float LogoAlpha(double t)
    {
        return OutCubic(Progress(t, LogoStart, GameConstants.TitleIntro.LogoSeconds));
    }

    /// <summary>로고 + 밑줄 오프셋 (아래 LogoRise → 0)</summary>
    public static Vector2 LogoOffset(double t)
    {
        return new Vector2(0f, -GameConstants.TitleIntro.LogoRise * (1f - LogoAlpha(t)));
    }

    /// <summary>메뉴 버튼 i 알파</summary>
    public static float ButtonAlpha(int index, double t)
    {
        return OutCubic(Progress(t, ButtonStart(index), GameConstants.TitleIntro.ButtonSeconds));
    }

    /// <summary>메뉴 버튼 i 오프셋 (왼쪽 ButtonFromLeft · 아래 ButtonRise → 0)</summary>
    public static Vector2 ButtonOffset(int index, double t)
    {
        float rest = 1f - ButtonAlpha(index, t);
        return new Vector2(-GameConstants.TitleIntro.ButtonFromLeft * rest, -GameConstants.TitleIntro.ButtonRise * rest);
    }

    /// <summary>키 안내 줄 + 버전 표시 알파</summary>
    public static float KeyGuideAlpha(double t)
    {
        return OutCubic(Progress(t, KeyGuideStart, GameConstants.TitleIntro.KeyGuideSeconds));
    }

    /// <summary>키 안내 줄 + 버전 표시 오프셋 (아래 KeyGuideRise → 0)</summary>
    public static Vector2 KeyGuideOffset(double t)
    {
        return new Vector2(0f, -GameConstants.TitleIntro.KeyGuideRise * (1f - KeyGuideAlpha(t)));
    }

    /// <summary>
    /// 연출 시간을 정한다: BGM 위치가 있으면 그 값(앞 값보다 줄지 않게), 없으면(BGM이 없거나 다른 곡) 대신 잰 시간.
    /// </summary>
    /// <param name="previous">앞 프레임 연출 시간</param>
    /// <param name="hasBgm">타이틀 BGM이 재생 중이라 위치를 쓸 수 있으면 true</param>
    /// <param name="bgmPosition">BGM 재생 위치 (초, 시작 직후 소리를 내기 전이면 0)</param>
    /// <param name="fallbackTime">BGM을 못 쓸 때 쓸 시간 (연출 시작부터 지난 unscaled 초)</param>
    public static double NextTime(double previous, bool hasBgm, double bgmPosition, double fallbackTime)
    {
        double now = hasBgm ? bgmPosition : fallbackTime;
        return now > previous ? now : previous;
    }
}
