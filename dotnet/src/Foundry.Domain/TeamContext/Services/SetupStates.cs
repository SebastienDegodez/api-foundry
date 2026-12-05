namespace Foundry.Domain.TeamContext;

/// <summary>What a <see cref="SetupState"/> allows.</summary>
public static class SetupStates
{
    public static bool IsFirstLaunch(this SetupState state) => state == SetupState.FirstLaunch;

    /// <summary>Refuses a setup from the screen when the team space is configured in its repository.</summary>
    public static void RequireSetupAllowed(this SetupState state)
    {
        if (state == SetupState.ConfiguredInRepository)
        {
            throw new TeamSpaceConfiguredInRepositoryException();
        }
    }
}
