namespace Foundry.Domain.TeamContext;

/// <summary>Where a team space stands in its setup (E1.1).</summary>
public enum SetupState
{
    FirstLaunch,
    SetUp,
    ConfiguredInRepository,
}
