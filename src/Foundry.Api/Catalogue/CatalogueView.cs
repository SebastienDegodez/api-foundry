using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue as JSON: each API with its name, version, protocol, owner (<c>team</c>, <c>common</c> or
/// <c>unknown</c>, and its teams) and import date, written <c>null</c> when Microcks gave none. <c>unknown</c> is only an
/// owner Foundry cannot tell, never a common API. Then its last verification (NFR-03): the date of the last pass, how many
/// whole minutes ago it ran at the clock of the instance (both <c>null</c> before the first pass), whether it is stale;
/// the protocols the protocol filter offers; and the « Changements récents » panel (FR-301): each comparison kept, the most
/// recent first, its API, the version in force and the version proposed, how many changes break a consumer, and when it
/// was compared.
/// </summary>
internal sealed record CatalogueView(
    IReadOnlyList<CatalogueApiView> Apis,
    DateTimeOffset? VerifiedAt,
    long? AgeMinutes,
    bool Stale,
    IReadOnlyList<string> Protocols,
    IReadOnlyList<RecentChangeView> RecentChanges)
{
    public static CatalogueView Of(CatalogueViewModel catalogue) =>
        new([.. catalogue.Apis.Select(api => new CatalogueApiView(
            api.Api.Name.Value, api.Api.Version.Value, api.Protocol, CatalogueOwnerView.Of(api.Owner), api.ImportedAt))],
            catalogue.VerifiedAt, catalogue.Age is { } age ? (long)age.TotalMinutes : null, catalogue.Stale,
            [.. catalogue.Protocols.Select(protocol => protocol.Name)],
            [.. catalogue.RecentChanges.Select(change => new RecentChangeView(
                change.Api.Value, change.CurrentVersion, change.ProposedVersion, change.Breaking, change.ComparedAt))]);
}

/// <summary>A line of the « Changements récents » panel as JSON.</summary>
internal sealed record RecentChangeView(string Api, string CurrentVersion, string ProposedVersion, int Breaking, DateTimeOffset ComparedAt);

/// <summary>An API of the catalogue as JSON.</summary>
internal sealed record CatalogueApiView(string Name, string Version, string Protocol, CatalogueOwnerView Owner, DateTimeOffset? ImportedAt);

/// <summary>The owner of an API of the catalogue as JSON: its kind and its teams.</summary>
internal sealed record CatalogueOwnerView(string Kind, IReadOnlyList<string> Teams)
{
    public static CatalogueOwnerView Of(ApiOwner owner) => new(KindOf(owner), [.. owner.Teams.Select(team => team.Value)]);

    private static string KindOf(ApiOwner owner) => owner.IsUnknown() ? "unknown" : owner.IsCommon() ? "common" : "team";
}
