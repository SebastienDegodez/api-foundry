namespace Foundry.Domain.Catalogue;

/// <summary>An operation a proposed version breaks, and the services of the team noticed that call it (FR-303): names only.</summary>
public sealed record NoticedOperation(OperationName Operation, CallingServices Services);
