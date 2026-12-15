using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A dispatcher an APIMetadata file of the API's folder already fixes for an operation: Foundry never replaces it (#626 AC-07).</summary>
public sealed record FixedDispatcher(OperationKey Operation, string File);
