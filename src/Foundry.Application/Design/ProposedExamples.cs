using Foundry.Application.Proposal.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The draft an example generation answers (E1.5): the proposal the designed examples would make, written as files, review
/// items, gaps and notes, in the published drafts of the proposal context. The generation writes nothing; the entry point
/// submits the draft to the proposal context, the proposal being created there.
/// </summary>
public sealed record ProposedExamples(
    string ProposalId,
    TeamSpaceId TeamSpaceId,
    string ApiName,
    string ApiVersion,
    string FileStem,
    ValueList<SubmittedFile> Files,
    ValueList<ReviewItemDraft> Items,
    ValueList<CoverageGapDraft> Uncovered,
    ValueList<SubmittedNotice> Notices,
    ValueList<ProposalNoteDraft> Notes,
    SubmittedFile Contract);
