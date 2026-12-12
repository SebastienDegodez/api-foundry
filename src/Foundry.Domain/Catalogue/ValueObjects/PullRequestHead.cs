namespace Foundry.Domain.Catalogue;

/// <summary>A pull request as the last pass read it (FR-301): its address on the forge and its head commit.</summary>
public sealed record PullRequestHead(Uri Address, CommitId Commit)
{
    /// <summary>Whether its head is this commit.</summary>
    internal bool IsAt(CommitId commit) => Commit == commit;
}
