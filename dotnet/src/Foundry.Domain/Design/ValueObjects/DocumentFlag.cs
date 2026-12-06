namespace Foundry.Domain.Design;

/// <summary>A boolean of a generated document, such as <c>required: true</c>.</summary>
public sealed record DocumentFlag(bool Value) : IDocumentNode;
