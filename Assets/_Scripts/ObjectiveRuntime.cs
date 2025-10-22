using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class ObjectiveRuntime
{
    public ObjectiveSO Data { get; }
    public int Current { get; protected set; }
    public bool IsCompleted { get; protected set; }

    // External listeners subscribe to these
    public event Action<ObjectiveRuntime> OnProgress;
    public event Action<ObjectiveRuntime> OnCompleted;

    protected ObjectiveRuntime(ObjectiveSO data) { Data = data; }

    // ---- helpers the DERIVED classes should call (instead of invoking events directly)

    protected void NotifyProgress()
    {
        OnProgress?.Invoke(this);
    }

    protected void MarkCompleted()
    {
        if (IsCompleted) return;
        IsCompleted = true;
        OnCompleted?.Invoke(this);
    }

    /// <summary>Increment a counter-style goal and auto-complete when target reached.</summary>
    protected void Bump(int delta = 1)
    {
        if (IsCompleted) return;

        // If Data.targetCount is 0, treat as "no counter cap" but still emit progress
        if (Data != null && Data.targetCount > 0)
        {
            Current = Mathf.Clamp(Current + delta, 0, Data.targetCount);
            NotifyProgress();
            if (Current >= Data.targetCount) MarkCompleted();
        }
        else
        {
            Current += delta;
            NotifyProgress();
        }
    }


    public abstract void Begin();
    public abstract void End();
}

// ----------------- concrete runtimes -----------------

public class KillZombiesObjective : ObjectiveRuntime
{
    readonly KillZombiesObjectiveSO cfg;
    public KillZombiesObjective(KillZombiesObjectiveSO data) : base(data) { cfg = data; }

    public override void Begin() => GameEvents.OnZombieKilled += Handler;
    public override void End() => GameEvents.OnZombieKilled -= Handler;

    void Handler(int type)
    {
        if (IsCompleted) return;
        if (cfg.zombieTypeFilter < 0 || cfg.zombieTypeFilter == type) Bump(1);
    }
}

public class JumpOverCarsObjective : ObjectiveRuntime
{
    public JumpOverCarsObjective(JumpOverCarsObjectiveSO d) : base(d) { }
    public override void Begin() => GameEvents.OnJumpedOverCar += Handler;
    public override void End() => GameEvents.OnJumpedOverCar -= Handler;
    void Handler() => Bump(1);
}

public class SlideUnderObjective : ObjectiveRuntime
{
    public SlideUnderObjective(SlideUnderObjectiveSO d) : base(d) { }
    public override void Begin() => GameEvents.OnSlidUnderObstacle += Handler;
    public override void End() => GameEvents.OnSlidUnderObstacle -= Handler;
    void Handler() => Bump(1);
}

public class CodeSequenceObjective : ObjectiveRuntime
{
    readonly CodeSequenceObjectiveSO cfg;
    int _index;
    int[] _runtimeSeq;

    public int Index => _index;
    public IReadOnlyList<int> Sequence => _runtimeSeq;

    public float wrongFlashDuration = 0.35f;
    public float wrongFlashUntil { get; private set; }
    public event Action OnWrongInput;

    public CodeSequenceObjective(CodeSequenceObjectiveSO d) : base(d) { cfg = d; }

    public override void Begin()
    {
        // Build the runtime sequence
        if (cfg.generateRandom)
        {
            int n = Mathf.Max(1, cfg.randomLength);
            _runtimeSeq = new int[n];
            for (int i = 0; i < n; i++) _runtimeSeq[i] = UnityEngine.Random.Range(0, 10);
        }
        else
        {
            _runtimeSeq = (cfg.sequence != null && cfg.sequence.Length > 0)
                ? (int[])cfg.sequence.Clone()
                : new int[] { UnityEngine.Random.Range(0, 10) };
        }

        _index = 0; Current = 0; wrongFlashUntil = 0;
        GameEvents.OnNumericPickup += Handler;
        NotifyProgress();
    }

    public override void End()
    {
        GameEvents.OnNumericPickup -= Handler;
    }

    void Handler(int digit)
    {
        if (IsCompleted) return;

        if (digit == _runtimeSeq[_index])
        {
            _index++;
            Current = _index;
            NotifyProgress();

            if (_index >= _runtimeSeq.Length)
                MarkCompleted();
        }
        else
        {
            wrongFlashUntil = Time.time + wrongFlashDuration;
            OnWrongInput?.Invoke();
            if (cfg.resetOnWrongDigit)
            {
                _index = 0; Current = 0; NotifyProgress();
            }
        }
    }
}


public class SurviveObjective : ObjectiveRuntime
{
    readonly SurviveObjectiveSO cfg;
    float elapsed;

    public SurviveObjective(SurviveObjectiveSO d) : base(d) { cfg = d; }

    public override void Begin()
    {
        elapsed = 0f;
        Current = 0;
        GameEvents.OnRunTimeTick += Tick;
    }

    public override void End()
    {
        GameEvents.OnRunTimeTick -= Tick;
    }

    void Tick(float t)
    {
        if (IsCompleted) return;

        elapsed = t;
        // Use seconds clamped to target for progress bar
        int target = Mathf.Max(1, Mathf.RoundToInt(cfg.seconds));
        Current = Mathf.FloorToInt(Mathf.Clamp(elapsed, 0f, target));
        NotifyProgress();

        if (elapsed >= cfg.seconds)
        {
            MarkCompleted();
        }
    }
}
public class OvercomeObjective : ObjectiveRuntime
{
    readonly OvercomeObjectiveSO cfg;
    public OvercomeObjective(OvercomeObjectiveSO d) : base(d) { cfg = d; }

    public override void Begin() { GameEvents.OnObstacleOvercame += Handler; }
    public override void End() { GameEvents.OnObstacleOvercame -= Handler; }

    void Handler(string id)
    {
        if (IsCompleted) return;
        if (string.IsNullOrEmpty(cfg.requiredId) || cfg.requiredId == id)
            Bump(1);
    }
}
public class KillBossObjective : ObjectiveRuntime
{
    readonly KillBossObjectiveSO cfg;
    public KillBossObjective(KillBossObjectiveSO d) : base(d) { cfg = d; }

    public override void Begin() => GameEvents.OnBossKilled += Handler;
    public override void End() => GameEvents.OnBossKilled -= Handler;

    void Handler(string id)
    {
        if (IsCompleted) return;
        if (id == cfg.bossId)
        {
            Current = 1;
            NotifyProgress();
            MarkCompleted();
        }
    }
}
