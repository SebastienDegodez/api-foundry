using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IContractCompatibility"/> (FR-301, E1.14): asks Contract governance's published
/// <see cref="IContractCompatibilities"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ContractGovernanceCompatibility(IContractCompatibilities compatibility) : IContractCompatibility
{
    public ContractCompatibilityViewModel Classify(string current, string proposed) => compatibility.Classify(current, proposed);
}
