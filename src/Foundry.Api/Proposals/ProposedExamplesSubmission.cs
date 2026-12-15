using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>The entry point submits the draft a generation answered: it builds the command of the proposal context from the published drafts.</summary>
internal static class ProposedExamplesSubmission
{
    public static SubmitProposalCommand ToSubmission(this ProposedExamples draft) =>
        new(
            ProposalId: new ProposalId(draft.ProposalId),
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
}
