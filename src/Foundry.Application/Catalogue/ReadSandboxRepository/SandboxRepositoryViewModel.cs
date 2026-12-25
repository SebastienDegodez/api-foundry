namespace Foundry.Application.Catalogue;

/// <summary>Read model of the sandbox repository in the Administration (FR-604); no repository before the first declaration.</summary>
public sealed record SandboxRepositoryViewModel(DeclaredSandboxViewModel? Repository);

/// <summary>
/// The repository in force, by whom and when it was declared, how its workflow stands, and the pull requests open there: that of
/// the workflow, which a person merges, and that of the mocks, which Foundry merges once its check succeeds.
/// </summary>
public sealed record DeclaredSandboxViewModel(string Forge, string Name, string By, DateTimeOffset At, SandboxWorkflowStanding Workflow)
{
    public Uri? WorkflowPullRequest { get; init; }

    public Uri? MocksPullRequest { get; init; }
}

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
