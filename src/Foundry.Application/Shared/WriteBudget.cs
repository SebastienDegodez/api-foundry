namespace Foundry.Application.Shared;

/// <summary>
/// The time a command keeps to finish its writes once its first write is done. A command checks its stop token before
/// its first write; from then on it writes with <see cref="Token"/>, a token cancelled only after a fixed delay, so that a
/// shutdown cannot cut it between a journal entry (or a forge merge) and the writes that follow, which would leave the
/// journal and the store in disagreement.
/// </summary>
public sealed class WriteBudget : IDisposable
{
    /// <summary>How long the writes of a started command may take: a few seconds.</summary>
    public static readonly TimeSpan Default = TimeSpan.FromSeconds(5);

    /// <summary>How long a file store waits for the lock another writer holds before it gives up with an I/O failure.</summary>
    public static readonly TimeSpan StoreLockPatience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The budget of a write into a file store: the patience of its lock and <see cref="Default"/> more, so that a store
    /// that waits as long as it may fails with its own I/O failure before the budget cuts it.
    /// </summary>
    public static readonly TimeSpan StoreWrite = StoreLockPatience + Default;

    private readonly CancellationTokenSource source;

    /// <summary>A budget of <see cref="Default"/>, which starts now.</summary>
    public WriteBudget()
        : this(Default)
    {
    }

    /// <summary>A budget of that duration, which starts now.</summary>
    public WriteBudget(TimeSpan duration)
        : this(duration, TimeProvider.System)
    {
    }

    /// <summary>A budget of that duration on that clock, which starts now.</summary>
    public WriteBudget(TimeSpan duration, TimeProvider clock)
    {
        source = new CancellationTokenSource(duration, clock);
    }

    /// <summary>The token of the remaining writes: cancelled when the budget is spent.</summary>
    public CancellationToken Token => source.Token;

    /// <summary>Checks the stop token before the first write, then starts the budget of the writes that follow.</summary>
    public static WriteBudget After(CancellationToken stopping)
    {
        return After(Default, stopping);
    }

    /// <summary>Checks the stop token before the first write, then starts a budget of that duration.</summary>
    public static WriteBudget After(TimeSpan duration, CancellationToken stopping)
    {
        stopping.ThrowIfCancellationRequested();
        return new WriteBudget(duration);
    }

    public void Dispose()
    {
        // Stryker disable once Statement : the disposal of the timer of the budget, which nothing observes
        source.Dispose();
    }
}
