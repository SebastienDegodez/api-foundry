using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A sequence of a generated document: its elements in their order.</summary>
public sealed record DocumentSequence(ValueList<IDocumentNode> Elements) : IDocumentNode;
