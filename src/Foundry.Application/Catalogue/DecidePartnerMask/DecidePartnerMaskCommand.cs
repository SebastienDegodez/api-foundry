using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: a person of the owner team of an API masks an operation, a field or an example of it from every partner company,
/// or lifts the mask, by a traced decision (FR-602); the teams of the person read by the use case, their name and the
/// identifier given by the entry point.
/// </summary>
public sealed record DecidePartnerMaskCommand(PartnerDecisionId Id, ApiName Api, MaskedPart Part, PartnerMaskKind Kind, PartnerDecider By);
