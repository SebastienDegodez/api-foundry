using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue as JSON: each API with its name, version, protocol, owner (<c>team</c>, <c>common</c> or
/// <c>unknown</c>, and its teams) and import date, written <c>null</c> when Microcks gave none. <c>unknown</c> is only an
/// owner Foundry cannot tell, never a common API. Then its last verification (NFR-03): the date of the last pass, how many
/// whole minutes ago it ran at the clock of the instance (both <c>null</c> before the first pass), whether it is stale;
/// and the protocols the protocol filter offers. Each API carries the dated summary of its audit (EP-001-S03):
/// <c>audit</c>, its <c>errors</c>, <c>warnings</c>, <c>auditedAt</c> and <c>failedAt</c>, each <c>null</c> when there is
/// none; never its detail.
/// </summary>
internal sealed record CatalogueView(IReadOnlyList<CatalogueApiView> Apis, DateTimeOffset? VerifiedAt, long? AgeMinutes, bool Stale, IReadOnlyList<string> Protocols)
{
    public static CatalogueView Of(CatalogueViewModel catalogue) =>
        new([.. catalogue.Apis.Select(api => new CatalogueApiView(
            api.Api.Name.Value, api.Api.Version.Value, api.Protocol, CatalogueOwnerView.Of(api.Owner), api.ImportedAt, api.Audit))],
            catalogue.VerifiedAt, catalogue.Age is { } age ? (long)age.TotalMinutes : null, catalogue.Stale,
            [.. catalogue.Protocols.Select(protocol => protocol.Name)]);
}

/// <summary>An API of the catalogue as JSON.</summary>
internal sealed record CatalogueApiView(string Name, string Version, string Protocol, CatalogueOwnerView Owner, DateTimeOffset? ImportedAt, CatalogueAuditViewModel? Audit);

/// <summary>The owner of an API of the catalogue as JSON: its kind and its teams.</summary>
internal sealed record CatalogueOwnerView(string Kind, IReadOnlyList<string> Teams)
{
    public static CatalogueOwnerView Of(ApiOwner owner) => new(KindOf(owner), [.. owner.Teams.Select(team => team.Value)]);

    private static string KindOf(ApiOwner owner) => owner.IsUnknown() ? "unknown" : owner.IsCommon() ? "common" : "team";
}
