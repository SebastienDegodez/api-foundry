using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query of the catalogue: what the passes kept of the examples and of the comparisons of an API and who owns it when it is asked, in numbers
/// alone, so that another context counts what they bring. It checks no right. Implemented by <c>ApiCoverages</c> of the catalogue.
/// </summary>
public interface IApiCoverages
{
    /// <summary>
    /// What the examples of this API cover, in the version the catalogue shows, as last known: a pass that cannot read them leaves what
    /// the one before told. None for an API without an OpenAPI contract, and
    /// while something of it was never read: its operations, its deliveries, the examples Microcks holds; nor while nobody can tell who owns it.
    /// </summary>
    Task<ApiCoverage?> OfAsync(ApiName api, CancellationToken cancellationToken);
}

/// <summary>
/// The operations of an API, how many of them the mock of Microcks answers, how many have an example a person reviewed, a merged
/// pull request delivered and Microcks imported; and whether a team owns the API.
/// </summary>
public sealed record ApiCoverage(int Operations, int Mocked, int Reviewed, bool Owned)
{
    /// <summary>The last hour of the traffic last compared with the contract of this version; none when none ever was.</summary>
    public DateTimeOffset? ComparedAt { get; init; }

    /// <summary>Whether its team settled every divergence this comparison found: accepted, or no longer observed once corrected.</summary>
    public bool Settled { get; init; }

    /// <summary>Whether Foundry told what changed since the version before this one; none when it knows none, or can no longer tell.</summary>
    public bool? ChangesTold { get; init; }
}
