using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: Foundry's identity on the forge does not reach the repository, or the repository has no such base branch;
/// nothing was written.
/// </summary>
public sealed class ForgeRepositoryNotFoundException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ForgeRepositoryNotFound";

    public ForgeRepositoryNotFoundException(RepositoryBranch @base)
        : base(Reason) => Base = @base;

    public RepositoryBranch Base { get; }
}
