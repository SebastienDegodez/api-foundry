using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>The gap answers of an instance with no AI: no team space allows an AI provider, so the design stands as the designer gives it.</summary>
internal sealed class NoGapAnswers : IExampleGapAnswers
{
    public ValueTask<ExampleDesign> DesignAsync(
        Foundry.Domain.Proposal.ProposalId proposalId, ExampleDesigner designer, IExampleContract contract, ValueResolution resolution, CancellationToken cancellationToken) =>
        ValueTask.FromResult(designer.Design(contract, resolution));
}
