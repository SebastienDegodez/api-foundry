namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the sandbox repository in the Administration (FR-604); no repository before the first declaration, nor when the
/// last one can no longer be read: it is then <paramref name="Unreadable"/>, and nothing is proposed until it is declared again.
/// </summary>
public sealed record SandboxRepositoryViewModel(DeclaredSandboxViewModel? Repository, bool Unreadable = false);

/// <summary>
/// The repository in force, by whom and when it was declared, how its workflow stands, and the pull requests open there: that of
/// the workflow, which a person merges, and those of the mocks, which Foundry merges once their check succeeds.
/// </summary>
public sealed record DeclaredSandboxViewModel(string Forge, string Name, string By, DateTimeOffset At, SandboxWorkflowStanding Workflow)
{
    public Uri? WorkflowPullRequest { get; init; }

    public IReadOnlyList<MocksPullRequestViewModel> MocksPullRequests { get; init; } = [];
}

/// <summary>A pull request of the mocks open in the sandbox repository, and whether it waits for a person: its check refused it, or the forge does not let Foundry merge it.</summary>
public sealed record MocksPullRequestViewModel(long Number, Uri Address, bool Pending);

/// <summary>How the workflow of the sandbox repository stands.</summary>
public enum SandboxWorkflowStanding
{
    /// <summary>Not on the default branch yet: a person merges it.</summary>
    ToMerge,

    /// <summary>On the default branch, and another version of it is proposed by this Foundry.</summary>
    ToUpdate,

    /// <summary>On the default branch, as this Foundry writes it.</summary>
    InPlace,

    /// <summary>The forge does not tell now.</summary>
    Unread,
}
