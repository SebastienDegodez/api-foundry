using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Composition of the team folders: one <see cref="FileSystemTeamFolder"/> reading each team space's <c>.foundry/</c>
/// under <c>foundry.team-spaces.directory</c> (<c>FOUNDRY_TEAM_SPACES_DIRECTORY</c>, else <c>team-spaces</c>), for
/// every port it implements (the allowed repositories among them), and beside it, on the same directory, the first
/// launch (<see cref="FileSystemTeamSetups"/>), the audit rules (<see cref="FileSystemTeamAuditRules"/>), the Gherkin
/// and traffic mappings (<see cref="FileSystemTeamMappings"/>), the declared links (<see cref="FileSystemTeamLinks"/>)
/// and transitions (<see cref="FileSystemTeamTransitions"/>).
/// </summary>
public static class TeamFolderServices
{
    private const string TeamSpacesDirectory = "foundry.team-spaces.directory";

    public static IServiceCollection AddFoundryTeamFolder(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(_ => new FileSystemTeamFolder(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamFolderGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamFolderFilesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamTrafficSettingsGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamDivergenceSettingsGateway>(_ => new FileSystemTeamDivergenceSettings(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamContractSourcesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamRepositoriesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamAiChoicesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton<ITeamSetupsGateway>(_ => new FileSystemTeamSetups(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamAuditRulesGateway>(_ => new FileSystemTeamAuditRules(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton(_ => new FileSystemTeamMappings(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamTrafficMappingsGateway>(provider => provider.GetRequiredService<FileSystemTeamMappings>());
        services.TryAddSingleton<ITeamMappingsGateway>(provider => provider.GetRequiredService<FileSystemTeamMappings>());
        services.TryAddSingleton<ITeamLinkFilesGateway>(_ => new FileSystemTeamLinks(TeamSpacesDirectoryOf(configuration)));
        services.TryAddSingleton<ITeamTransitionFilesGateway>(_ => new FileSystemTeamTransitions(TeamSpacesDirectoryOf(configuration)));
        return services;
    }

    /// <summary>
    /// The directory of the team spaces: <c>foundry.team-spaces.directory</c>, else <c>team-spaces</c>; an empty value is
    /// a missing one, as SmallRye Config reads it.
    /// </summary>
    public static string TeamSpacesDirectoryOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, TeamSpacesDirectory) is { Length: > 0 } directory ? directory : "team-spaces";
}
