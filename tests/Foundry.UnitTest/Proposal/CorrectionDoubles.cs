using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.SharedKernel.Events;

namespace Foundry.UnitTest.Proposal;

/// <summary>The sources of a correction of a test: a clock and an example editing, forwarded as they are.</summary>
internal sealed class CorrectionSourcesDouble(IDecisionClock clock, ExampleEditing editing) : ICorrectionSources
{
    public DateTimeOffset Now() => clock.Now();

    public ExampleEditing Editing() => editing;
}

/// <summary>
/// The publisher of a test: a correction reaches the team memory handler of the test when one is given; no other event is
/// delivered. The failure logging belongs to the real publisher, tested apart.
/// </summary>
internal sealed class CorrectionEvents(RememberProposalCorrectionHandler? memory = null) : IDomainEventPublisher
{
    public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
        where TEvent : IDomainEvent =>
        domainEvent is ProposalItemCorrected corrected && memory is not null
            ? memory.HandleAsync(corrected, cancellationToken)
            : Task.CompletedTask;
}
