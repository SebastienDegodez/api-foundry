namespace Foundry.Application.Catalogue;

/// <summary>
/// Runs a projection once at a time in the process, from what it reads to what it writes (FR-602): the next one waits, then
/// reads again. Two replicas do not wait for each other.
/// </summary>
internal sealed class OneAtATime
{
    /// <summary>Never disposed: a semaphore whose wait handle nobody asks for holds none.</summary>
    private SemaphoreSlim Gate { get; } = new(1, 1);

    internal async Task RunAsync(Func<CancellationToken, Task> projection, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            await projection(cancellationToken);
        }
        finally
        {
            Gate.Release();
        }
    }
}
