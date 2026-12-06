namespace Foundry.Domain.Design;

/// <summary>
/// Where a lifecycle starts (E3.5): an operation other than <c>GET</c>, without path parameter, whose named example
/// answers that state (<c>POST /orders</c> creates an order <c>PENDING</c>).
/// </summary>
public sealed record LifecycleStart(string State, WorkflowOperation Operation);
