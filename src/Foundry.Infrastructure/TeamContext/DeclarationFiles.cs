using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the declaration files of a team space's <c>.foundry/dictionaries/</c> that are no value dictionary
/// (<c>links.yaml</c>, <c>transitions.yaml</c>): the first YAML document of the file, or none. A file larger than
/// <see cref="Largest"/> bytes, one that is not a regular file with content (a symbolic link, even to a file of the team
/// space, a named pipe, a folder), one in a folder whose real path leaves the team space's (§11 Isolation), or one that
/// cannot be read reads as none. The file checked is then opened by name, within <see cref="Patience"/> (Java's
/// <c>PatientReading</c>): a file swapped for a named pipe between the two never holds the request, it reads as none.
/// </summary>
internal sealed class DeclarationFiles(string directory)
{
    /// <summary>The largest declaration file read, in bytes.</summary>
    internal const long Largest = 1_048_576;

    private const string DictionariesFolder = "dictionaries";

    /// <summary>How long a read may take before the file reads as none.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(2);

    private readonly TeamSpaceFolders teamSpaces = new(directory);

    /// <summary>The root of the file's first document; none as the class says.</summary>
    public YamlNode? Read(TeamSpaceId teamSpaceId, string fileName)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var folder = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), DictionariesFolder);
        var file = new FileInfo(Path.Combine(folder, fileName));
        try
        {
            if (file.LinkTarget is not null || !file.Exists || file.Length is 0 or > Largest
                || !teamSpaces.Within(teamSpaceId, TeamFiles.RealPath(folder)))
            {
                return null;
            }

            var reading = Task.Run(() => TeamYaml.ReadFirstDocument(file.FullName));
            var finished = Task.WhenAny(reading, Task.Delay(Patience)).GetAwaiter().GetResult() == reading;
            return finished ? reading.GetAwaiter().GetResult() : null;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>A value as written: the text of a scalar, empty for a null, a collection or nothing, so that its entry is skipped alone.</summary>
    public static string Text(YamlNode? value) => value.ScalarText() ?? string.Empty;
}
