using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IContractCompatibility"/> (FR-301, E1.14): asks Contract governance's published
/// <see cref="IContractCompatibilities"/> and translates the answer into the catalogue's own record, field by field. The
/// composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class ContractGovernanceCompatibility(IContractCompatibilities compatibility) : IContractCompatibility
{
    public async ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
        Answered(await compatibility.ClassifyAsync(current, proposed, cancellationToken));

    private static CatalogueCompatibility Answered(ContractCompatibilityViewModel answer) => new(
        answer.Algorithm,
        answer.Compatibility,
        answer.CurrentVersion,
        answer.SuggestedVersion,
        [.. answer.Changes.Select(change => new CatalogueCompatibilityChange(
            change.Operation, change.Part, change.Location, change.Kind, change.Value, change.Sign, change.Verdict))])
    {
        NotCompared = [.. answer.NotCompared.Select(place => new CatalogueUncomparedPlace(place.Operation, place.Part, place.Location, place.Kind, place.Value))],
        Reached = [.. answer.Reached.Select(type => new CatalogueReachedType(type.Type, type.Operations))],
    };
}
