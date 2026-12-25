using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// All that the mocks of the partners are made from, told without the contracts nor the operations themselves (FR-604): the pass
/// of the catalogue, the revision of what it kept, what the owner teams decided, the companies, what is open to them, and the
/// names of the teams. Two passes with the same ones write the same mocks.
/// </summary>
internal sealed record MockInputs(
    DateTimeOffset ProjectedAt, string Contracts, MockDecisions Decided, ValueList<PartnerDeclaration> Companies, ValueList<PartnerOpening> Opened, ValueList<string> Teams);

/// <summary>What the owner teams decided for the partners: the openings and closings, and the masks.</summary>
internal sealed record MockDecisions(ValueList<PartnerDecision> Openings, ValueList<PartnerMaskDecision> Masks);
