using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The types observed at a place, each with its count, the largest first, a masked value never one (E2.15). Two types
/// or more, <c>null</c> aside, are a conflict that Foundry never decides (PRD §8).
/// </summary>
public sealed record KindShares
{
    public KindShares(IEnumerable<KindShare> shares)
    {
        Shares = [.. shares.OrderByDescending(share => share.Count)];
    }

    public ValueList<KindShare> Shares { get; }

    /// <summary>Whether two types or more, <c>null</c> aside, were observed.</summary>
    public bool Conflict() => Definite().Count > 1;

    internal IReadOnlyList<KindShare> Definite() => [.. Shares.Where(share => share.Kind.Definite())];

    internal bool Has(ObservedKind kind) => Shares.Any(share => share.Kind == kind);

    internal DocumentSequence ConflictNode() => new([.. Definite().Select(share => (IDocumentNode)share.Node())]);
}
