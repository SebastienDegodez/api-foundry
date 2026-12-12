namespace Foundry.Domain.Catalogue;

/// <summary>The sign of a change, as <c>diff.classifier v1</c> writes it: <c>removed</c> or <c>added</c> (FR-301).</summary>
public sealed record ChangeSign(string Text);
