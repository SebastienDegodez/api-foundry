using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the sandbox repository as its forge tells it (FR-604), read with the application of Foundry, with the refusals of
/// <see cref="ISandboxRepositoryForgeGateway"/>.
/// </summary>
public interface ISandboxRepositoryStateGateway
{
    /// <summary>The files of the default branch, and the pull requests Foundry proposed: the one open from the branch of the mocks, and the last one from this branch of the workflow.</summary>
    Task<SandboxReading> ReadAsync(RepositoryName repository, BranchName workflow, CancellationToken cancellationToken);
}

/// <summary>
/// Port: the sandbox repository on its forge (FR-604), read and written with the application of Foundry. Refusals:
/// <see cref="SandboxForgeNotServedException"/> for a forge Foundry does not serve sandbox repositories on,
/// <see cref="SandboxRepositoryNotReachableException"/>, <see cref="SandboxRightMissingException"/>, and
/// <see cref="SandboxForgeUnavailableException"/> when the forge does not answer.
/// </summary>
public interface ISandboxRepositoryForgeGateway : ISandboxRepositoryStateGateway
{
    /// <summary>Refuses a repository Foundry cannot write to, naming every right that is missing.</summary>
    Task RequireRightsAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>
    /// Proposes these changes from this branch, in one commit on the head of the default branch: opens the pull request, or
    /// rewrites the one already open. Two replicas that propose at once leave one pull request.
    /// </summary>
    Task ProposeAsync(RepositoryName repository, SandboxPullRequest pullRequest, CancellationToken cancellationToken);

    /// <summary>Merges this pull request at the head that was read; false when the forge refuses it now, its head having moved or its rules asking for more.</summary>
    Task<bool> MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken);

    /// <summary>Closes this pull request without merging it.</summary>
    Task CloseAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken);
}

/// <summary>The sandbox repository as its forge tells it.</summary>
public sealed record SandboxReading(SandboxTree Files, SandboxProposal? Mocks, Uri? WorkflowPullRequest)
{
    /// <summary>Whether a person merged the workflow: before, nothing imports what is proposed.</summary>
    public bool HasWorkflow => Files.Has(SandboxWorkflow.Path);
}

/// <summary>
/// The pull request open from the branch of the mocks: its number, the commit at its head, its address, all it changes at that
/// commit, and whether its check succeeded there and the forge would merge it.
/// </summary>
public sealed record SandboxProposal(long Number, string Head, Uri Address, SandboxChange Change, SandboxProposalState State);

/// <summary>How the pull request stands: ready to be merged, waiting for its check, or no longer on top of the default branch.</summary>
public enum SandboxProposalState
{
    Waiting,
    Ready,
    Outdated,
}

/// <summary>What a pull request proposes: its branch, its title and its text, the files it writes, and the paths it removes.</summary>
public sealed record SandboxPullRequest(BranchName Branch, SandboxWords Words, IReadOnlyList<SandboxText> Written, IReadOnlyList<string> Removed)
{
    /// <summary>The branch every change of the mocks is proposed from: a forge keeps one open pull request per branch.</summary>
    public static BranchName MocksBranch { get; } = new("foundry/mocks");
}

/// <summary>The title and the text of a pull request.</summary>
public sealed record SandboxWords(string Title, string Body);
