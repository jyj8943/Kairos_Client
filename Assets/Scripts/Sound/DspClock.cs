using System;

/// <summary>
/// DSP 시각(AudioSettings.dspTime) ↔ realtime(Time.realtimeSinceStartupAsDouble) 변환. 곡 시계(MusicClock)와 따로 둔다.
/// - 곡 시간 · 재생 배율 · 일시정지와 상관없이 늘 실제 시간(배율 1)으로 흐른다. 노래가 없는 화면(타이틀 · 곡 선택)이나
///   인게임 일시정지 중에도 쓸 수 있고, 곡 시계 상태를 건드리지 않는다 (오프셋 측정 팝업이 박 시각과 입력 시각을 비교할 때 쓴다).
/// - 보간 방식은 MusicClock과 같다: dspTime은 오디오 버퍼 단위로 띄엄띄엄 바뀌므로 같은 값이 이어지는 동안은 realtime으로 앞으로 보간하고,
///   dspTime이 바뀌면 그 값 쪽으로 다시 맞춘다 (차이가 MusicClock.HardResyncSeconds보다 크면 바로, 작으면 SoftCorrectionRate만큼).
/// - 시각은 모두 바깥에서 넣는다 (SoundManager.Update: Tick). MonoBehaviour가 아니라 EditMode 테스트로 검사할 수 있다.
/// </summary>
public class DspClock
{
    private double syncDsp;
    private double syncRealtime;
    private double lastDsp;

    /// <summary>Tick을 한 번이라도 받았으면 true</summary>
    public bool IsSynced { get; private set; }

    /// <summary>
    /// 매 프레임 부른다. dspTime이 바뀌었으면 그 값 쪽으로 맞추고, 아니면 기준점을 그대로 둔다 (변환할 때 realtime 차이로 보간).
    /// </summary>
    public void Tick(double dspNow, double realtimeNow)
    {
        if (!IsSynced)
        {
            Reset(dspNow, realtimeNow);
            return;
        }
        if (dspNow == lastDsp) return;

        lastDsp = dspNow;
        double predicted = syncDsp + (realtimeNow - syncRealtime);
        double error = dspNow - predicted;
        syncDsp = Math.Abs(error) > MusicClock.HardResyncSeconds ? dspNow : predicted + error * MusicClock.SoftCorrectionRate;
        syncRealtime = realtimeNow;
    }

    /// <summary>기준점을 지금 값으로 바로 맞춘다</summary>
    public void Reset(double dspNow, double realtimeNow)
    {
        syncDsp = dspNow;
        syncRealtime = realtimeNow;
        lastDsp = dspNow;
        IsSynced = true;
    }

    /// <summary>realtime 시각(입력 이벤트 시각 등)을 DSP 시각으로 바꾼다</summary>
    public double DspAtRealtime(double realtime)
    {
        return syncDsp + (realtime - syncRealtime);
    }

    /// <summary>DSP 시각을 realtime 시각으로 바꾼다 (DspAtRealtime의 반대)</summary>
    public double RealtimeAtDsp(double dsp)
    {
        return syncRealtime + (dsp - syncDsp);
    }
}
