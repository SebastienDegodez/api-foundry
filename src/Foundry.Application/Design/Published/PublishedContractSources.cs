namespace Foundry.Application.Design.Published;

/// <summary>
/// Published language: the sources a contract found for a team space comes from (<see cref="PublishedTeamContract.Source"/>,
/// <see cref="PublishedContractDepartures.Source"/>) and the branch of the team's repository its contracts are read on. One
/// value for Test design and for every context that reads it, so that they cannot drift apart.
/// </summary>
public static class PublishedContractSources
{
    /// <summary>The source of a contract Microcks holds.</summary>
    public const string Microcks = "microcks";

    /// <summary>The source of a contract the team's repository holds.</summary>
    public const string Git = "git";

    /// <summary>The branch the contracts of the team's repository are read on.</summary>
    public const string MainBranch = "main";
}
