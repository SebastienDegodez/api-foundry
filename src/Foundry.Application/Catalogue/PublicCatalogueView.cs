using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The « public » view of the catalogue (A5.2): the APIs whose visibility is public, as the last projection wrote them, and
/// the date of the pass it was written from; none of the internal view's facts of a team (owner, traffic, divergences,
/// audit, examples). Anyone reads it, without signing in. The shape is the one stored: its property names are the stored
/// JSON, which must not change.
/// </summary>
public sealed record PublicCatalogueView(DateTimeOffset? VerifiedAt, IReadOnlyList<PublicApiView> Apis)
{
    /// <summary>Before the first projection: no API, no date.</summary>
    public static PublicCatalogueView Empty { get; } = new(null, []);

    /// <summary>The public API of this name; none when no public API has it.</summary>
    public PublicApiView? Named(ApiName api) => Apis.FirstOrDefault(published => published.Name == api.Value);

    /// <summary>The same view without the APIs that may not be shown now (A4.2).</summary>
    public PublicCatalogueView Showing(ApisShownOutside shown) => this with { Apis = [.. Apis.Where(published => shown.Hold(new ApiName(published.Name)))] };
}

/// <summary>
/// A public API: its name, its version in force and its protocol (<c>REST</c>, <c>EVENT</c>, <c>GRAPHQL</c>), and the
/// operations its contract describes, as the catalogue kept them; none when it kept none.
/// </summary>
public sealed record PublicApiView(string Name, string Version, string Protocol, CatalogueOperationDescription? Operations);
