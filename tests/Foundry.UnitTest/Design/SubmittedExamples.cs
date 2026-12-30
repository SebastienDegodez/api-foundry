using Foundry.UnitTest.Authorization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// What the entry points do with the draft an example generation answers: they submit it as a proposal with
/// <see cref="SubmitProposalUseCase"/>, none when the generation drafted none.
/// </summary>
internal static class SubmittedExamples
{
    internal static SubmitProposalCommand ToSubmission(this ProposedExamples draft) =>
        new(
            ProposalId: new Foundry.Domain.Proposal.ProposalId(draft.ProposalId),
            TeamSpaceId: draft.TeamSpaceId,
            ApiName: draft.ApiName,
            ApiVersion: draft.ApiVersion,
            FileStem: draft.FileStem,
            Files: draft.Files,
            Items: draft.Items,
            Uncovered: draft.Uncovered,
            Notices: draft.Notices,
            Notes: draft.Notes,
            Contract: draft.Contract);

    internal static async Task SubmittedIn(this ValueTask<ProposedExamples> draft, IUnitOfWork proposals, CancellationToken cancellationToken) =>
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync((await draft).ToSubmission(), cancellationToken);

    /// <summary>The pipeline generation, submitted as the entry point does: what it answers beside the draft is the contract it read.</summary>
    internal static async Task<IExampleContract> SubmittedIn(this ValueTask<PipelineExamples> generated, IUnitOfWork proposals, CancellationToken cancellationToken)
    {
        var examples = await generated;
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(examples.Draft.ToSubmission(), cancellationToken);
        return examples.Contract;
    }

    internal static async Task SubmittedIfDrafted(this ValueTask<ProposedExamples?> draft, IUnitOfWork proposals, CancellationToken cancellationToken)
    {
        if (await draft is { } drafted)
        {
            await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(drafted.ToSubmission(), cancellationToken);
        }
    }
}
