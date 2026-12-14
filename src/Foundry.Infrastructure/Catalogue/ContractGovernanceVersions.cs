using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IContractVersions"/> (FR-301): asks Contract governance's published
/// <see cref="IContractIdentities"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ContractGovernanceVersions(IContractIdentities versions) : IContractVersions
{
    public IdentifiedContract? Identify(string content) => versions.Identify(content);
}
