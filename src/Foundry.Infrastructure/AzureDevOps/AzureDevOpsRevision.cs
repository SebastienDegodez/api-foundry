using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The branch, the tag or the commit a read of a repository is on, as the REST API names it by two parameters; none named is the default
/// branch. A tag is written <c>refs/tags/…</c>, a commit by its forty characters, as an importer's address gives them.
/// </summary>
internal static partial class AzureDevOpsRevision
{
    private const string Tags = "refs/tags/";

    /// <summary>Both parameters, under this name (<c>versionDescriptor</c>), each after a <c>&amp;</c>; empty for the default branch.</summary>
    public static string On(string parameter, string? revision)
    {
        if (revision is null)
        {
            return string.Empty;
        }

        if (revision.StartsWith(Tags, StringComparison.Ordinal))
        {
            return Of(parameter, "tag", revision[Tags.Length..]);
        }

        return Of(parameter, Commit().IsMatch(revision) ? "commit" : "branch", revision);
    }

    private static string Of(string parameter, string kind, string name) => $"&{parameter}.versionType={kind}&{parameter}.version={Uri.EscapeDataString(name)}";

    [GeneratedRegex(@"^[0-9a-f]{40}\z")]
    private static partial Regex Commit();
}
