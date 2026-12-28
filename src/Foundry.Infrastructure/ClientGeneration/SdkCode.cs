using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What a consumer of an SDK compiles or runs of the files Kiota wrote (EP-007): the code of its language, without its documentation, its line
/// ends nor the address of the mock, which names the version of the contract. Two generations of the same code change nothing but these.
/// </summary>
internal static class SdkCode
{
    private const string Docstring = "\"\"\"";

    /// <summary>The code of each language by its stack: the extension of its files, the start of the line of the address, its lines without the comments.</summary>
    private static readonly Dictionary<string, (string Extension, string Address, Func<string[], IEnumerable<string>> Code)> Languages = new(StringComparer.Ordinal)
    {
        [ClientLanguage.CSharp.Stack] = (".cs", "RequestAdapter.BaseUrl = \"", lines => Without(lines, "///")),
        [ClientLanguage.Java.Stack] = (".java", "requestAdapter.setBaseUrl(\"", lines => Without(lines, "/*", "*", "//")),
        [ClientLanguage.Python.Stack] = (".py", "self.request_adapter.base_url = \"", WithoutComments),
    };

    public static HashSet<SdkFile> Of(ClientLanguage language, IEnumerable<SdkFile> files)
    {
        var (extension, address, code) = Languages[language.Stack];
        return
        [
            .. files.Where(file => file.Path.EndsWith(extension, StringComparison.Ordinal)).Select(file => file with
            {
                Content = string.Join('\n', code([.. file.Content.Split('\n').Select(line => line.TrimEnd())]).Where(line => !line.TrimStart().StartsWith(address, StringComparison.Ordinal))),
            }),
        ];
    }

    /// <summary>The lines, whatever their margin, but those that start with one of these marks of a comment.</summary>
    private static IEnumerable<string> Without(string[] lines, params string[] marks) =>
        lines.Select(line => line.TrimStart()).Where(line => !marks.Any(mark => line.StartsWith(mark, StringComparison.Ordinal)));

    /// <summary>The lines out of the docstrings, each of which Kiota opens and closes on a line of its own, and of the comments, where it writes the description of a property.</summary>
    private static IEnumerable<string> WithoutComments(string[] lines)
    {
        var told = false;
        foreach (var line in lines)
        {
            if (line.Trim() == Docstring)
            {
                told = !told;
            }
            else if (!told && !line.TrimStart().StartsWith('#'))
            {
                yield return line;
            }
        }
    }
}
