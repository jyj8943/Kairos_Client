using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 씬 전환 소리 확인 공용 도우미 (BgmPlayTests · SongLoadingPlayTests가 같이 쓴다).
/// - LeaveWatch · WatchLeave: 떠나는 소리(BGM / 미리 듣기)를 입력 기준으로 줄이기 시작 · 멈춤 · 로딩 화면이 다 덮은 시각 · 다음 소리와 겹침 (옛 BgmPlayTests 도우미)
/// - LoadingWatch · WatchLoading · CheckPreviewEntered: 로딩 동안 미리 듣기 · 노래 프레임, 들어간 뒤 미리 듣기 시작 프레임 · 위치 (옛 SongPreviewPlayTests 도우미)
/// - Parallel: 위 감시 여러 개(와 SongLoadingPlayTests.FollowSongLoading)를 한 전환에서 같이 돌린다
/// </summary>
public static class TransitionTestUtil
{
    private static SoundManager Sound => GameManager.Sound;

    // ───── 같이 돌리기 ─────

    /// <summary>
    /// 코루틴 여러 개를 프레임마다 같이 한 걸음씩 돌린다 (안의 yield return IEnumerator는 펼쳐 돈다). 모두 끝나면 끝.
    /// 안에서 Assert가 실패하면 그대로 테스트 실패로 올라간다.
    /// </summary>
    public static IEnumerator Parallel(params IEnumerator[] routines)
    {
        List<Stack<IEnumerator>> stacks = new List<Stack<IEnumerator>>();
        foreach (IEnumerator routine in routines)
        {
            Stack<IEnumerator> stack = new Stack<IEnumerator>();
            stack.Push(routine);
            stacks.Add(stack);
        }
        while (true)
        {
            bool running = false;
            foreach (Stack<IEnumerator> stack in stacks)
            {
                while (stack.Count > 0)
                {
                    IEnumerator top = stack.Peek();
                    if (!top.MoveNext()) { stack.Pop(); continue; }
                    if (top.Current is IEnumerator nested) { stack.Push(nested); continue; }
                    break; // null(또는 다른 대기) = 이 프레임은 여기까지
                }
                if (stack.Count > 0) running = true;
            }
            if (!running) yield break;
            yield return null;
        }
    }

    // ───── 떠나는 소리 (BGM / 미리 듣기) ─────

    /// <summary>떠나는 소리 기록 (시각은 Begin 때 입력 기준 초)</summary>
    public class LeaveWatch
    {
        public float ExitAt = -1f;
        public float StoppedAt = -1f;
        public bool ExitWhileCovered;
        public int OverlapFrames;
        public int BgmFramesAfterEnter;
        public bool OtherSeen;
        public float EnteredAt = -1f;
        public float OtherAt = -1f;
        public float StoppedAfterExit => StoppedAt - ExitAt;

        /// <summary>떠나는 소리가 미리 듣기면 true (곡 선택 비교), 아니면 BGM</summary>
        public bool Preview;
        /// <summary>떠나는 소리를 줄이기 시작한 시각 · 로딩 화면이 다 덮은 시각(OnExit 단계가 생긴 프레임)</summary>
        public float FadeStartAt = -1f;
        public float CoveredAt = -1f;
        /// <summary>입력 기준 시각 (Begin 때 unscaled)</summary>
        public float Origin = -1f;
        /// <summary>입력한 프레임의 되감기 · 클릭 소리 수, 로딩 끝까지 되감기 합계</summary>
        public int Retry, Click, RetryTotal;
        public float StartVolume;
        public readonly StringBuilder Volumes = new StringBuilder();
        private int retry0, click0, start0;

        /// <summary>입력 직전: 기준 시각 · 소리 카운터 · 시작 음량</summary>
        public void Begin(bool preview)
        {
            Preview = preview;
            Origin = Time.unscaledTime;
            retry0 = Sound.RetryPlayCount;
            start0 = Sound.SongSelectStartPlayCount;
            click0 = Sound.UiClickPlayCount;
            StartVolume = LeavingVolume;
        }

        /// <summary>입력한 프레임의 소리 수 (되감기 = 다시 하기 + 곡 선택 시작)</summary>
        public void TakeSounds()
        {
            Retry = Sound.RetryPlayCount - retry0 + Sound.SongSelectStartPlayCount - start0;
            Click = Sound.UiClickPlayCount - click0;
        }

        public float LeavingVolume => Preview ? Sound.PreviewSourceVolume : Mathf.Max(Sound.BgmSourceVolume(0), Sound.BgmSourceVolume(1));
        public bool LeavingSounding => Preview ? Sound.IsPreviewSourcePlaying : BgmSounding;
        public bool LeavingFading => Preview ? LeavingVolume < StartVolume - 1e-3f : Sound.IsBgmFadingOut;

        public string Row(string path) =>
            $"{path}: OnExit(줄이기 시작) {ExitAt:0.000}초 · BGM 멈춤 {StoppedAt:0.000}초 (OnExit 뒤 {StoppedAfterExit:0.000}초) · 들어감 {EnteredAt:0.000}초 · 다음 소리 {OtherAt:0.000}초 · 겹침 {OverlapFrames}프레임 · 들어간 뒤 BGM {BgmFramesAfterEnter}프레임\n" +
            (Origin < 0f ? "" : $"  └ 줄이기 시작 {FadeStartAt:0.000}초 · 멈춤 {StoppedAt:0.000}초 · 로딩 화면 다 덮임 {CoveredAt:0.000}초 · 되감기 {Retry} · 클릭 {Click} (로딩 끝까지 되감기 {RetryTotal}) | 음량(시작 {StartVolume:0.000}) {Volumes}\n");
    }

    public static bool BgmSounding => Sound.IsBgmSourcePlaying(0) || Sound.IsBgmSourcePlaying(1);

    /// <summary>로딩 시작부터 다음 씬에 들어가 다음 소리(미리 듣기 / 노래)가 0.5초 날 때까지 본다 (시각은 로딩 시작 기준)</summary>
    public static IEnumerator WatchLeave(string toScene, LeaveWatch w, bool music)
    {
        float origin = w.Origin >= 0f ? w.Origin : Time.unscaledTime;
        int retry0 = Sound.RetryPlayCount - w.Retry;
        float deadline = Time.realtimeSinceStartup + 25f;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, toScene + " 대기 시간 초과");
            float t = Time.unscaledTime - origin;
            bool bgm = w.Origin >= 0f ? w.LeavingSounding : BgmSounding;
            if (w.Origin >= 0f)
            {
                // 입력 기준: 줄이기 시작 · 다 덮임 · 1.0초까지 프레임마다 음량
                if (w.FadeStartAt < 0f && w.LeavingFading) w.FadeStartAt = t;
                if (w.CoveredAt < 0f)
                    foreach (LoadingStep step in GameManager.Scene.LoadingSteps)
                        if (step.Name.Contains("OnExit")) { w.CoveredAt = t; break; }
                if (t <= 1.0f) w.Volumes.Append($"{t:0.000}={w.LeavingVolume:0.00} ");
                w.RetryTotal = Sound.RetryPlayCount - retry0;
            }
            bool other = music ? Sound.IsMusicSourcePlaying : Sound.IsPreviewSourcePlaying;
            if (w.ExitAt < 0f && (w.Origin >= 0f ? HasStep("OnExit") : Sound.IsBgmPlaying && Sound.BgmFade < 1f))
            {
                w.ExitAt = t;
                foreach (LoadingStep step in GameManager.Scene.LoadingSteps) w.ExitWhileCovered |= step.Name.Contains("OnExit");
            }
            if (w.StoppedAt < 0f && !bgm && (w.Preview || !Sound.IsBgmPlaying)) w.StoppedAt = t;
            if (bgm && other) w.OverlapFrames++;
            SceneBase current = GameManager.Scene.Current;
            bool entered = !GameManager.Scene.IsLoading && current != null && current.IsEntered && current.gameObject.scene.name == toScene;
            if (entered)
            {
                if (w.EnteredAt < 0f) w.EnteredAt = t;
                if (bgm) w.BgmFramesAfterEnter++;
                if (other && w.OtherAt < 0f) { w.OtherAt = t; w.OtherSeen = true; }
                if (w.OtherAt >= 0f && t - w.OtherAt > 0.5f) yield break;
                // 다음 소리가 없는 화면 (나만의 채보 탭에 미리 듣기 곡이 없을 때 등): 들어간 뒤 1.5초 보고 끝
                if (w.OtherAt < 0f && t - w.EnteredAt > 1.5f) yield break;
            }
            yield return null;
        }
    }

    /// <summary>이번 로딩 단계에 name이 들어간 단계가 있으면 true</summary>
    public static bool HasStep(string name)
    {
        foreach (LoadingStep step in GameManager.Scene.LoadingSteps) if (step.Name.Contains(name)) return true;
        return false;
    }

    // ───── 로딩 동안 미리 듣기 · 노래 (옛 SongPreviewPlayTests) ─────

    /// <summary>로딩이 끝날 때까지 프레임마다 본 미리 듣기 · 노래 기록</summary>
    public class LoadingWatch
    {
        public int CoveredPreviewFrames;
        public int PreviewFrames;
        public int MusicFrames;
        public int OverlapFrames;
        public float PreviewStoppedAt = -1f;
        public int EnterFrame = -1;
        public int PreviewFrame = -1;
        public double PreviewPosition;
    }

    /// <summary>
    /// 로딩 시작부터 toScene에 들어가 미리 듣기가 시작될 때까지(없으면 들어간 뒤 3프레임) 본다. PreviewStoppedAt은 이 감시를 시작한 시각 기준 초.
    /// </summary>
    public static IEnumerator WatchLoading(string toScene, LoadingWatch watch)
    {
        float startedAt = Time.unscaledTime;
        float deadline = Time.realtimeSinceStartup + 20f;
        bool loadingSeen = false;
        while (true)
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, toScene + " 대기 시간 초과");
            bool loading = GameManager.Scene.IsLoading;
            loadingSeen |= loading;
            bool preview = Sound.IsPreviewSourcePlaying;
            bool music = Sound.IsMusicSourcePlaying;
            if (loading)
            {
                if (preview) watch.PreviewFrames++;
                if (music) watch.MusicFrames++;
                if (!preview && watch.PreviewStoppedAt < 0f) watch.PreviewStoppedAt = Time.unscaledTime - startedAt;
                // 화면을 다 덮은 뒤 (열기 끝 ~ 닫기 끝)
                bool covered = false;
                foreach (LoadingStep step in GameManager.Scene.LoadingSteps) covered |= step.Name.Contains("로드 시작");
                if (covered && preview) watch.CoveredPreviewFrames++;
            }
            if (preview && music) watch.OverlapFrames++;
            SceneBase current = GameManager.Scene.Current;
            if (loadingSeen && !loading && current != null && current.IsEntered && current.gameObject.scene.name == toScene)
            {
                if (watch.EnterFrame < 0) watch.EnterFrame = Time.frameCount;
                if (preview && watch.PreviewFrame < 0)
                {
                    watch.PreviewFrame = Time.frameCount;
                    watch.PreviewPosition = Sound.PreviewPosition;
                }
                if (watch.PreviewFrame >= 0 || Time.frameCount > watch.EnterFrame + 3) yield break;
            }
            yield return null;
        }
    }

    /// <summary>곡 선택에 들어갈 때 표 머리 (CheckPreviewEntered 줄)</summary>
    public const string EnterHeader = "| 경로 | 닫기 끝 | OnEnter | 미리 듣기 시작 | 프레임 차 | 시작 위치 / PreviewStart | 로딩 중 미리 듣기 프레임 | 로딩 중 노래 프레임 |\n|---|---|---|---|---|---|---|---|\n";

    /// <summary>곡 선택에 들어간 뒤: 미리 듣기는 닫기 끝 뒤 · OnEnter와 같은 프레임 · 구간 시작에서, 로딩 화면이 덮은 동안 0프레임</summary>
    /// <param name="title">경로 이름 (실패 메시지 · 표에 붙인다)</param>
    public static void CheckPreviewEntered(string title, LoadingWatch watch, StringBuilder log)
    {
        double closeEnd = -1, enter = -1, start = -1;
        foreach (LoadingStep step in GameManager.Scene.LoadingSteps)
        {
            if (step.Name == "닫기 끝") closeEnd = step.Seconds;
            else if (step.Name.EndsWith("SongSelectScene OnEnter")) enter = step.Seconds;
            else if (step.Name.StartsWith("미리 듣기 시작")) start = step.Seconds;
        }
        SongData song = Object.FindFirstObjectByType<Canvas_SongSelect>().CurrentSong;
        log.Append($"| {title} | {closeEnd:0.000} | {enter:0.000} | {start:0.000} | {watch.PreviewFrame - watch.EnterFrame} | {watch.PreviewPosition:0.000} / {song.PreviewStart:0.000} | {watch.PreviewFrames} | {watch.MusicFrames} |\n");
        Assert.GreaterOrEqual(start, closeEnd, title + ": 닫기 끝보다 앞서지 않음");
        Assert.AreEqual(enter, start, 1e-6, title + ": OnEnter와 같은 프레임");
        Assert.That(watch.PreviewFrame - watch.EnterFrame, Is.InRange(0, 1), title + ": 들어간 프레임과 미리 듣기 프레임 차");
        Assert.AreEqual(song.PreviewStart, watch.PreviewPosition, 0.15, title + ": 구간 시작");
        Assert.AreEqual(0, watch.CoveredPreviewFrames, title + ": 로딩 화면이 덮고 있는 동안 미리 듣기 0프레임");
    }
}
