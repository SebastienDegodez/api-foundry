using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;

namespace Foundry.Application.ContractScores;

/// <summary>Why no score reads a contract: what is wrong with its text, or the other document it refers to; neither when nothing more is known.</summary>
public sealed record ContractFlaw(ContractNotReadableReason? Reason, string? Reference)
{
    /// <summary>The refusal that says it.</summary>
    internal Exception Refusal() => this switch
    {
        { Reason: { } reason } => new ContractNotReadableException(reason),
        { Reference: { } reference } => new ContractNotSelfContainedException(reference),
        _ => new ContractNotSupportedException("contract"),
    };
}
