using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Where the SARIF report locates the contract file the command line audits (E1.19): its path relative to the working
/// directory, with forward slashes, the way a pipeline's checkout names it and a code review tool matches it; a
/// <c>file:</c> URI when the file lies outside the working directory.
/// </summary>
internal static partial class ArtifactLocation
{
    public static string Of(string given, string workingDirectory)
    {
        var slashed = given.Replace('\\', '/');
        if (WindowsDrive().IsMatch(slashed) && !Path.IsPathRooted(slashed))
        {
            return FileUri("/" + slashed);
        }
        var directory = Path.GetFullPath(workingDirectory);
        var file = Path.GetFullPath(slashed, directory);
        var relative = Path.GetRelativePath(directory, file);
        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? FileUri(file)
            : relative.Replace(Path.DirectorySeparatorChar, '/');
    }

    private static string FileUri(string path) => new Uri("file://" + path.Replace('\\', '/')).AbsoluteUri;

    [GeneratedRegex("^[A-Za-z]:/.*$", RegexOptions.Singleline)]
    private static partial Regex WindowsDrive();
}
