using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Refusal: a right on a single API is given and explained in the team space that owns it alone (A2.2). An API the catalogue
/// does not hold, one of another team, one without owner and one private to a team of which the caller is not are refused alike, so that
/// a private API is never told to exist.
/// </summary>
public sealed class ApiNotOwnedBySpaceException(ApiName api, TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiNotOwnedBySpace";

    public ApiName Api { get; } = api;

    public TeamSpaceId Space { get; } = space;
}
