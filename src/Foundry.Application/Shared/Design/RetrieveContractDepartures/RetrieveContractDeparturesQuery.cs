using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query of Test design's open host service, for Contract governance: what the contract of one API departs from in its
/// traffic, once judged outdated (E2.10, E2.13).
/// </summary>
public sealed record RetrieveContractDeparturesQuery(TeamSpaceId TeamSpaceId, ApiIdentity Api);
