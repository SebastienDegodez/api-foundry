using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A query parameter name, observed on the calls of one operation.</summary>
public sealed record ParameterKey(OperationKey Operation, string Name);
