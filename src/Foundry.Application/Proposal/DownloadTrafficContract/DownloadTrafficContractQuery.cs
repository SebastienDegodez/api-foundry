using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the file of the OpenAPI document consolidated from the traffic of one flow, only as previewed:
/// <c>Previewed</c> is the digest of the preview the person read (E2.4, E1.10).
/// </summary>
public sealed record DownloadTrafficContractQuery(TeamSpaceId TeamSpaceId, string Flow, string Previewed);
