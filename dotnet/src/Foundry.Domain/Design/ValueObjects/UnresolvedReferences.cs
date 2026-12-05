using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The references a reader could not resolve, in contract order. No scenario of story #23 reads them; the contract audit
/// (#25) will.
/// </summary>
public sealed class UnresolvedReferences
{
    private readonly ValueList<UnresolvedReference> references;

    public UnresolvedReferences(IEnumerable<UnresolvedReference> references)
    {
        this.references = new ValueList<UnresolvedReference>(references);
    }
}
