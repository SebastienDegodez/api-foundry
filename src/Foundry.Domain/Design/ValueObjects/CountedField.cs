using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The calls a body field the operation declares appears in: its part and its path, never its value (FR-103).</summary>
public sealed record CountedField(OperationKey Operation, DivergencePlace Field) : ICountedTraffic;
