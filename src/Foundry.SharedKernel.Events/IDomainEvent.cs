namespace Foundry.SharedKernel.Events;

/// <summary>
/// A fact an aggregate raised that another context may react to, eventually (Vernon ch. 8, 13). The aggregate returns it;
/// the use case publishes it after the save through <see cref="IDomainEventPublisher"/>.
/// </summary>
public interface IDomainEvent
{
}
