using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The operation an observed call belongs to, and its path values.</summary>
public sealed record OperationMatch(OperationKey Operation, PathValues Values);
