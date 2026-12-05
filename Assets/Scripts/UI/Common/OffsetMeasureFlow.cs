using System.Collections.Generic;

/// <summary>오프셋 측정 팝업 상태 (01 안내 → 02 준비 → 03 측정 → 04~06 결과)</summary>
public enum OffsetMeasureState
{
    Guide,
    Ready,
    Measuring,
    Result,
    Closed
}

/// <summary>
/// 오프셋 측정 팝업의 상태 기계 (순수 클래스, EditMode 테스트). 시각은 모두 DSP 시각(초)을 바깥에서 넣는다.
/// - Open → 안내. Start(안내 · 결과에서) → 준비: 첫 박 = 지금 + StartLeadSeconds, 입력 · 결과를 비운다.
/// - Tick: 준비 중 측정 구간 시작(첫 측정 박 − 반 박)에 닿으면 측정, 측정 중 구간 끝(마지막 측정 박 + 0.5초)에 닿으면 결과를 계산해 결과.
///   20번 다 누르지 않아도 시간이 되면 끝난다.
/// - Press: 준비 · 측정 상태에서 측정 구간 안 입력만 차이(ms)로 모은다 (준비 4박 동안 · 구간 밖 입력은 버림).
///   같은 프레임에서 Tick보다 먼저 온 입력도 시각으로 판단하므로 상태 전환 순서와 상관없다.
/// - Cancel(ESC): 준비 · 측정 → 안내 (박 소리 취소는 팝업이 한다), 안내 · 결과 → 닫힘.
/// </summary>
public class OffsetMeasureFlow
{
    private readonly List<double> deltas = new List<double>();
    private int currentOffsetMs;

    /// <summary>지금 상태</summary>
    public OffsetMeasureState State { get; private set; } = OffsetMeasureState.Closed;

    /// <summary>첫 박(준비 1박) DSP 시각. Start 전에는 0</summary>
    public double FirstBeatDsp { get; private set; }

    /// <summary>측정 구간에서 받은 차이 (ms, 버릴 입력 포함, 누른 순서)</summary>
    public IReadOnlyList<double> Deltas => deltas;

    /// <summary>측정 구간에서 누른 횟수</summary>
    public int PressCount => deltas.Count;

    /// <summary>마지막 결과 (State == Result일 때 의미가 있다)</summary>
    public OffsetMeasureResult Result { get; private set; }

    /// <summary>준비 · 측정 중이면 true (박 소리가 예약돼 있고 입력을 받는다)</summary>
    public bool IsRunning => State == OffsetMeasureState.Ready || State == OffsetMeasureState.Measuring;

    /// <summary>팝업을 열 때: 안내로</summary>
    public void Open()
    {
        State = OffsetMeasureState.Guide;
        deltas.Clear();
        FirstBeatDsp = 0;
    }

    /// <summary>
    /// 측정을 시작한다 (안내의 [측정 시작], 결과의 [다시 측정]). 그 밖의 상태면 false.
    /// </summary>
    /// <param name="currentOffsetMs">지금 판정 오프셋 (결과의 "같음" 판단에만 쓴다)</param>
    public bool Start(double dspNow, int currentOffsetMs)
    {
        if (State != OffsetMeasureState.Guide && State != OffsetMeasureState.Result) return false;

        this.currentOffsetMs = currentOffsetMs;
        deltas.Clear();
        FirstBeatDsp = dspNow + GameConstants.OffsetMeasure.StartLeadSeconds;
        State = OffsetMeasureState.Ready;
        return true;
    }

    /// <summary>
    /// 매 프레임 지금 DSP 시각으로 상태를 넘긴다. 상태가 바뀌었으면 true.
    /// </summary>
    public bool Tick(double dspNow)
    {
        OffsetMeasureState before = State;
        if (State == OffsetMeasureState.Ready && dspNow >= OffsetMeasureRules.MeasureStartDsp(FirstBeatDsp))
            State = OffsetMeasureState.Measuring;

        // 같은 프레임에 구간 끝까지 지났으면(창이 멈췄다 돌아온 경우) 바로 결과로 간다
        if (State == OffsetMeasureState.Measuring && dspNow >= OffsetMeasureRules.MeasureEndDsp(FirstBeatDsp))
        {
            Result = OffsetMeasureRules.Calculate(deltas, currentOffsetMs);
            State = OffsetMeasureState.Result;
        }
        return State != before;
    }

    /// <summary>
    /// 입력 하나 (DSP 시각). 준비 · 측정 상태이고 측정 구간 안이면 차이를 모으고 true (±150ms 밖도 모은다: 결과에서 버린 개수로 센다).
    /// </summary>
    public bool Press(double inputDsp, out double deltaMs)
    {
        deltaMs = 0;
        if (!IsRunning) return false;
        if (!OffsetMeasureRules.TryGetDeltaMs(inputDsp, FirstBeatDsp, out deltaMs)) return false;

        deltas.Add(deltaMs);
        return true;
    }

    /// <summary>
    /// ESC: 준비 · 측정 → 안내, 안내 · 결과 → 닫힘. 바뀐 상태를 돌려준다.
    /// </summary>
    public OffsetMeasureState Cancel()
    {
        if (IsRunning)
        {
            deltas.Clear();
            State = OffsetMeasureState.Guide;
        }
        else if (State == OffsetMeasureState.Guide || State == OffsetMeasureState.Result)
        {
            State = OffsetMeasureState.Closed;
        }
        return State;
    }

    /// <summary>닫는다 (닫기 버튼 · [취소] · [적용] · [확인])</summary>
    public void Close()
    {
        State = OffsetMeasureState.Closed;
        deltas.Clear();
    }
}
