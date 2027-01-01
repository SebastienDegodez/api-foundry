using Foundry.Application.Proposal;
using Foundry.SharedKernel.Events;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The publisher of the domain events as the tests build it: it keeps every event published, in order, and runs the
/// handlers of the pinned opening of a pull request it is given, as the in-process publisher does: a failing handler
/// never fails the command that published the event.
/// </summary>
internal sealed class PublishedEvents(params IDomainEventHandler<ProposalPullRequestOpened>[] openings) : IDomainEventPublisher
{
    public List<IDomainEvent> Published { get; } = [];

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        cancellationToken.ThrowIfCancellationRequested();
        Published.Add(domainEvent);
        if (domainEvent is not ProposalPullRequestOpened opened)
        {
            return;
        }

        foreach (var handler in openings)
        {
            try
            {
                await handler.HandleAsync(opened, cancellationToken);
            }
            catch (Exception failure) when (failure is not OperationCanceledException and not OutOfMemoryException)
            {
                // The in-process publisher logs it; the opening stands.
            }
        }
    }
}
