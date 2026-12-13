using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>Published read model: the links a team space declares (E3.4), in file order. Evolution rule: additions only.</summary>
public sealed record TeamLinks(ValueList<TeamLinks.TeamLinkView> Links)
{
    /// <summary>
    /// One declared link: the operation whose response gives the value (<c>POST /orders/{orderId}/payments</c>), the
    /// operation it leads to (<c>GET /payments/{paymentId}</c>) and the value of each parameter.
    /// </summary>
    public sealed record TeamLinkView(string Operation, string Target, ValueList<ParameterView> Parameters);

    /// <summary>A parameter of the target and its runtime expression (<c>$response.body#/paymentId</c>).</summary>
    public sealed record ParameterView(string Name, string Expression);
}
