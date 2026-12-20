using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The « Fiabilité du catalogue » panel (FR-102, FR-104, EP-001-S20): how far the whole catalogue meets reality, whatever
/// the filters chosen, as Foundry counts it: the REST contracts confronted with the recette traffic of the window of the
/// divergences, among every REST API with a contract; the examples verified, reviewed and replayed with success in
/// Microcks; the APIs with an owner, a team or common, among every API. The page counts nothing again.
/// </summary>
public sealed record CatalogueReliabilityViewModel(CatalogueShareViewModel TrafficConfronted, int ReplayedExamples, CatalogueShareViewModel Owned)
{
    /// <summary>The panel of this whole catalogue.</summary>
    public static CatalogueReliabilityViewModel Of(CatalogueEntries catalogue) => new(
        new(catalogue.ConfrontedContractCount(), catalogue.ContractCount()),
        catalogue.VerifiedExampleCount(),
        new(catalogue.OwnedCount(), catalogue.Count()));
}

/// <summary>A count among a total: « 21 / 24 ».</summary>
public sealed record CatalogueShareViewModel(int Count, int Of);
