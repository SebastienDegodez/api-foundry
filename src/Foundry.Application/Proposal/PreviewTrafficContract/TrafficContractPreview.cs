using Foundry.Application.Shared.Design;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read Model: the consolidation of a flow, the name of its file, the SHA-256 of its document (what the download must still
/// hold) and the verdict of the checks of E1.10 (E2.4).
/// </summary>
public sealed record TrafficContractPreview(ConsolidatedContractViewModel Contract, string File, string Digest, DeliveryVerdict Checks);
