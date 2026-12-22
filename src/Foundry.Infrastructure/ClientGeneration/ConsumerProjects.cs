using System.Xml;
using System.Xml.Linq;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The C# projects of a repository a client matters to (FR-505): those that compile it, as they are in a folder above it or
/// name it in a <c>Compile</c> item, then those that reference them, near or far. The others are not built: they may need
/// tools the person does not have, and hold no call of the client.
/// </summary>
internal static class ConsumerProjects
{
    /// <summary>The projects, by full path, each after those it references.</summary>
    public static IReadOnlyList<string> Of(string repository, string client)
    {
        var projects = Directory.EnumerateFiles(repository, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(Read).ToList();
        var chosen = projects.Where(project => MigrationWorkspace.IsIn(client, project.Folder) || project.Compiled.Any(place => Meet(place, client))).ToList();
        for (var added = chosen; added.Count > 0;)
        {
            added = [.. projects.Where(project => !chosen.Contains(project) && project.References.Any(reference => added.Any(known => known.File == reference)))];
            chosen.AddRange(added);
        }
        return [.. chosen.Select(project => project.File)];
    }

    private static bool Meet(string place, string client) => MigrationWorkspace.IsIn(client, place) || MigrationWorkspace.IsIn(place, client);

    private static Project Read(string file)
    {
        var folder = Path.GetDirectoryName(file)!;
        var items = ItemsOf(file);
        return new Project(file, folder, Included(items, "Compile", folder), Included(items, "ProjectReference", folder));
    }

    /// <summary>The elements of the project; none when it is not XML, which its build then tells.</summary>
    private static List<XElement> ItemsOf(string file)
    {
        try
        {
            using var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
            return [.. XDocument.Load(reader).Descendants()];
        }
        catch (XmlException)
        {
            return [];
        }
    }

    /// <summary>The full paths these items include, each up to its first wildcard; one another property composes is left out.</summary>
    private static List<string> Included(List<XElement> items, string name, string folder) => [.. items
        .Where(item => item.Name.LocalName == name)
        .SelectMany(item => (item.Attribute("Include")?.Value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Select(place => place.Replace("$(MSBuildThisFileDirectory)", string.Empty, StringComparison.OrdinalIgnoreCase).Replace("$(MSBuildProjectDirectory)", ".", StringComparison.OrdinalIgnoreCase))
        .Where(place => !place.Contains("$(", StringComparison.Ordinal))
        .Select(place => Path.GetFullPath(Fixed(place.Replace('\\', '/')), folder))];

    private static string Fixed(string place)
    {
        var wildcard = place.IndexOfAny(['*', '?']);
        return wildcard < 0 ? place : place[..(place.LastIndexOf('/', wildcard) + 1)] + ".";
    }

    private sealed record Project(string File, string Folder, IReadOnlyList<string> Compiled, IReadOnlyList<string> References);
}
