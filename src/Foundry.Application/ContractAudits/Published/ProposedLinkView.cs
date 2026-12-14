using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published language: a link to add under the <c>links</c> of the response of that status of the operation
/// (<c>POST /orders</c>, <c>201</c>), named <c>name</c>, leading to the operation whose <c>operationId</c> is
/// <c>targetId</c>, its parameters and how many observed calls it is deduced from (E3.7).
/// </summary>
public sealed record ProposedLinkView(string Operation, string Status, string Name, string TargetId, ValueList<ProposedLinkView.ParameterView> Parameters, int Calls)
{
    /// <summary>A parameter of the target and its runtime expression.</summary>
    public sealed record ParameterView(string Name, string Expression);
}
