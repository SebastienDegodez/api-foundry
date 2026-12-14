using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The sources of a correction, forwarded as they are: the clock and the example editing; no decision is made here.</summary>
internal sealed class ProposalCorrectionSources(IDecisionClock clock, ExampleEditing editing) : ICorrectionSources
{
    public DateTimeOffset Now() => clock.Now();

    public ExampleEditing Editing() => editing;
}
