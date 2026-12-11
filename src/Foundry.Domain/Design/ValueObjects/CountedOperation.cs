using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The calls of an operation (FR-102).</summary>
public sealed record CountedOperation(OperationKey Operation) : ICountedTraffic;
