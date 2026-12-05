namespace Foundry.Domain.Design;

/// <summary>
/// The references a reader could not resolve, in contract order. No scenario of story #23 reads them; the contract audit
/// (#25) will.
/// </summary>
public sealed class UnresolvedReferences
{
    private readonly IReadOnlyList<UnresolvedReference> references;

    public UnresolvedReferences(IReadOnlyList<UnresolvedReference> references)
    {
        this.references = [.. references];
    }
}
