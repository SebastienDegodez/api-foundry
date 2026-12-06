namespace Foundry.Infrastructure.Ai;

/// <summary>
/// The timeout of an AI engine: longer than zero, and no longer than a <see cref="CancellationTokenSource"/> and a
/// connection timeout accept (about 24 days), so that every call has a deadline that ends it.
/// </summary>
internal static class AiTimeouts
{
    /// <summary>The longest timeout a call may have.</summary>
    internal static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>Refuses, naming the setting, a timeout that would end no call or every call at once.</summary>
    internal static void Check(TimeSpan timeout, string setting)
    {
        if (timeout <= TimeSpan.Zero || timeout > Longest)
        {
            throw new ArgumentException(setting + " must be longer than zero and at most " + Longest + ": " + timeout, nameof(timeout));
        }
    }
}
