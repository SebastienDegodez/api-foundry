namespace Foundry.Domain.Design;

/// <summary>A whole number of a generated document, such as a count of calls.</summary>
public sealed record DocumentNumber(long Value) : IDocumentNode;
