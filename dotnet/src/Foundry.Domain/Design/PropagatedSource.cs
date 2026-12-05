namespace Foundry.Domain.Design;

/// <summary>
/// Where a propagated value comes from, the expression the step writes (<c>$steps.createOrder.outputs.orderId</c>), and
/// the value the earlier step's example answers there (<c>ORD-104233</c>).
/// </summary>
public sealed record PropagatedSource(string Expression, string Value);
