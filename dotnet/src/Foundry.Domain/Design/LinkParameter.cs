namespace Foundry.Domain.Design;

/// <summary>
/// A parameter a link gives a value to, as written (<c>orderId</c> or <c>path.orderId</c>), and its runtime expression
/// (<c>$response.body#/id</c>).
/// </summary>
public sealed record LinkParameter(string Name, string Expression);
