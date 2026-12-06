using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Composition of the team folders: one <see cref="FileSystemTeamFolder"/> reading each team space's <c>.foundry/</c>
/// under <c>foundry.team-spaces.directory</c> (<c>FOUNDRY_TEAM_SPACES_DIRECTORY</c>, else <c>team-spaces</c>, Java's
/// default), for every port it implements.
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
        services.TryAddSingleton<ITeamDivergenceSettingsGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        return services;
    }

    /// <summary>
    /// The directory of the team spaces: <c>foundry.team-spaces.directory</c>, else <c>team-spaces</c>; an empty value is
    /// a missing one, as SmallRye Config reads it.
    /// </summary>
    public static string TeamSpacesDirectoryOf(IConfiguration configuration) =>
        FoundrySettings.Text(configuration, TeamSpacesDirectory) is { Length: > 0 } directory ? directory : "team-spaces";
}
