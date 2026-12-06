using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the contract with the links deduced from traffic added, only as the person previewed it (<c>Previewed</c>, the
/// SHA-256 of the patched contract) (E3.7).
/// </summary>
public sealed record DownloadContractLinksQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features, string Previewed);
