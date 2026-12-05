namespace Foundry.Application.Languages;

/// <summary>What a reviewer sees of a proposal: the files it would deliver.</summary>
public sealed record ProposalViewModel(IReadOnlyList<ProposedFileViewModel> Files);
