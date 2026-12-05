namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: a team space configured in its repository is not set up from the screen (E1.1).</summary>
public sealed class TeamSpaceConfiguredInRepositoryException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TeamSpaceConfiguredInRepository";
}
