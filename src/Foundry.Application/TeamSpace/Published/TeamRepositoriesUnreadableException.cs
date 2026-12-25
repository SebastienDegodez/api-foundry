namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Refusal: the journal of the repositories of the team spaces cannot be read (A2.8), so nobody can tell which space a repository
/// belongs to. Whatever asks it is refused until an operator repairs the journal: without it, a repository detached could be read
/// again, and an API of a space be taken for a common one, which every space changes.
/// </summary>
public sealed class TeamRepositoriesUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TeamRepositoriesUnreadable";
}
