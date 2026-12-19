using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a team is subscribed to (FR-303): an API, and one of its operations when the subscription covers that one alone,
/// named by its identifier or by its verb and path; none for the whole API.
/// </summary>
public sealed record SubscriptionTarget(ApiName Api, string? Operation)
{
    /// <summary>Whether it covers this operation of this API: the whole API, or the operation by either of its names.</summary>
    public bool Covers(ApiName api, OperationName operation) =>
        api == Api && (Operation is null || Operation == operation.Key.Value || Operation == operation.Identifier?.Text);
}
