using Foundry.Application.Design;
using Foundry.Application.Shared.Proposal;

namespace Foundry.UnitTest.Design;

/// <summary>
/// What the entry points do with the draft an example generation answers: they submit it as a proposal with
/// <see cref="SubmitProposalUseCase"/>, none when the generation drafted none.
/// </summary>
internal static class SubmittedExamples
{
    internal static async Task SubmittedIn(this ValueTask<ProposedExamples> draft, IUnitOfWork proposals, CancellationToken cancellationToken) =>
        await new SubmitProposalUseCase(proposals).HandleAsync((await draft).Submission, cancellationToken);

    internal static async Task SubmittedIfDrafted(this ValueTask<ProposedExamples?> draft, IUnitOfWork proposals, CancellationToken cancellationToken)
    {
        if (await draft is { } drafted)
        {
            await new SubmitProposalUseCase(proposals).HandleAsync(drafted.Submission, cancellationToken);
        }
    }
}
