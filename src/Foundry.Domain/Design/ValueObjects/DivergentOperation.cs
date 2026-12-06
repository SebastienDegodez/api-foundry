using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An operation whose calls diverge from its contract, and its tally (E2.9).</summary>
public sealed record DivergentOperation(OperationKey Operation, OperationTally Tally);
