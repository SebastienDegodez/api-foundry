using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the services each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/services.yaml</c>
/// (FR-303, Q1), read again at each call: a list <c>services</c> of names, in file order. Every folder of the directory
/// named as a team space is read; a file that <see cref="DeclarationFiles"/> does not read (missing, a link, out of its team
/// space's folder, too large) declares nothing, and a name that is not a text is left blank, so that it is skipped alone.
/// Anti-Corruption Layer: no YAML or file-system type leaves it. Never fails the pass it serves.
/// </summary>
internal sealed class FileSystemTeamServices(string directory) : ITeamServiceFilesGateway
{
    private const string ServicesFile = "services.yaml";

    private readonly DeclarationFiles files = new(directory, string.Empty);

    public async ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken)
    {
        var declared = new List<DeclaredService>();
        foreach (var teamSpace in TeamSpaces())
        {
            var file = await files.ReadAsync(teamSpace, ServicesFile, cancellationToken);
            declared.AddRange(file.Field("services").Elements().Select(service => new DeclaredService(DeclarationFiles.Text(service), teamSpace)));
        }

        return declared;
    }

    /// <summary>The team spaces of the directory, by the name of their folder; none when the directory cannot be listed.</summary>
    private IEnumerable<TeamSpaceId> TeamSpaces()
    {
        try
        {
            return [.. new DirectoryInfo(directory).EnumerateDirectories().Select(folder => folder.Name).Where(TeamSpaceId.IsTeamSpace).Order(StringComparer.Ordinal)
                .Select(name => new TeamSpaceId(name))];
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
