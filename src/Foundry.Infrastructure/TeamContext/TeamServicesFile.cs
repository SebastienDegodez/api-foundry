using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The <c>.foundry/services.yaml</c> of a team space (FR-303, Q1, FR-607), under the rule of its <c>config.yaml</c>: a symbolic link,
/// as Kubernetes makes of a file it mounts from a ConfigMap, is followed as long as its real path stays in the folder of the team
/// space (§11 Isolation). A list <c>services</c> of names, or of maps each with its <c>name</c>.
/// </summary>
internal sealed class TeamServicesFile(string directory)
{
    private const string FileName = "services.yaml";
    private const char ByteOrderMark = '\uFEFF';

    private readonly TeamSpaceFolders folders = new(directory);

    internal string PathOf(TeamSpaceId teamSpace) => Path.Combine(folders.FoundryFolder(teamSpace), FileName);

    /// <summary>
    /// The services as written, in file order, blank for an entry without a name; none without the file, or when it is empty or
    /// holds comments alone. Refused with <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when it is there and does not read.
    /// </summary>
    internal async Task<IReadOnlyList<string>> ReadAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var file = PathOf(teamSpace);
        return IsThere(file) && Own(teamSpace, file) is { Length: > 0 } own ? Services(await DocumentAsync(own, cancellationToken)) : [];
    }

    /// <summary>The file its path leads to, when it is one and stays in the team space's folder. One without length, a named pipe included, is never opened.</summary>
    private FileInfo Own(TeamSpaceId teamSpace, string file)
    {
        var real = TeamFiles.RealPath(file);
        if (!folders.Within(teamSpace, real))
        {
            throw new IOException("It leads out of the folder of its team space");
        }

        var own = new FileInfo(real);
        return own is { Exists: true, Length: <= DeclarationFiles.Largest } ? own : throw new IOException($"It is no file of at most {DeclarationFiles.Largest} bytes");
    }

    private static async Task<YamlNode?> DocumentAsync(FileInfo file, CancellationToken cancellationToken)
    {
        var text = await PatientFile.TextAsync(file.FullName, (int)file.Length, cancellationToken) ?? throw new IOException("It cannot be read as UTF-8 text");
        return TeamYaml.ReadFirstDocument(new StringReader(text.TrimStart(ByteOrderMark)));
    }

    private static List<string> Services(YamlNode? document) =>
        [.. document.Field("services").Elements().Select(service => DeclarationFiles.Text(service.Field("name") ?? service))];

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
}
