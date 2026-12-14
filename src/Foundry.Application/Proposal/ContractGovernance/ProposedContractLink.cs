using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Proposal's own record: a link to add under the response of that status of the operation, leading to the operation whose <c>operationId</c> is <c>TargetId</c>, deduced from <c>Calls</c> observed calls (E3.7).</summary>
public sealed record ProposedContractLink(string Operation, string Status, string Name, string TargetId, ValueList<ProposedContractLink.Parameter> Parameters, int Calls)
{
    /// <summary>A parameter of the target and its runtime expression.</summary>
    public sealed record Parameter(string Name, string Expression);
}
