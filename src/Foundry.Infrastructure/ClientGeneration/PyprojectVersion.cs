using System.Text.RegularExpressions;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The version a <c>pyproject.toml</c> states (P4.10): the key <c>version</c> of its table <c>[project]</c>, a text of one line. A version stated any
/// other way (<c>dynamic</c>, another tool's table, a spelling that is not three numbers and a mark, as <c>1.0.0b1</c>) is the team's to manage:
/// there is none to read nor to write. Only the version is ever replaced, every other character of the text kept.
/// </summary>
internal sealed partial class PyprojectVersion : ISdkStatedVersion
{
    private readonly string project;
    private readonly Range place;

    private PyprojectVersion(string project, Range place, SdkVersion stated)
    {
        this.project = project;
        this.place = place;
        Stated = stated;
    }

    public SdkVersion? Stated { get; }

    public static PyprojectVersion? Of(string project)
    {
        if (Unread().IsMatch(project) || Table().Matches(project) is not [var table] || Version().Matches(table.Value) is not [var line])
        {
            return null;
        }

        var version = line.Groups["version"];
        var start = table.Index + version.Index;
        return SdkVersion.Of(version.Value) is { } stated ? new PyprojectVersion(project, start..(start + version.Length), stated) : null;
    }

    public string With(SdkVersion version) => project[..place.Start] + version.Value + project[place.End..];

    /// <summary>What hides a line or a header from the reading by lines: a text of several lines, or a version both stated and <c>dynamic</c>.</summary>
    [GeneratedRegex(@"\""{3}|'{3}|^[ \t]*dynamic[ \t]*=[ \t]*\[[^\]]*[""']version[""']", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex Unread();

    /// <summary>The table <c>[project]</c>, to the next header at the start of a line, indented or not.</summary>
    [GeneratedRegex(@"^[ \t]*\[[ \t]*project[ \t]*\][^\r\n]*\r?\n(?:(?![ \t]*\[)[^\n]*(?:\n|\z))*", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex Table();

    [GeneratedRegex(@"^[ \t]*version[ \t]*=[ \t]*(?<quote>[""'])(?<version>[^""'\r\n\\]*)\k<quote>[ \t]*(?:#[^\r\n]*)?\r?$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex Version();
}
