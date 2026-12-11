namespace Foundry.Domain.Catalogue;

/// <summary>An operation a proposed version changes, with its changes (FR-301).</summary>
public sealed record ChangedOperation(OperationName Name, OperationChanges Changes);
