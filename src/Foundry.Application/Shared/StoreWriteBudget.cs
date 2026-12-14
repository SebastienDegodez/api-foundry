namespace Foundry.Application.Shared;

/// <summary>How long a write into a store may take and the clock that measures it: <see cref="WriteBudget.StoreWrite"/> on the system clock unless a test gives its own.</summary>
public sealed record StoreWriteBudget(TimeSpan Duration, TimeProvider Clock)
{
    public static StoreWriteBudget Default { get; } = new(WriteBudget.StoreWrite, TimeProvider.System);

    /// <summary>A budget that starts now.</summary>
    public WriteBudget Start() => new(Duration, Clock);
}
