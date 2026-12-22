using System.IO.Enumeration;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// What Dependabot proposes for one ecosystem, read from a <c>dependabot.yml</c> as GitHub documents it: an <c>ignore</c>
/// without <c>update-types</c> leaves out every version of the names it matches, one with them only those; <c>*</c> matches
/// any characters.
/// </summary>
internal sealed record DependabotUpdates(YamlMappingNode Ecosystem)
{
    private const string UpdateType = "version-update:semver-";

    private static readonly string[] Kinds = ["major", "minor", "patch"];

    /// <summary>The updates of this ecosystem, declared once.</summary>
    public static DependabotUpdates Of(string file, string ecosystem)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(file));
        var updates = Items((YamlMappingNode)stream.Documents[0].RootNode, "updates").Cast<YamlMappingNode>();
        return new DependabotUpdates(Assert.Single(updates, update => update.Children["package-ecosystem"].ToString() == ecosystem));
    }

    /// <summary>The kinds of versions proposed for this dependency.</summary>
    public IReadOnlyList<string> ProposedOf(string dependency)
    {
        var ignored = Items(Ecosystem, "ignore").Cast<YamlMappingNode>().Where(rule => Matches(rule.Children["dependency-name"], dependency)).ToList();
        return [.. Kinds.Where(kind => !ignored.Any(rule => !rule.Children.ContainsKey("update-types")
            || Items(rule, "update-types").Any(type => type.ToString() == UpdateType + kind)))];
    }

    /// <summary>The group whose pull request holds this dependency; none when it has its own.</summary>
    public string? GroupOf(string dependency) =>
        Ecosystem.Children.TryGetValue("groups", out var groups)
            ? ((YamlMappingNode)groups).Children.FirstOrDefault(group => Items((YamlMappingNode)group.Value, "patterns").Any(pattern => Matches(pattern, dependency))).Key?.ToString()
            : null;

    private static bool Matches(YamlNode pattern, string dependency) => FileSystemName.MatchesSimpleExpression(pattern.ToString(), dependency, ignoreCase: true);

    private static IEnumerable<YamlNode> Items(YamlMappingNode owner, string name) =>
        owner.Children.TryGetValue(name, out var items) ? ((YamlSequenceNode)items).Children : [];
}
