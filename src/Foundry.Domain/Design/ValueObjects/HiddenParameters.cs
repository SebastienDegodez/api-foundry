using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The query parameters a consolidated document never names, as Traffic observation reads a credential (§11 Données):
/// these names, without case.
/// </summary>
public sealed record HiddenParameters
{
    private readonly HashSet<string> names;

    public HiddenParameters(IEnumerable<string> names)
    {
        this.names = names.Select(PlainText.LowerCaseRoot).ToHashSet(StringComparer.Ordinal);
    }

    public IReadOnlySet<string> Names => names;

    public bool Equals(HiddenParameters? other) => other is not null && names.SetEquals(other.names);

    public override int GetHashCode() => names.Aggregate(0, (hash, name) => hash + StringComparer.Ordinal.GetHashCode(name));

    internal bool Hides(string name) => names.Contains(PlainText.LowerCaseRoot(PlainText.Strip(name)));
}
