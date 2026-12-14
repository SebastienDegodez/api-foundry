using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Query of Contract governance's open host service: the minimal patch that brings one API's contract in line with its
/// traffic, once judged outdated (E2.10, E2.13, E1.15).
/// </summary>
public sealed record UpdateContractToTrafficQuery(TeamSpaceId TeamSpaceId, ApiIdentity Api);
