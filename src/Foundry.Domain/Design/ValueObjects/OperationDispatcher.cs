using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The dispatcher an APIMetadata file fixes for one operation.</summary>
public sealed record OperationDispatcher(OperationKey Operation, MicrocksDispatcher Dispatcher);
