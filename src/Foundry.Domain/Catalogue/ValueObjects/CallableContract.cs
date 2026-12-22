namespace Foundry.Domain.Catalogue;

/// <summary>What the contract in force says of an operation a person calls: the fields of its request (FR-501), and the statuses it declares for its answers (FR-503).</summary>
public sealed record CallableContract(CallableFields Fields, DeclaredStatuses Responses);
