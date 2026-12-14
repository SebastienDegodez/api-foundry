using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Rank 6 of PRD §9 (E4.5), read side: the design of a proposal takes again the answers <see cref="AiGapFilling"/> resolved
/// for its gaps in the same request, and asks no AI, writes no journal and no output. A proposal with no answer (a team
/// space that allows no AI, one whose provider the instance does not enable, a design with no gap) has the design of ranks 1
/// to 5. The static holds no port: the adapter that serves <see cref="IExampleGapAnswers"/> hands over its read as a method group.
/// </summary>
public static class StoredGapAnswers
{
    public static async ValueTask<ExampleDesign> DesignAsync(
        Func<Foundry.Domain.Proposal.ProposalId, CancellationToken, ValueTask<IReadOnlyList<AnsweredGap>>> answersOf,
        Foundry.Domain.Proposal.ProposalId proposalId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, CancellationToken cancellationToken)
    {
        var answers = await answersOf(proposalId, cancellationToken);
        return designer.Design(contract, answers.Count == 0 ? resolution : resolution.With(ValueGaps.Accepted(answers)));
    }
}
