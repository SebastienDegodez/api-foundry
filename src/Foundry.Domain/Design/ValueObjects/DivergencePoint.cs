using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One divergence of an API: its operation, as the contract writes it, and its key, the place and the rule that found
/// it (E2.9).
/// </summary>
public sealed record DivergencePoint(OperationKey Operation, DivergenceKey Key);
