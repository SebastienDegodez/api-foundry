using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation of the contract in force as a person discovers it from the command line (FR-501): its name, and the fields of
/// its request they fill when they call it.
/// </summary>
public sealed record OperationSignature(OperationName Name, CallableFields Fields);

/// <summary>An argument of an operation: where it goes, its name, and whether every call gives it.</summary>
public sealed record OperationArgument(CallableSpot Spot, bool Required);
