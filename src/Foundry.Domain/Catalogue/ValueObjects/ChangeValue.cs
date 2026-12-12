namespace Foundry.Domain.Catalogue;

/// <summary>The value of what changed, as <c>diff.classifier v1</c> gives it: <c>PARTIALLY_REFUNDED</c>; empty when it has none (FR-301).</summary>
public sealed record ChangeValue(string Text);
