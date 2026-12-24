using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: who manages the partners for the owner team of an API confirms the opening an import proposed, or dismisses it, by a
/// traced decision (FR-601); their name and the identifier given by the entry point.
/// </summary>
public sealed record AnswerPartnerProposalCommand(PartnerDecisionId Id, PartnerOpening Opening, bool Confirmed, PartnerDecider By);
