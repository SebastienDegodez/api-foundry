namespace Foundry.Domain.Catalogue;

/// <summary>The part of an operation a change sits in, as <c>diff.classifier v1</c> writes it: <c>request</c> or the response status (FR-301).</summary>
public sealed record MessagePart(string Text);
