namespace Foundry.Domain.Design;

/// <summary>
/// A transition the named examples of the contract describe, and the operation that makes it (E3.5): <c>POST
/// /orders/{orderId}/payments</c> moves an order from <c>PENDING</c> to <c>PAID</c>.
/// </summary>
public sealed record DescribedTransition(StateTransition Transition, WorkflowOperation Operation);
