namespace Foundry.Domain.TeamContext;

/// <summary>What an administrator did of an API and a team space (A4.1).</summary>
public enum ApiAssignmentStep
{
    /// <summary>They assigned the API to the space, taking it from the one it was assigned to, if any.</summary>
    Assignment = 1,

    /// <summary>They withdrew it from the space: its repositories tell its owner again.</summary>
    Withdrawal = 2,
}
