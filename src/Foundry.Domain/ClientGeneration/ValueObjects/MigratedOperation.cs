namespace Foundry.Domain.ClientGeneration;

/// <summary>An operation the portal compared: its name, the <c>operationId</c> when the contract gives one (<c>orders.get</c>), and its address (FR-505).</summary>
public sealed record MigratedOperation(string Name, OperationAddress Address);
