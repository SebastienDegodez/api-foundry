namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal of a change to a repository that belongs to another team (API ownership rule, §11 Isolation): proposing
/// examples of a contract it holds, or opening a pull request onto it, is the team's an administrator bound it to,
/// whatever the settings of the team asking list. Names the repository and its owner so that the person knows whom to
/// ask.
/// </summary>
public sealed class RepositoryOwnedByAnotherTeamException(RepositoryName repository, ApiOwner owner) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryOwnedByAnotherTeam";

    public RepositoryName Repository { get; } = repository;

    public ApiOwner Owner { get; } = owner;
}
