using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IContractVersions"/> (FR-301): asks Contract governance's published
/// <see cref="IdentifyContractVersionUseCase"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ContractGovernanceVersions(IdentifyContractVersionUseCase versions) : IContractVersions
{
    public IdentifiedContract? Identify(string content) => versions.Identify(content);
}
