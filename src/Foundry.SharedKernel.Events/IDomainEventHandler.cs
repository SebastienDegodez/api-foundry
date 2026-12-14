namespace Foundry.SharedKernel.Events;

/// <summary>
/// Reacts to one domain event in the context that owns the reaction. Every handler is registered explicitly with the
/// dependency injection container: the publisher never scans the assembly (Native AOT).
/// </summary>
public interface IDomainEventHandler<TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
