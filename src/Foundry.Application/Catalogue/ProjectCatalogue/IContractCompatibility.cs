using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301, E1.14): how a proposed contract text changes the one in force for
/// its consumers, classified by <c>diff.classifier v1</c> as Contract governance publishes it; <c>unavailable</c> when a
/// text cannot be read or classified. Owned by the catalogue: the adapter asks the published use case.
/// </summary>
public interface IContractCompatibility
{
    ContractCompatibilityViewModel Classify(string current, string proposed);
}
