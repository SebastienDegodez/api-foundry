namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// A clock the test sets and moves, never the clock of the machine: its timers (the ten-minute pass of the OTLP receiver,
/// the projector's) fire only when the test moves it past their time, each on the thread that moves it.
/// </summary>
internal sealed class ManualClock(DateTimeOffset now) : TimeProvider
{
    private readonly Lock gate = new();
    private readonly List<ManualTimer> timers = [];
    private DateTimeOffset now = now;

    public override DateTimeOffset GetUtcNow()
    {
        lock (gate)
        {
            return now;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        lock (gate)
        {
            timers.Add(timer);
        }
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>The timers set to fire, whatever their time.</summary>
    public int Scheduled()
    {
        lock (gate)
        {
            return timers.Count(timer => timer.DueAt is not null);
        }
    }

    /// <summary>Moves the clock to that moment, firing every timer due by then, in their order.</summary>
    public void MoveTo(DateTimeOffset moment)
    {
        while (Next(moment) is { } due)
        {
            due.Fire();
        }
        lock (gate)
        {
            now = moment;
        }
    }

    /// <summary>The first timer due by that moment, the clock set to its time; none when none is due.</summary>
    private ManualTimer? Next(DateTimeOffset moment)
    {
        lock (gate)
        {
            var due = timers.Where(timer => timer.DueAt is { } at && at <= moment).OrderBy(timer => timer.DueAt).FirstOrDefault();
            if (due is not null)
            {
                now = due.DueAt!.Value > now ? due.DueAt.Value : now;
            }
            return due;
        }
    }

    private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
    {
        private TimeSpan period = Timeout.InfiniteTimeSpan;

        public DateTimeOffset? DueAt { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (clock.gate)
            {
                this.period = period;
                DueAt = dueTime == Timeout.InfiniteTimeSpan ? null : clock.now + dueTime;
            }
            return true;
        }

        public void Fire()
        {
            lock (clock.gate)
            {
                DueAt = period == Timeout.InfiniteTimeSpan || period == TimeSpan.Zero ? null : DueAt + period;
            }
            callback(state);
        }

        public void Dispose()
        {
            lock (clock.gate)
            {
                DueAt = null;
                clock.timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
