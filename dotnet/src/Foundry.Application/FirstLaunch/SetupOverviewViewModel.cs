using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.FirstLaunch;

/// <summary>
/// What a team space's first launch shows (E5.6): whether it is still to run, the choices it recorded (absent ones are
/// null), the forge of its repository (<c>github</c>, <c>azure-devops</c>), whether the space works without Microcks (the
/// banner « Working without Microcks »), whether its delivery needs the GitHub App, and its AI, always <see cref="NoAi"/>.
/// </summary>
public sealed record SetupOverviewViewModel(
    string TeamSpace,
    bool FirstLaunch,
    string? Forge,
    string? Repository,
    string? ContractFiles,
    string? Delivery,
    string? MicrocksUrl,
    bool WithoutMicrocks,
    bool GitHubAppRequired,
    string Ai)
{
    internal const string NoAi = "none";

    /// <summary>The overview of a team space in this state, with the choices it recorded.</summary>
    public static SetupOverviewViewModel Of(TeamSpaceId teamSpaceId, SetupState state, TeamSetup? setup) =>
        setup is null
            ? new SetupOverviewViewModel(teamSpaceId.Value, state.IsFirstLaunch(), null, null, null, null, null, false, false, NoAi)
            : Chosen(teamSpaceId, state, setup);

    private static SetupOverviewViewModel Chosen(TeamSpaceId teamSpaceId, SetupState state, TeamSetup setup) =>
        new(
            teamSpaceId.Value,
            state.IsFirstLaunch(),
            setup.Contracts.Repository.Forge.Identifier,
            setup.Contracts.Repository.Value,
            setup.Contracts.Files.Value,
            setup.Delivery.Channel.Identifier,
            setup.Delivery.Microcks?.Address.OriginalString,
            setup.WithoutMicrocks(),
            setup.RequiresGitHubApp(),
            NoAi);
}
