using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What a consumer of an SDK compiles or runs of the files Kiota wrote (EP-007): the code of its language, without its documentation, its line
/// ends nor the address of the mock, which names the version of the contract. Two generations of the same code change nothing but these.
/// </summary>
internal static class SdkCode
{
    private const string Docstring = "\"\"\"";

    public static HashSet<SdkFile> Of(ClientLanguage language, IEnumerable<SdkFile> files)
    {
        var (extension, address, code) = language == ClientLanguage.Python
            ? (".py", "self.request_adapter.base_url = \"", (Func<string[], IEnumerable<string>>)WithoutComments)
            : (".cs", "RequestAdapter.BaseUrl = \"", lines => lines.Select(line => line.TrimStart()).Where(line => !line.StartsWith("///", StringComparison.Ordinal)));
        return
        [
            .. files.Where(file => file.Path.EndsWith(extension, StringComparison.Ordinal)).Select(file => file with
            {
                Content = string.Join('\n', code([.. file.Content.Split('\n').Select(line => line.TrimEnd())]).Where(line => !line.TrimStart().StartsWith(address, StringComparison.Ordinal))),
            }),
        ];
    }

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
