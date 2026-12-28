namespace Foundry.Domain.Access;

/// <summary>The calls asked with an idempotency key, shared by every replica: one no longer remembered reads as none.</summary>
public interface IRepeatableCallRepository
{
    Task<RepeatableCall?> FindAsync(RepeatableCallId id, CancellationToken cancellationToken);

    /// <summary>Remembers a call that starts, until this instant.</summary>
    /// <exception cref="FirstCallRunningException">Another one took the key first, on this replica or another.</exception>
    Task AddAsync(RepeatableCall repeatable, DateTimeOffset until, CancellationToken cancellationToken);

    /// <summary>Remembers this end of a call, until this instant.</summary>
    Task SaveAsync(RepeatableCall repeatable, DateTimeOffset until, CancellationToken cancellationToken);

    Task RemoveAsync(RepeatableCallId id, CancellationToken cancellationToken);
}
