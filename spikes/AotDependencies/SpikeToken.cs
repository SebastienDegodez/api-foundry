namespace AotDependencies;

/// <summary>The one token of the checks: they end by themselves after a few minutes, so that a check that waits for ever fails the run.</summary>
internal static class SpikeToken
{
    private static readonly CancellationTokenSource Source = new(TimeSpan.FromMinutes(5));

    public static CancellationToken Token => Source.Token;
}
