using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IContractCompatibility"/> (FR-301, E1.14): asks Contract governance's published
/// <see cref="ClassifyCompatibilityUseCase"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ContractGovernanceCompatibility(ClassifyCompatibilityUseCase compatibility) : IContractCompatibility
{
    public ContractCompatibilityViewModel Classify(string current, string proposed) => compatibility.Classify(current, proposed);
}
