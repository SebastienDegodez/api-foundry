namespace Foundry.Domain.Design;

/// <summary>
/// What the comparison of one call found, in the order it found it, at most one finding of each divergence so that a
/// divergence never counts a call twice, and what it could judge (E2.9).
/// </summary>
internal sealed class CallFindings
{
    private readonly OrderedDictionary<DivergenceKey, FindingDetail> findings = [];
    private readonly CallScopes scopes = new();

    internal void Found(DivergenceKey key, FindingDetail detail) => findings.TryAdd(key, detail);

    internal void Judge(string scope) => scopes.Judge(scope);

    /// <summary>A declared body field the call carries (FR-103).</summary>
    internal void MarkPresent(BodyFieldPlace field) => scopes.MarkPresent(field);

    /// <summary>The declared body fields the call carries (FR-103).</summary>
    internal IReadOnlySet<BodyFieldPlace> PresentFields() => scopes.PresentFields();

    internal void Unnamed(int count) => scopes.Unnamed(count);

    /// <summary>A body of the call not read.</summary>
    internal void Unread() => scopes.Unread();

    /// <summary>What a part of the same call, read in full, found.</summary>
    internal void Keep(CallFindings part)
    {
        foreach (var (key, detail) in part.findings)
        {
            Found(key, detail);
        }

        scopes.Keep(part.scopes);
    }

    internal IReadOnlyList<Finding> Findings() => [.. findings.Select(found => new Finding(found.Key, found.Value))];

    internal CallScopes Scopes() => scopes;
}
