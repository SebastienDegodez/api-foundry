using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A link the contract does not write, of the operation whose success response gives its values (<c>POST /orders</c>)
/// (E3.4).
/// </summary>
public sealed record ProducerLink(OperationKey Operation, TracedLink Link);
