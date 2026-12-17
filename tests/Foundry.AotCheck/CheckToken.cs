namespace Foundry.AotCheck;

/// <summary>The one token of the checks: they end by themselves after a few minutes, so that a check that waits for ever fails the run.</summary>
internal static class CheckToken
{
    public static CancellationToken Token { get; private set; }

    /// <summary>Starts the few minutes of the checks; the caller disposes the returned source when they end.</summary>
    public static CancellationTokenSource Start()
    {
        var source = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        Token = source.Token;
        return source;
    }
}
