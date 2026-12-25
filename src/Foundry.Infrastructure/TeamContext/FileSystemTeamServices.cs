using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the services each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/services.yaml</c>
/// (FR-303, Q1, <see cref="TeamServicesFile"/>), read again at each call, in file order. Every folder of the directory
/// named as a team space is read; a file that does not read declares nothing, and a name that is not a text is left blank,
/// so that it is skipped alone.
/// Anti-Corruption Layer: no YAML or file-system type leaves it. Never fails the pass it serves.
/// </summary>
internal sealed class FileSystemTeamServices(string directory) : ITeamServiceFilesGateway
{
    private readonly TeamSpaceFolders folders = new(directory);
    private readonly TeamServicesFile services = new(directory);

    public async ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken)
    {
        var declared = new List<DeclaredService>();
        foreach (var teamSpace in TeamSpaces())
        {
            declared.AddRange((await ServicesOfAsync(teamSpace, cancellationToken)).Select(service => new DeclaredService(service, teamSpace)));
        }

        return declared;
    }

    private async Task<IReadOnlyList<string>> ServicesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        try
        {
            return await services.ReadAsync(teamSpace, cancellationToken);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>The team spaces of the directory; none when the directory cannot be listed.</summary>
    private IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        try
        {
            return folders.Listed();
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
