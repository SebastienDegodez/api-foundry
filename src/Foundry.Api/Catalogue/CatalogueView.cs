using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue as JSON: each API with its name, version, protocol, owner (<c>team</c>, <c>common</c> or
/// <c>unknown</c>, and its teams) and import date. Skeleton of DISTILL: the APIs come with DELIVER.
/// </summary>
internal sealed record CatalogueView(IReadOnlyList<CatalogueApiView> Apis)
{
    public static CatalogueView Of(CatalogueViewModel catalogue) => new([]);
}

/// <summary>An API of the catalogue as JSON.</summary>
internal sealed record CatalogueApiView(string Name, string Version, string Protocol, CatalogueOwnerView Owner, DateTimeOffset? ImportedAt);

/// <summary>The owner of an API of the catalogue as JSON: its kind and its teams.</summary>
internal sealed record CatalogueOwnerView(string Kind, IReadOnlyList<string> Teams);
