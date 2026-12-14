using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The text of a skill or an agent file (E4.1): Markdown opening with a YAML front matter between two <c>---</c> lines, a
/// byte order mark and Windows line endings allowed. Its <c>name</c> and <c>description</c> when they are texts (any other
/// key ignored: a file brings no tool, model or setting), and the Markdown after it as instructions. The front matter is
/// at most <see cref="LargestFrontMatter"/> characters, read by <see cref="TeamYaml"/> (no alias, bounded nesting, a key
/// written twice refused); a file without front matter, or whose front matter is not one mapping, has no content.
/// </summary>
internal static class SkillFileText
{
    internal const int LargestFrontMatter = 4096;

    private const string Marker = "---";
    private const char ByteOrderMark = '﻿';

    /// <summary>What the file says; none as the class says.</summary>
    public static SkillContent? Content(string file)
    {
        var text = file.Length > 0 && file[0] == ByteOrderMark ? file[1..] : file;
        var normalised = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (!normalised.StartsWith(Marker + "\n", StringComparison.Ordinal))
        {
            return null;
        }

        var end = normalised.IndexOf("\n" + Marker, Marker.Length, StringComparison.Ordinal);
        if (end < 0 || end > LargestFrontMatter)
        {
            return null;
        }

        var body = normalised[(end + 1 + Marker.Length)..];
        if (body.Length > 0 && body[0] != '\n')
        {
            return null;
        }

        return Heading(normalised[(Marker.Length + 1)..(end + 1)]) is { } heading ? new SkillContent(heading, body) : null;
    }

    private static SkillHeading? Heading(string yaml)
    {
        try
        {
            return TeamYaml.ReadFirstDocument(new StringReader(yaml), uniqueKeys: true) is YamlMappingNode mapping
                ? new SkillHeading(Text(mapping.Field("name")), Text(mapping.Field("description")))
                : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static string? Text(YamlNode? value) => value.IsText() ? value.ScalarText() : null;
}
