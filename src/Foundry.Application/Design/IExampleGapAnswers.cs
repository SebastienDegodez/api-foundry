using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Port, read only: the design of the examples of a generation, its gaps filled with the AI answers resolved for its
/// proposal (E4.4, E4.5, E1.7). It asks no AI and writes nothing: the answers are asked and kept by the command that
/// fills the gaps (<see cref="IExampleGapFilling"/>), under the id of the proposal.
/// </summary>
public interface IExampleGapAnswers
{
    /// <summary>The design with the answers resolved for this proposal that its gaps accept, or without AI when it has none.</summary>
    ValueTask<ExampleDesign> DesignAsync(
        Foundry.Domain.Proposal.ProposalId proposalId, ExampleDesigner designer, IExampleContract contract, ValueResolution resolution, CancellationToken cancellationToken);
}
