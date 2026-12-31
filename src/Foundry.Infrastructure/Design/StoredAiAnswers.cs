using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Forwarding adapter of <see cref="IExampleGapAnswers"/>: it hands the read of the answers resolved for a proposal to
/// <see cref="StoredGapAnswers"/>, which decides. It asks no AI and writes nothing.
/// </summary>
internal sealed class StoredAiAnswers(IGapAnswersOfProposal answers) : IExampleGapAnswers
{
    public ValueTask<ExampleDesign> DesignAsync(
        Foundry.Domain.Proposal.ProposalId proposalId, ExampleDesigner designer, IExampleContract contract, ValueResolution resolution, CancellationToken cancellationToken) =>
        StoredGapAnswers.DesignAsync(answers.OfAsync, proposalId, designer, contract, resolution, cancellationToken);
}
