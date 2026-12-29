namespace Foundry.Domain.Catalogue;

/// <summary>What changed, as <c>diff.classifier v1</c> names it: its kind (<c>enum-value</c>) and its value (<c>PARTIALLY_REFUNDED</c>), empty when it has none.</summary>
public sealed record ChangeFacet(ChangeKind Kind, ChangeValue Value)
{
    internal bool IsOfKind(string kind) => Kind.Text == kind;

    /// <summary>The same, without its value when it is <paramref name="hidden"/>.</summary>
    internal ChangeFacet Without(Predicate<string> hidden) => hidden(Value.Text) ? this with { Value = new ChangeValue(string.Empty) } : this;

    internal IEnumerable<string> Fingerprint() => [Kind.Text, Value.Text];
}
