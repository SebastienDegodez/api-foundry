using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Where a coverage gap is: the operation, and the field (empty for the whole operation).</summary>
public sealed record GapLocation(OperationKey Operation, string Field);
