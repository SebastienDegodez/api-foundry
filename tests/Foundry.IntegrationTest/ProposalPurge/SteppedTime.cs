namespace Foundry.IntegrationTest.ProposalPurge;

/// <summary>
/// A clock that moves only when a test advances it, and fires the timers whose time has come; it starts on 2026-01-01 at
/// midnight UTC unless told another moment.
/// </summary>
internal sealed class SteppedTime(DateTimeOffset start) : TimeProvider
{
    private readonly List<StepTimer> timers = [];
    private DateTimeOffset now = start;

    public SteppedTime()
        : this(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))
    {
    }

    public int TimersCreated { get; private set; }

    public override DateTimeOffset GetUtcNow() => now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new StepTimer(this, callback, state, dueTime, period);
        lock (timers)
        {
            timers.Add(timer);
            TimersCreated++;
        }

        return timer;
    }

    public void Advance(TimeSpan step)
    {
        now += step;
        StepTimer[] armed;
        lock (timers)
        {
            armed = [.. timers];
        }

        foreach (var timer in armed)
        {
            timer.FireUntil(now);
        }
    }

    private sealed class StepTimer : ITimer
    {
        private readonly SteppedTime owner;
        private readonly TimerCallback callback;
        private readonly object? state;
        private TimeSpan period;
        private DateTimeOffset? next;

        public StepTimer(SteppedTime owner, TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            this.owner = owner;
            this.callback = callback;
            this.state = state;
            Change(dueTime, period);
        }

        public void FireUntil(DateTimeOffset moment)
        {
            while (next is { } due && due <= moment)
            {
                next = period > TimeSpan.Zero ? due + period : null;
                callback(state);
            }
        }

        /// <summary>A one-shot timer re-armed by <c>Change</c> is how a <c>PeriodicTimer</c> drives its provider.</summary>
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            this.period = period;
            next = dueTime == Timeout.InfiniteTimeSpan ? null : owner.now + dueTime;
            return true;
        }

        public void Dispose() => next = null;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
