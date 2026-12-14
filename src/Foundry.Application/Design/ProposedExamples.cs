using Foundry.Application.Shared.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// The draft an example generation answers (E1.5): the proposal the designed examples would make, written as files, review
/// items, gaps and notes. The generation writes nothing; the entry point submits the draft with
/// <see cref="SubmitProposalUseCase"/>, the proposal being created there.
/// </summary>
public sealed record ProposedExamples(SubmitProposalCommand Submission);
