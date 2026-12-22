using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The statuses of the responses an operation declares, as the contract writes them (FR-503): <c>422</c>, <c>4XX</c>,
/// <c>default</c>.
/// </summary>
public sealed record DeclaredStatuses(ValueList<string> Written)
{
    /// <summary>What an answer of this status is for the contract.</summary>
    public CallOutcome OutcomeOf(int status) => Written.Count < 0 ? CallOutcome.Undeclared : CallOutcome.Success;
}
