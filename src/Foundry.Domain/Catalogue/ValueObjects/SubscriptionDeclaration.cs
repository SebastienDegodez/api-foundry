using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What a team declared it is subscribed to, and when (FR-303, NFR-03).</summary>
public sealed record SubscriptionDeclaration(SubscriptionTarget Target, DateTimeOffset DeclaredAt)
{
    /// <summary>Whether it covers this operation of this API.</summary>
    public bool Covers(ApiName api, OperationName operation) => Target.Covers(api, operation);

    /// <summary>Whether it is to this API, whole or one of its operations.</summary>
    public bool IsTo(ApiName api) => Target.Api == api;
}
