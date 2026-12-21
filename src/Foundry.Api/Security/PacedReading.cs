namespace Foundry.Api.Security;

/// <summary>
/// The pace of a reading every request of this replica shares: one at a time, a second after the one before it at the earliest,
/// however many requests ask for it. Those who wait do so without holding anything back, a hundred at most: the next ones are
/// told to come back (<see cref="PartnerCompaniesUnavailableException"/>).
/// </summary>
/// <param name="read">The reading: it keeps what it read, or its failure, and throws only for a caller that left.</param>
internal sealed class PacedReading(Func<CancellationToken, Task> read, TimeProvider clock) : IDisposable
{
    private const int MostWaiting = 100;

    private static readonly TimeSpan Between = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim one = new(1, 1);
    private int waiting;

    /// <summary>When the last reading began, for the pace of the next one; zero before the first.</summary>
    private long began;

    /// <summary>When the last reading that ended began: one its caller abandoned told nothing.</summary>
    private long answered;

    /// <summary>Whether a reading that ended began at this instant or later.</summary>
    public bool AnsweredSince(long asked) => Volatile.Read(ref answered) >= asked;

    /// <summary>Reads again, once the reading under way is over, without waiting for the pace.</summary>
    public async Task NowAsync(CancellationToken cancellationToken)
    {
        await one.WaitAsync(cancellationToken);
        await ReadThenReleaseAsync(() => true, cancellationToken);
    }

    /// <summary>Reads again, unless a reading is under way or began less than a second ago: never waits for another one's.</summary>
    public async Task UnlessRecentAsync(CancellationToken cancellationToken)
    {
        if (IsDue() && await one.WaitAsync(TimeSpan.Zero, cancellationToken))
        {
            await ReadThenReleaseAsync(IsDue, cancellationToken);
        }
    }

    /// <summary>Waits until a reading answers: the one under way, or the next one, which the first to be there in time makes.</summary>
    public async Task UntilAsync(Func<bool> isAnswered, CancellationToken cancellationToken)
    {
        try
        {
            if (Interlocked.Increment(ref waiting) > MostWaiting)
            {
                throw new PartnerCompaniesUnavailableException();
            }

            while (!isAnswered())
            {
                // Waited for before the turn is taken, so that whoever holds it is reading.
                await Task.Delay(UntilDue(), clock, cancellationToken);
                await one.WaitAsync(cancellationToken);
                await ReadThenReleaseAsync(() => !isAnswered() && IsDue(), cancellationToken);
            }
        }
        finally
        {
            Interlocked.Decrement(ref waiting);
        }
    }

    public void Dispose() => one.Dispose();

    private bool IsDue() => UntilDue() == TimeSpan.Zero;

    private TimeSpan UntilDue()
    {
        var last = Volatile.Read(ref began);
        var left = last == 0 ? TimeSpan.Zero : Between - clock.GetElapsedTime(last);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private async Task ReadThenReleaseAsync(Func<bool> wanted, CancellationToken cancellationToken)
    {
        try
        {
            if (wanted())
            {
                var now = clock.GetTimestamp();
                Volatile.Write(ref began, now);
                await read(cancellationToken);
                Volatile.Write(ref answered, now);
            }
        }
        finally
        {
            one.Release();
        }
    }
}

/// <summary>
/// The partner companies cannot be read for now, or too many requests wait for them: 503 <c>PartnerCompaniesUnavailable</c>,
/// retried a second later. It says nothing of any company.
/// </summary>
internal sealed class PartnerCompaniesUnavailableException(Exception? failure = null) : Exception(Reason, failure)
{
    public const string Reason = "PartnerCompaniesUnavailable";
}
