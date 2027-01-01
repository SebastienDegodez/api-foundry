namespace Foundry.Domain.Design;

/// <summary>What was read of an observed call, or why it was not; neither for one that does not question the API.</summary>
public sealed record CallReading<TRead>(TRead? Read, UnreadReason? Reason)
    where TRead : class
{
    public static implicit operator CallReading<TRead>(TRead read) => new(read, null);

    public static implicit operator CallReading<TRead>(UnreadReason? reason) => new(null, reason);

    /// <summary>What is read next of what was; the same reason when nothing was.</summary>
    public CallReading<TNext> Then<TNext>(Func<TRead, CallReading<TNext>> next)
        where TNext : class => Read is null ? Reason : next(Read);
}
