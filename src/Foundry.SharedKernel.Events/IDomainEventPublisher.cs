namespace Foundry.SharedKernel.Events;

/// <summary>
/// The port a use case publishes its events through, after its commit. The adapter runs the handlers of the event's type; a
/// failing handler does not refuse the command that published the event.
/// </summary>
public interface IDomainEventPublisher
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent;
}
