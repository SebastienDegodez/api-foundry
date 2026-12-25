using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the sandbox repository as its forge tells it (FR-604), read with the application of Foundry, with the refusals of
/// <see cref="ISandboxRepositoryForgeGateway"/>.
/// </summary>
public interface ISandboxRepositoryStateGateway
{
    /// <summary>The files of the default branch, and the pull requests proposed: those open from the branches of the mocks, and the last one from this branch of the workflow.</summary>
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

    /// <summary>
    /// Merges this pull request at the head that was read. The forge may refuse it, its head having moved or its rules asking for
    /// more: the pull request then stays open, told once in the log when it lasts, and waits for a person
    /// (<see cref="SandboxProposal.AwaitsAPerson"/>).
    /// </summary>
    Task MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken);

    /// <summary>Closes this pull request without merging it.</summary>
    Task CloseAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken);
}

/// <summary>The sandbox repository as its forge tells it.</summary>
public sealed record SandboxReading(SandboxTree Files, IReadOnlyList<SandboxProposal> Mocks, Uri? WorkflowPullRequest)
{
    /// <summary>The pull request open from this branch; none.</summary>
    public SandboxProposal? From(BranchName branch) => Mocks.FirstOrDefault(proposal => proposal.Branch == branch);

    /// <summary>Whether a person merged the workflow: before, nothing imports what is proposed.</summary>
    public bool HasWorkflow => Files.Has(SandboxWorkflow.Path);
}

/// <summary>
/// A pull request open from one of the branches of the mocks: its branch, its number, the commit at its head, its address, all it
/// changes at that commit, and how it stands. Who opened it does not matter: Foundry merges it by what it changes.
/// </summary>
public sealed record SandboxProposal(BranchName Branch, long Number, string Head, Uri Address, SandboxChange Change, SandboxProposalState State)
{
    /// <summary>How long a merge Foundry asks for at each pass may be refused before it is told as waiting for a person.</summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    /// <summary>When its check concluded at its head, whatever it concluded; none before.</summary>
    public DateTimeOffset? CheckedAt { get; init; }

    /// <summary>Whether its check refused it long enough ago for the same change to be proposed again.</summary>
    public bool IsToRetry(DateTimeOffset now) => State == SandboxProposalState.Refused && now - CheckedAt >= Change.RetryDelay;

    /// <summary>Whether a person should look at it: its check refused it, or the forge keeps refusing to merge it.</summary>
    public bool AwaitsAPerson(DateTimeOffset now) =>
        State is SandboxProposalState.Refused or SandboxProposalState.Held || (State == SandboxProposalState.Ready && now - CheckedAt >= Patience);
}

/// <summary>How a pull request of the mocks stands.</summary>
public enum SandboxProposalState
{
    /// <summary>Its check has not concluded yet, or the forge does not tell yet whether it would merge it.</summary>
    Waiting,

    /// <summary>Its check succeeded, and the forge would merge it.</summary>
    Ready,

    /// <summary>Its check did not succeed: it refused what it writes, or was cancelled, or cut short.</summary>
    Refused,

    /// <summary>Its check succeeded, and the rules of the repository ask for something else.</summary>
    Held,

    /// <summary>To be written again: its head was moved by another person, or it is no longer on top of the default branch.</summary>
    Outdated,
}

/// <summary>What a pull request proposes: its branch, its title and its text, the files it writes, and the paths it removes.</summary>
public sealed record SandboxPullRequest(BranchName Branch, SandboxWords Words, IReadOnlyList<SandboxText> Written, IReadOnlyList<string> Removed)
{
    private const string Alone = "foundry/mock-";

    /// <summary>The branch the mocks are written from, together: a forge keeps one open pull request per branch.</summary>
    public static BranchName MocksBranch { get; } = new("foundry/mocks");

    /// <summary>The branch the mocks are removed from, apart: no mock that is refused ever delays a closing.</summary>
    public static BranchName RemovalsBranch { get; } = new("foundry/mocks-removed");

    /// <summary>The branch of this mock alone, once the check refused the pull request it was in.</summary>
    public static BranchName BranchOf(string mock) => new(Alone + mock);

    /// <summary>The mock this branch is of alone; none for any other branch.</summary>
    public static string? MockOf(BranchName branch) => branch.Value.StartsWith(Alone, StringComparison.Ordinal) ? branch.Value[Alone.Length..] : null;

    /// <summary>Whether it is one of the branches of the mocks.</summary>
    public static bool IsOfMocks(BranchName branch) => IsOfMocks(branch.Value);

    /// <summary>Whether a branch of this name, any a person may give, is one of the branches of the mocks.</summary>
    public static bool IsOfMocks(string branch) => branch == MocksBranch.Value || branch == RemovalsBranch.Value
        || (branch.StartsWith(Alone, StringComparison.Ordinal) && branch[Alone.Length..].All(letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-'));
}

/// <summary>The title and the text of a pull request.</summary>
public sealed record SandboxWords(string Title, string Body);
