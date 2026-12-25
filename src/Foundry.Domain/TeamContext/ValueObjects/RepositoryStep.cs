namespace Foundry.Domain.TeamContext;

/// <summary>What an administrator did of a repository and a team space (A2.8).</summary>
public enum RepositoryStep
{
    /// <summary>They attached the repository to the space.</summary>
    Attachment = 1,

    /// <summary>They detached it.</summary>
    Detachment = 2,
}
