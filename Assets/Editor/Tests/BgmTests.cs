using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

/// <summary>
/// 타이틀 · 결과 BGM (11/30) EditMode 확인.
/// 1. BgmLoopRules: 크로스페이드 길이 맞추기 · 반복 시작 경계 · 등전력(In² + Out² = 1) · 직선 페이드 · 소스 음량
/// 2. BgmSequencer: 페이드 인 0.3초 · 같은 곡 유지 · 118초 StartLoop · 소스 교대 · 2초 뒤 StopInactive · 일찍 멈춤 · 멈춤 페이드 아웃 ·
///    줄이는 중 반복 안 함 · 줄이는 중 같은 곡 다시 재생 · 다른 곡 Restart · 시작 직후 isPlaying false · Tick GC 할당 0
/// 3. 상수 · 음원(Streaming · 120초 · 2ch) · 프리팹 bgmSources 2개
/// </summary>
public class BgmTests
{
    private const double Dt = 1.0 / 60.0;
    private const string PrefabPath = "Assets/Resources/Prefabs/Manager/Managers_DontDestroy.prefab";
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object item in created) Object.DestroyImmediate(item);
        created.Clear();
    }

    private AudioClip Clip(string name, float seconds)
    {
        AudioClip clip = AudioClip.Create(name, (int)(seconds * 1000), 1, 1000, false);
        created.Add(clip);
        return clip;
    }

    // ───── 1. BgmLoopRules ─────

    [Test]
    public void Rules_EffectiveCrossfade_ClampedToHalf()
    {
        Assert.AreEqual(2.0, BgmLoopRules.EffectiveCrossfade(120, 2));
        Assert.AreEqual(1.5, BgmLoopRules.EffectiveCrossfade(3, 2), "길이 절반까지");
        Assert.AreEqual(0.0, BgmLoopRules.EffectiveCrossfade(120, -1), "음수면 0");
        Assert.AreEqual(0.0, BgmLoopRules.EffectiveCrossfade(0, 2), "길이 0이면 0");
    }

    [Test]
    public void Rules_ShouldStartLoop_Boundary()
    {
        Assert.IsFalse(BgmLoopRules.ShouldStartLoop(117.999, 120, 2));
        Assert.IsTrue(BgmLoopRules.ShouldStartLoop(118.0, 120, 2), "곡 끝 − 2초부터");
        Assert.IsTrue(BgmLoopRules.ShouldStartLoop(119.5, 120, 2));
        Assert.IsFalse(BgmLoopRules.ShouldStartLoop(1.4, 3, 2), "짧은 곡은 절반(1.5초)에서");
        Assert.IsTrue(BgmLoopRules.ShouldStartLoop(1.5, 3, 2));
        Assert.IsTrue(BgmLoopRules.ShouldStartLoop(120, 120, 0), "크로스페이드 0이면 곡 끝");
    }

    [Test]
    public void Rules_Crossfade_EqualPower()
    {
        Assert.AreEqual(0f, BgmLoopRules.CrossfadeIn(0), 1e-6f);
        Assert.AreEqual(1f, BgmLoopRules.CrossfadeIn(1), 1e-6f);
        Assert.AreEqual(1f, BgmLoopRules.CrossfadeOut(0), 1e-6f);
        Assert.AreEqual(0f, BgmLoopRules.CrossfadeOut(1), 1e-6f);
        Assert.AreEqual(0f, BgmLoopRules.CrossfadeIn(-0.5), 1e-6f, "0 아래는 0");
        Assert.AreEqual(1f, BgmLoopRules.CrossfadeIn(1.5), 1e-6f, "1 위는 1");
        for (int i = 0; i <= 20; i++)
        {
            double t = i / 20.0;
            float a = BgmLoopRules.CrossfadeIn(t), b = BgmLoopRules.CrossfadeOut(t);
            Assert.AreEqual(1f, a * a + b * b, 1e-5f, $"t={t:0.00} 등전력");
        }
        Assert.AreEqual(Mathf.Sqrt(0.5f), BgmLoopRules.CrossfadeIn(0.5), 1e-5f, "가운데는 −3dB");
    }

    [Test]
    public void Rules_StepFade_Linear()
    {
        Assert.AreEqual(1f, BgmLoopRules.StepFade(0f, 1f, 0, 0.01), "0초면 바로 목표");
        Assert.AreEqual(0f, BgmLoopRules.StepFade(1f, 0f, -1, 0.01));
        Assert.AreEqual(0.5f, BgmLoopRules.StepFade(0f, 1f, 0.3, 0.15), 1e-6f, "0.3초의 절반");
        Assert.AreEqual(1f, BgmLoopRules.StepFade(0.9f, 1f, 0.3, 0.15), "목표를 넘지 않음");
        Assert.AreEqual(0.6f, BgmLoopRules.StepFade(1f, 0f, 0.5, 0.2), 1e-6f, "줄이기");
        Assert.AreEqual(0f, BgmLoopRules.StepFade(0.1f, 0f, 0.5, 0.2), "0 아래로 안 감");
    }

    [Test]
    public void Rules_SourceVolume_Product()
    {
        Assert.AreEqual(0.6f, BgmLoopRules.SourceVolume(1f, 1f, 0.6f, 1f, 1f), 1e-6f);
        Assert.AreEqual(0.5f * 0.8f * 0.6f * 0.5f * 0.25f, BgmLoopRules.SourceVolume(0.5f, 0.8f, 0.6f, 0.5f, 0.25f), 1e-6f);
        Assert.AreEqual(0f, BgmLoopRules.SourceVolume(1f, 0f, 0.6f, 1f, 1f));
    }

    // ───── 2. BgmSequencer ─────

    /// <summary>재생 위치를 흉내 내며 seconds초 흘린다 (위치는 지금 소스 기준, StartLoop · Restart면 0부터)</summary>
    private static List<BgmCommand> Run(BgmSequencer s, ref double position, double seconds, bool playing = true)
    {
        List<BgmCommand> commands = new List<BgmCommand>();
        int frames = (int)System.Math.Round(seconds / Dt);
        for (int i = 0; i < frames; i++)
        {
            position += Dt;
            BgmCommand c = s.Tick(Dt, position, playing);
            if (c == BgmCommand.StartLoop || c == BgmCommand.Restart) position = 0;
            if (c != BgmCommand.None) commands.Add(c);
        }
        return commands;
    }

    [Test]
    public void Sequencer_FadeIn_SameSongKept()
    {
        BgmSequencer s = new BgmSequencer();
        AudioClip a = Clip("a", 120);
        Assert.AreEqual(BgmCommand.Restart, s.Play(a, 120, 0.3));
        Assert.AreEqual(0f, s.Fade, "0부터");
        Assert.AreEqual(0f, s.GetSourceGain(s.ActiveIndex));
        double pos = 0;
        Run(s, ref pos, 0.15);
        Assert.AreEqual(0.5f, s.Fade, 0.03f, "0.15초 = 절반");
        Run(s, ref pos, 0.2);
        Assert.AreEqual(1f, s.Fade, "0.3초 뒤 1");
        Assert.AreEqual(1f, s.GetSourceGain(s.ActiveIndex));
        Assert.AreEqual(0f, s.GetSourceGain(1 - s.ActiveIndex), "다른 소스 0");

        Assert.AreEqual(BgmCommand.None, s.Play(a, 120, 0.3), "같은 곡은 다시 시작하지 않음");
        Assert.AreEqual(1f, s.Fade, "음량 그대로");
        Assert.AreEqual(0, s.LoopCount);
    }

    [Test]
    public void Sequencer_Loop_At118_Alternate_StopInactiveAfter2s()
    {
        BgmSequencer s = new BgmSequencer();
        AudioClip a = Clip("a", 120);
        s.Play(a, 120, 0.3);
        double pos = 0;
        int first = s.ActiveIndex;
        Assert.IsEmpty(Run(s, ref pos, 117.9));
        Assert.AreEqual(0, s.LoopCount);
        List<BgmCommand> loop = Run(s, ref pos, 0.2);
        CollectionAssert.AreEqual(new[] { BgmCommand.StartLoop }, loop, "118초에 다음 반복");
        Assert.AreEqual(1, s.LoopCount);
        Assert.AreEqual(1 - first, s.ActiveIndex, "소스 교대");
        Assert.IsTrue(s.IsCrossfading);

        // 크로스페이드 중: 등전력, 2초 뒤 앞 소스 정지
        for (int i = 0; i < 10; i++)
        {
            Run(s, ref pos, 0.15);
            if (!s.IsCrossfading) break;
            float inGain = s.GetSourceGain(s.ActiveIndex), outGain = s.GetSourceGain(first);
            Assert.AreEqual(1f, inGain * inGain + outGain * outGain, 1e-4f, "등전력");
        }
        List<BgmCommand> rest = Run(s, ref pos, 0.6);
        Assert.IsTrue(rest.TrueForAll(c => c == BgmCommand.StopInactive), "크로스페이드 뒤 명령은 StopInactive뿐");
        Assert.IsFalse(s.IsCrossfading);
        Assert.AreEqual(1f, s.GetSourceGain(s.ActiveIndex));
        Assert.AreEqual(0f, s.GetSourceGain(first));

        // 두 번째 반복은 다시 처음 소스로
        BgmSequencer s2 = new BgmSequencer();
        s2.Play(a, 120, 0);
        double p2 = 0;
        List<BgmCommand> all = Run(s2, ref p2, 240);
        CollectionAssert.AreEqual(new[] { BgmCommand.StartLoop, BgmCommand.StopInactive, BgmCommand.StartLoop, BgmCommand.StopInactive }, all, "120초마다 반복 · 2초 뒤 정지");
        Assert.AreEqual(first, s2.ActiveIndex, "두 번 바꿔 처음 소스");
    }

    [Test]
    public void Sequencer_StopInactive_TwoSecondsAfterLoop()
    {
        BgmSequencer s = new BgmSequencer();
        s.Play(Clip("a", 120), 120, 0);
        double pos = 117.99;
        s.Tick(Dt, pos, true);
        double elapsed = 0;
        Assert.AreEqual(BgmCommand.StartLoop, s.Tick(Dt, 118.01, true));
        while (true)
        {
            elapsed += Dt;
            BgmCommand c = s.Tick(Dt, elapsed, true);
            if (c == BgmCommand.StopInactive) break;
            Assert.Less(elapsed, 2.1, "2초 안에 StopInactive");
        }
        Assert.AreEqual(2.0, elapsed, 0.02, "크로스페이드 2초");
    }

    [Test]
    public void Sequencer_EarlyEnd_NextLoopImmediately()
    {
        BgmSequencer s = new BgmSequencer();
        s.Play(Clip("a", 120), 120, 0);
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 0, false), "시작 직후 isPlaying false는 끝이 아님");
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 0, false));
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 0.01, true));
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 50, true));
        int active = s.ActiveIndex;
        Assert.AreEqual(BgmCommand.StartLoop, s.Tick(Dt, 0, false), "소리를 낸 뒤 멈추면 바로 다음 반복");
        Assert.AreEqual(1 - active, s.ActiveIndex);
        Assert.IsFalse(s.IsCrossfading, "앞 소스가 이미 멈춰 크로스페이드 없음");
        Assert.AreEqual(1f, s.GetSourceGain(s.ActiveIndex));
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 0, false), "새 소스 시작 직후 false는 다시 끝이 아님");
    }

    [Test]
    public void Sequencer_Stop_FadeOut_AndImmediate()
    {
        BgmSequencer s = new BgmSequencer();
        AudioClip a = Clip("a", 120);
        s.Play(a, 120, 0);
        double pos = 0;
        Run(s, ref pos, 1);
        Assert.AreEqual(BgmCommand.None, s.Stop(0.5));
        Assert.IsTrue(s.IsFadingOut);
        Run(s, ref pos, 0.25);
        Assert.AreEqual(0.5f, s.Fade, 0.03f, "0.25초 = 절반");
        List<BgmCommand> end = Run(s, ref pos, 0.3);
        CollectionAssert.AreEqual(new[] { BgmCommand.StopAll }, end, "0.5초 뒤 StopAll");
        Assert.IsFalse(s.IsActive);
        Assert.IsNull(s.Clip);
        Assert.AreEqual(BgmCommand.None, s.Stop(0.5), "멈춘 뒤 Stop은 아무것도 안 함");

        s.Play(a, 120, 0);
        Assert.AreEqual(BgmCommand.StopAll, s.Stop(0), "0초면 바로");
        Assert.IsFalse(s.IsActive);
    }

    [Test]
    public void Sequencer_Stop_WhileFadingOut_KeepsShorter()
    {
        BgmSequencer s = new BgmSequencer();
        AudioClip a = Clip("a", 120);
        s.Play(a, 120, 0);
        double pos = 0;
        Run(s, ref pos, 1);

        // 누른 순간 0.3초 → 0.15초 뒤 OnExit 안전장치 0.5초: 0.3초 속도 그대로, 남은 0.15초 뒤 StopAll
        s.Stop(GameConstants.Bgm.LeaveFadeOut);
        Run(s, ref pos, 0.15);
        Assert.AreEqual(0.5f, s.Fade, 0.03f, "0.3초 중 절반");
        Assert.AreEqual(BgmCommand.None, s.Stop(GameConstants.Bgm.FadeOut), "줄이는 중 Stop은 이어 감");
        Assert.IsTrue(s.IsFadingOut);
        Assert.AreEqual(0.5f, s.Fade, 1e-6f, "계수가 되돌아가지 않음");
        List<BgmCommand> end = Run(s, ref pos, 0.17);
        CollectionAssert.AreEqual(new[] { BgmCommand.StopAll }, end, "처음 Stop 뒤 0.3초 남짓에 끝 (0.5초로 늘어나지 않음)");

        // 반대로 0.5초 중 더 짧은 0.3초가 오면 짧은 쪽으로
        s.Play(a, 120, 0);
        s.Stop(GameConstants.Bgm.FadeOut);
        Run(s, ref pos, 0.25);
        Assert.AreEqual(0.5f, s.Fade, 0.03f);
        s.Stop(GameConstants.Bgm.LeaveFadeOut);
        end = Run(s, ref pos, 0.17);
        CollectionAssert.AreEqual(new[] { BgmCommand.StopAll }, end, "남은 절반을 0.3초 속도로 (0.15초)");
    }

    [Test]
    public void Sequencer_NoLoopWhileFadingOut()
    {
        BgmSequencer s = new BgmSequencer();
        s.Play(Clip("a", 120), 120, 0);
        s.Tick(Dt, 117.5, true);
        s.Stop(0.5);
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 118.2, true), "줄이는 중에는 118초를 넘어도 반복 안 함");
        Assert.AreEqual(BgmCommand.None, s.Tick(Dt, 0, false), "줄이는 중 곡이 끝나도 반복 안 함");
        Assert.AreEqual(0, s.LoopCount);
    }

    [Test]
    public void Sequencer_FadingOut_SameSongRaisedInPlace()
    {
        BgmSequencer s = new BgmSequencer();
        AudioClip a = Clip("a", 120);
        s.Play(a, 120, 0);
        double pos = 0;
        Run(s, ref pos, 1);
        s.Stop(0.5);
        Run(s, ref pos, 0.25);
        float half = s.Fade;
        int active = s.ActiveIndex;
        Assert.AreEqual(BgmCommand.None, s.Play(a, 120, 0.3), "같은 곡: 다시 시작하지 않음");
        Assert.IsFalse(s.IsFadingOut);
        Assert.AreEqual(half, s.Fade, "그 자리에서");
        Assert.AreEqual(active, s.ActiveIndex);
        Run(s, ref pos, 0.3);
        Assert.AreEqual(1f, s.Fade, "다시 1까지");
    }

    [Test]
    public void Sequencer_OtherSong_Restart()
    {
        BgmSequencer s = new BgmSequencer();
        AudioClip a = Clip("a", 120), b = Clip("b", 120);
        s.Play(a, 120, 0);
        double pos = 0;
        Run(s, ref pos, 118.5);
        Assert.IsTrue(s.IsCrossfading);
        Assert.AreEqual(BgmCommand.Restart, s.Play(b, 120, 0.3), "다른 곡은 Restart");
        Assert.AreSame(b, s.Clip);
        Assert.AreEqual(0f, s.Fade, "페이드 0부터");
        Assert.IsFalse(s.IsCrossfading, "크로스페이드 취소");
        Assert.AreEqual(0, s.LoopCount);
        s.Stop(0.5);
        Assert.AreEqual(BgmCommand.Restart, s.Play(a, 120, 0.3), "다른 곡을 줄이는 중이어도 Restart");
        Assert.AreEqual(BgmCommand.None, s.Play(null, 120, 0.3));
        Assert.AreEqual(BgmCommand.None, s.Play(b, 0, 0.3));
    }

    [Test]
    public void Sequencer_Tick_NoAllocation()
    {
        BgmSequencer s = new BgmSequencer();
        s.Play(Clip("a", 4), 4, 0.3);
        s.Tick(Dt, 0, true);
        double pos = 0;
        Assert.That(() =>
        {
            for (int i = 0; i < 600; i++)
            {
                pos += Dt;
                if (s.Tick(Dt, pos, true) == BgmCommand.StartLoop) pos = 0;
                s.GetSourceGain(0);
                s.GetSourceGain(1);
            }
        }, Is.Not.AllocatingGCMemory());
        Assert.Greater(s.LoopCount, 1);
    }

    // ───── 3. 상수 · 음원 · 프리팹 ─────

    [Test]
    public void Constants()
    {
        Assert.AreEqual("Sound/BGM/Title_Theme", GameConstants.Bgm.TitlePath);
        Assert.AreEqual("Sound/BGM/Result_Theme", GameConstants.Bgm.ResultPath);
        Assert.AreEqual(0.3f, GameConstants.Bgm.FadeIn);
        Assert.AreEqual(0.5f, GameConstants.Bgm.FadeOut);
        Assert.AreEqual(GameConstants.SongPreview.LeaveFadeOut, GameConstants.Bgm.LeaveFadeOut, "곡 선택 미리 듣기와 같은 값");
        Assert.AreEqual(0.3f, GameConstants.Bgm.LeaveFadeOut);
        Assert.AreEqual(2.0f, GameConstants.Bgm.LoopCrossfadeSeconds);
        Assert.AreEqual(0.6f, GameConstants.Bgm.Volume);
    }

    [TestCase(GameConstants.Bgm.TitlePath)]
    [TestCase(GameConstants.Bgm.ResultPath)]
    public void Clip_StreamingTwoMinutesStereo(string path)
    {
        AudioClip clip = Resources.Load<AudioClip>(path);
        Assert.IsNotNull(clip, path);
        Assert.AreEqual(AudioClipLoadType.Streaming, clip.loadType, "Streaming");
        Assert.AreEqual(120f, clip.length, 0.05f, "120초");
        Assert.AreEqual(2, clip.channels, "스테레오");
        Assert.AreEqual(48000, clip.frequency);
    }

    [Test]
    public void Prefab_TwoBgmSources()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        SoundManager sound = prefab.GetComponentInChildren<SoundManager>(true);
        SerializedObject so = new SerializedObject(sound);
        SerializedProperty sources = so.FindProperty("bgmSources");
        Assert.AreEqual(2, sources.arraySize, "BGM 소스 2개");
        AudioSource music = (AudioSource)so.FindProperty("musicSource").objectReferenceValue;
        AudioSource preview = (AudioSource)so.FindProperty("previewSource").objectReferenceValue;
        string[] names = { "BgmSource_A", "BgmSource_B" };
        AudioSource[] found = new AudioSource[2];
        for (int i = 0; i < 2; i++)
        {
            AudioSource source = (AudioSource)sources.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.IsNotNull(source, names[i]);
            found[i] = source;
            Assert.AreEqual(names[i], source.gameObject.name);
            Assert.AreSame(sound.transform, source.transform.parent, "SoundManager 바로 아래");
            Assert.AreNotSame(music, source, "노래 소스와 다름");
            Assert.AreNotSame(preview, source, "미리 듣기 소스와 다름");
            Assert.IsFalse(source.playOnAwake);
            Assert.IsFalse(source.loop);
            Assert.AreEqual(0f, source.spatialBlend, "2D");
            Assert.IsNull(source.clip);
        }
        Assert.AreNotSame(found[0], found[1]);
    }
}
