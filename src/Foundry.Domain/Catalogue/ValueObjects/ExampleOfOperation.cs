using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An example of an operation: its key (<c>POST /refunds</c>) and its name.</summary>
public sealed record ExampleOfOperation(OperationKey Operation, string Name);
