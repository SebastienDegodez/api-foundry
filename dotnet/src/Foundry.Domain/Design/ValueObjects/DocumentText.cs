namespace Foundry.Domain.Design;

/// <summary>A text of a generated document, written as a string whatever it holds.</summary>
public sealed record DocumentText(string Value) : IDocumentNode;
