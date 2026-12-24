using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the services each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/services.yaml</c>
/// (FR-303, Q1), read again at each call: a list <c>services</c> of names, in file order. Every folder of the directory
/// named as a team space is read; a file that <see cref="DeclarationFiles"/> does not read (missing, a link, out of its team
/// space's folder, too large) declares nothing, and a name that is not a text is left blank, so that it is skipped alone.
/// Anti-Corruption Layer: no YAML or file-system type leaves it. Never fails the pass it serves. The names alone (<see cref="NamesAsync"/>) tell a file that does not read from none.
/// </summary>
internal sealed class FileSystemTeamServices(string directory) : ITeamServiceFilesGateway
{
    private const string ServicesFile = "services.yaml";

    private readonly DeclarationFiles files = new(directory, string.Empty);
    private readonly TeamSpaceFolders folders = new(directory);

    public async ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken)
    {
        var declared = new List<DeclaredService>();
        foreach (var teamSpace in TeamSpaces())
        {
            var file = await files.ReadAsync(teamSpace, ServicesFile, cancellationToken);
            declared.AddRange(Services(file).Select(service => new DeclaredService(service, teamSpace)));
        }

        return declared;
    }

    public async ValueTask<IReadOnlyList<string>?> NamesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var names = new List<string>();
            foreach (var teamSpace in Listed())
            {
                var file = await files.ReadAsync(teamSpace, ServicesFile, cancellationToken);
                if (file is null && IsThere(Path.Combine(folders.FoundryFolder(teamSpace), ServicesFile)))
                {
                    return null;
                }

                names.AddRange([teamSpace.Value, .. Services(file)]);
            }

            return names;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static IEnumerable<string> Services(YamlNode? file) => file.Field("services").Elements().Select(DeclarationFiles.Text);

    /// <summary>Whether something is at this path; refused by the file system when it may not be told, never taken for nothing.</summary>
    private static bool IsThere(string path)
    {
        try
        {
            File.GetAttributes(path);
            return true;
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    /// <summary>The team spaces of the directory, by the name of their folder; none when the directory cannot be listed.</summary>
    private List<TeamSpaceId> TeamSpaces()
    {
        try
        {
            return Listed();
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private List<TeamSpaceId> Listed() =>
        [.. new DirectoryInfo(directory).EnumerateDirectories().Select(folder => folder.Name).Where(TeamSpaceId.IsTeamSpace).Order(StringComparer.Ordinal).Select(name => new TeamSpaceId(name))];
}
