using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A team space subscribed by declaration (FR-303, NFR-03): the team and what it declared.</summary>
public sealed record ApiSubscription(TeamSpaceId Team, SubscriptionDeclaration Declaration)
{
    /// <summary>Whether it covers this operation of this API.</summary>
    public bool Covers(ApiName api, OperationName operation) => Declaration.Covers(api, operation);

    /// <summary>Whether it is one of this team space to this API.</summary>
    public bool IsOf(TeamSpaceId team, ApiName api) => Team == team && Declaration.IsTo(api);

    /// <summary>When it was declared.</summary>
    public DateTimeOffset DeclaredAt() => Declaration.DeclaredAt;
}
