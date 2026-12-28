using System.Text;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Toolkit.FoundryInstances;

namespace Foundry.Cli;

/// <summary>
/// The files the Foundry instance commands read (a HAR capture, a contract, an Arazzo document, a description body) and
/// write (an archive, a workflow file). A relative path is read from the working directory; a file that cannot be read or
/// written is refused with <see cref="CommandFileRefusedException"/>, whose message is the path as the person wrote it. Text is
/// strict UTF-8.
/// </summary>
internal sealed class CommandFiles(string workingDirectory)
{
    private static readonly UTF8Encoding Strict = new(false, true);

    public byte[] ReadBytes(string file) => Guarded(file, () => File.ReadAllBytes(Full(file)));

    /// <summary>The file as a Foundry instance receives it, under its own name.</summary>
    public SentFile Sent(string file) => new(FileName(file), ReadBytes(file));

    public string ReadText(string file) => Guarded(file, () => Strict.GetString(File.ReadAllBytes(Full(file))));

    /// <summary>Writes the bytes where the person said, its directory already there; answers the path as written.</summary>
    public string WriteBytes(string file, byte[] content)
    {
        Guarded(file, () =>
        {
            File.WriteAllBytes(Full(file), content);
            return 0;
        });
        return ContractAuditsModule.Displayed(file);
    }

    /// <summary>
    /// The file named <paramref name="file"/> under <paramref name="directory"/> (the working directory when empty), as an
    /// absolute normalised path; none when the name leaves the directory or is the directory itself.
    /// </summary>
    public string? Under(string? directory, string file)
    {
        var root = Normalised(string.IsNullOrEmpty(directory) ? Path.GetFullPath(workingDirectory) : Path.GetFullPath(directory, workingDirectory));
        var target = Normalised(Path.GetFullPath(file, root));
        var inside = target.StartsWith(root == "/" ? "/" : root + "/", StringComparison.Ordinal);
        return inside && target != root ? target : null;
    }

    /// <summary>The names of the files of this extension the directory holds itself, sorted.</summary>
    public IReadOnlyList<string> NamesIn(string directory, string extension) =>
        Guarded(directory, () => (string[])[.. Directory.EnumerateFiles(Full(directory), "*" + extension).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal)]);

    /// <summary>The first place of <paramref name="path"/>, from <paramref name="directory"/> (the working directory when empty), that is a link, even one to nothing: a file would be written where it leads.</summary>
    public string? LinkIn(string directory, string path) => ClientGenerationModule.LinkIn(Full(directory), path);

    /// <summary>Writes the text as UTF-8 without a byte order mark, creating its directory.</summary>
    public static void WriteText(string absolute, string text) =>
        Guarded(absolute, () =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
            File.WriteAllText(absolute, text, new UTF8Encoding(false));
            return 0;
        });

    /// <summary>The name of the file (<c>null</c> for a root).</summary>
    public static string FileName(string file)
    {
        var shown = ContractAuditsModule.Displayed(file);
        return shown is "/" ? "null" : shown[(shown.LastIndexOf('/') + 1)..];
    }

    private static string Normalised(string path) => path.Length > 1 ? path.TrimEnd('/') : path;

    private string Full(string file) => Path.GetFullPath(file, workingDirectory);

    private static T Guarded<T>(string file, Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException or DecoderFallbackException or ArgumentException or NotSupportedException)
        {
            throw new CommandFileRefusedException(ContractAuditsModule.Displayed(file), refused);
        }
    }
}
