using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>The entry point submits the draft a generation answered: it builds the command of the proposal context from the published drafts.</summary>
internal static class ProposedExamplesSubmission
{
    public static SubmitProposalCommand ToSubmission(this ProposedExamples draft) =>
        new(
            new ProposalId(draft.ProposalId),
            draft.TeamSpaceId,
            draft.ApiName,
            draft.ApiVersion,
            draft.FileStem,
            draft.Files,
            draft.Items,
            draft.Uncovered,
            draft.Notices,
            draft.Notes,
            draft.Contract);
}
