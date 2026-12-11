namespace Foundry.Domain.Catalogue;

/// <summary>The kind of what changed, as <c>diff.classifier v1</c> names it: <c>property</c>, <c>enum-value</c> (FR-301).</summary>
public sealed record ChangeKind(string Text);
