namespace Foundry.Domain.Proposal;

/// <summary>
/// A link deduced from traffic, as the decision to add it sees it (E3.7): the <c>operationId</c> of its target, empty when
/// the target has no plain one, and whether Contract governance listed it among those it refused.
/// </summary>
public sealed record LinkCandidate(string TargetId, bool ListedRefused)
{
    /// <summary>A link whose target cannot be written, or that Contract governance refused, is refused.</summary>
    public bool IsRefused()
    {
        return TargetId.Length == 0 || ListedRefused;
    }
}
