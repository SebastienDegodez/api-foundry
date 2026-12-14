using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command of the open host service: submit a proposal for human decision, with what the submitting context could not
/// cover, the notices of its producer (E1.2, E1.5, E1.10) and its notes about the whole proposal (story #55).
/// </summary>
public sealed record SubmitProposalCommand(
    ProposalId ProposalId,
    TeamSpaceId TeamSpaceId,
    string ApiName,
    string ApiVersion,
    string FileStem,
    ValueList<SubmittedFile> Files,
    ValueList<ReviewItemDraft> Items,
    ValueList<CoverageGapDraft> Uncovered,
    ValueList<SubmittedNotice> Notices,
    ValueList<ProposalNoteDraft> Notes,
    SubmittedFile? Contract)
{
    /// <summary>A submission that does not give the contract it is designed from: the OpenAPI and operation-key checks of E1.10 then fail.</summary>
    public SubmitProposalCommand(
        ProposalId proposalId,
        TeamSpaceId teamSpaceId,
        string apiName,
        string apiVersion,
        string fileStem,
        ValueList<SubmittedFile> files,
        ValueList<ReviewItemDraft> items,
        ValueList<CoverageGapDraft> uncovered,
        ValueList<SubmittedNotice> notices,
        ValueList<ProposalNoteDraft> notes)
        : this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, uncovered, notices, notes, null)
    {
    }

    /// <summary>A submission that covers everything it was asked and reports nothing.</summary>
    public SubmitProposalCommand(
        ProposalId proposalId,
        TeamSpaceId teamSpaceId,
        string apiName,
        string apiVersion,
        string fileStem,
        ValueList<SubmittedFile> files,
        ValueList<ReviewItemDraft> items)
        : this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, [], [], [])
    {
    }

    /// <summary>A submission whose producer reports nothing about the proposal as a whole.</summary>
    public SubmitProposalCommand(
        ProposalId proposalId,
        TeamSpaceId teamSpaceId,
        string apiName,
        string apiVersion,
        string fileStem,
        ValueList<SubmittedFile> files,
        ValueList<ReviewItemDraft> items,
        ValueList<CoverageGapDraft> uncovered,
        ValueList<SubmittedNotice> notices)
        : this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, uncovered, notices, [])
    {
    }
}
