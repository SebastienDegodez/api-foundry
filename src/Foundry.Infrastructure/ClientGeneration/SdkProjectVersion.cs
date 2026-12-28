using System.Xml;
using System.Xml.Linq;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The version a .NET project states (EP-007), and where in its text: <c>&lt;Version&gt;</c> in a property group of the project,
/// without a condition; the place to state it when no property does. A version stated any other way (a condition, a prefix, an
/// expression, several of them, a package that reads it in git, a file the project imports) is the team's to manage: there is none
/// to read nor to write. Only the version is ever replaced, every other character of the text kept.
/// </summary>
internal sealed class SdkProjectVersion : ISdkStatedVersion
{
    private const string Property = "Version";
    private const string Group = "PropertyGroup";
    private const string Import = "Import";
    private static readonly string[] Properties = [Property, "VersionPrefix", "VersionSuffix", "PackageVersion"];

    /// <summary>The packages that give a project its version from git when it is built.</summary>
    private static readonly string[] Generators = ["MinVer", "Nerdbank.GitVersioning", "GitVersion.MsBuild"];

    private readonly string project;
    private readonly Range place;

    private SdkProjectVersion(string project, Range place, SdkVersion? stated)
    {
        this.project = project;
        this.place = place;
        Stated = stated;
    }

    /// <summary>The version the project states; none when it states none.</summary>
    public SdkVersion? Stated { get; }

    /// <summary>The version of this project; none when the team manages it, or when the text is no project.</summary>
    public static SdkProjectVersion? Of(string project)
    {
        if (RootOf(project) is not { } root || root.Descendants().Any(item => Generators.Contains(item.Attribute("Include")?.Value, StringComparer.OrdinalIgnoreCase)))
        {
            return null;
        }

        XElement[] properties = [.. root.Descendants().Where(property => property.Parent?.Name.LocalName == Group && Properties.Contains(property.Name.LocalName, StringComparer.OrdinalIgnoreCase))];
        return properties switch
        {
            [] => Unstated(project, root),
            [var property] when IsPlain(property, root) => StatedBy(project, property),
            _ => null,
        };
    }

    /// <summary>The text of the project once it states this version.</summary>
    public string With(SdkVersion version)
    {
        var (before, after) = (project[..place.Start], project[place.End..]);
        if (Stated is not null)
        {
            return before + version.Value + after;
        }

        // Before the first property, on a line of its own indented as that property is.
        var indent = before[(before.LastIndexOf('\n') + 1)..];
        var next = string.IsNullOrWhiteSpace(indent) ? (before.EndsWith("\r\n" + indent, StringComparison.Ordinal) ? "\r\n" : "\n") + indent : string.Empty;
        return before + "<" + Property + ">" + version.Value + "</" + Property + ">" + next + after;
    }

    /// <summary>Whether this file, which MSBuild reads with a project that states no version, may give it one.</summary>
    public static bool MayComeFrom(string shared) => Generators.Append("<" + Property).Append("<" + Import).Any(mark => shared.Contains(mark, StringComparison.OrdinalIgnoreCase));

    private static XElement? RootOf(string project)
    {
        try
        {
            // The standard settings refuse a DTD, so that nothing outside the text is read.
            using var reader = XmlReader.Create(new StringReader(project), new XmlReaderSettings());
            return XDocument.Load(reader, LoadOptions.SetLineInfo).Root;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static bool IsPlain(XElement property, XElement root) =>
        property.Name.LocalName.Equals(Property, StringComparison.OrdinalIgnoreCase) && property.Parent!.Parent == root && property.Attribute("Condition") is null && property.Parent.Attribute("Condition") is null;

    private static SdkProjectVersion? StatedBy(string project, XElement property)
    {
        if (property.Nodes().ToArray() is not [XText text and not XCData])
        {
            return null;
        }

        var start = OffsetOf(project, text);
        var written = project[start..project.IndexOf('<', start)];
        var from = start + written.Length - written.TrimStart().Length;
        return SdkVersion.Of(written) is { } version ? new SdkProjectVersion(project, from..(from + written.Trim().Length), version) : null;
    }

    private static SdkProjectVersion? Unstated(string project, XElement root)
    {
        var first = root.Elements().Where(group => group.Name.LocalName == Group && group.Attribute("Condition") is null).SelectMany(group => group.Elements()).FirstOrDefault();
        if (first is null || root.Descendants().Any(import => import.Name.LocalName == Import))
        {
            return null;
        }

        var place = OffsetOf(project, first) - 1; // the reader names the character after « < »
        return new SdkProjectVersion(project, place..place, null);
    }

    private static int OffsetOf(string project, IXmlLineInfo node)
    {
        var start = 0;
        for (var line = 1; line < node.LineNumber; line++)
        {
            var end = project.IndexOfAny(['\r', '\n'], start);
            start = end + (project.AsSpan(end).StartsWith("\r\n") ? 2 : 1);
        }

        return start + node.LinePosition - 1;
    }
}
