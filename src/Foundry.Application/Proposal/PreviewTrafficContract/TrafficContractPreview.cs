using Foundry.Application.Shared.Design;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read Model: the consolidation of a flow, the name of its file, the SHA-256 of its document (what the download must still
/// hold), the verdict of the checks of E1.10 (E2.4) and the id of the contract it proposed to the team space, none when it
/// has no operation or the checks block it (FR-107). Evolution rule: additions only.
/// </summary>
public sealed record TrafficContractPreview(ConsolidatedContractViewModel Contract, string File, string Digest, DeliveryVerdict Checks, string? Proposal);
