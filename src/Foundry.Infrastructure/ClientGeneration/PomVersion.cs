using System.Xml.Linq;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The version a <c>pom.xml</c> states (P4.10): the <c>&lt;version&gt;</c> of the project itself. One that comes from elsewhere (its parent, a property as
/// <c>${revision}</c>) or is spelled another way than three numbers and a mark is the team's to manage: there is none to read nor to write. Only the version
/// is ever replaced, every other character of the text kept.
/// </summary>
internal sealed class PomVersion : ISdkStatedVersion
{
    private readonly string project;
    private readonly Range place;

    private PomVersion(string project, Range place, SdkVersion stated)
    {
        this.project = project;
        this.place = place;
        Stated = stated;
    }

    public SdkVersion? Stated { get; }

    public static PomVersion? Of(string project)
    {
        XElement[] versions = [.. XmlText.RootOf(project)?.Elements().Where(element => element.Name.LocalName == "version") ?? []];
        if (versions is not [var version] || version.Nodes().ToArray() is not [XText text and not XCData])
        {
            return null;
        }

        var written = XmlText.ContentOf(project, text);
        return SdkVersion.Of(project[written]) is { } stated ? new PomVersion(project, written, stated) : null;
    }

    public string With(SdkVersion version) => project[..place.Start] + version.Value + project[place.End..];
}
