using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the base branch does not hold the file of a team folder change as Foundry read it, another content or none
/// (E5.3). The pull request would revert the lines merged since, so nothing is written; names the file and the base.
/// </summary>
public sealed class TeamFolderOutdatedException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TeamFolderOutdated";

    public TeamFolderOutdatedException(RepositoryBranch @base, string path)
        : base(Reason)
    {
        Base = @base;
        Path = path;
    }

    public RepositoryBranch Base { get; }

    /// <summary>The repository path of the file.</summary>
    public string Path { get; }
}
