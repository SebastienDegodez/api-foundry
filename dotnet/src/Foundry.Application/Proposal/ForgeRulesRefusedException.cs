using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the repository's rules (a ruleset, a branch protection or a branch policy) refuse the branch of the pull
/// request; nothing is left in the repository. Carries the branch.
/// </summary>
public sealed class ForgeRulesRefusedException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ForgeRulesRefused";

    public ForgeRulesRefusedException(BranchName branch)
        : base(Reason) => Branch = branch;

    public BranchName Branch { get; }
}
