using System.Text.RegularExpressions;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// A scalar setting of a team's <c>.foundry/config.yaml</c> (PRD §10): a top-level key (<c>prLanguage</c>) or a key of one
/// top-level block written as a block (<c>traffic:</c> then its indented lines, <c>retentionDays</c>). It writes a new
/// value line by line (E5.3): replaced in place; added as the first line of its block, at the indentation of the block's
/// lines; added at the end of the file, with its block when there is none. Every other line stays byte for byte. A block
/// written inline, or a value line holding more than the value and a comment, cannot be changed line by line:
/// <see cref="SettingNotEditableException"/>. What the file then reads is checked by the YAML reader of the runtime, not here.
/// </summary>
public sealed record ConfigurationSetting(string Block, string Key)
{
    private const string TopLevelBlock = "";
    private const string Indentation = "  ";
    private const string Value = "(\"[^\"\\r\\n]*\"|'[^'\\r\\n]*'|" + JavaLineAnchors.NotSpaceNorHash + "*)";
    private const string Comment = "(?:[ \\t]+#[^\\r\\n]*)?\\r?" + JavaLineAnchors.LineEnd;

    /// <summary>A key at the top level of the file.</summary>
    public static ConfigurationSetting TopLevel(string key) => new(TopLevelBlock, key);

    /// <summary>A key of a top-level block.</summary>
    public static ConfigurationSetting Under(string block, string key) => new(block, key);

    /// <summary>That text with this value written for the setting.</summary>
    public string WrittenIn(string text, string value) =>
        !IsTopLevel() && HeaderFollowedByValue(text)
            ? throw new SettingNotEditableException(Name())
            : (Section(text)?.Written(Key, value, Name()) ?? Appended(text, value));

    private bool HeaderFollowedByValue(string text) => Header("[ \\t]*[^\\s#]").IsMatch(text);

    private ConfigurationSection? Section(string text)
    {
        if (IsTopLevel())
        {
            return ConfigurationSection.Whole(text);
        }

        var header = Header("[ \\t]*(?:#[^\\r\\n]*)?(?:\\r?\\n|\\z)").Match(text);
        return header.Success ? ConfigurationSection.From(text, header.Index + header.Length) : null;
    }

    private Regex Header(string rest) =>
        new(JavaLineAnchors.LineStart + Regex.Escape(Block) + ":" + rest, RegexOptions.CultureInvariant);

    /// <summary>The setting added at the end of the file, with its block when it has one.</summary>
    private string Appended(string text, string value)
    {
        var ending = ConfigurationSection.EndingOf(text);
        var ended = text.Length == 0 || text.EndsWith('\n') ? text : text + ending;
        var line = Key + ": " + value + ending;
        return ended + (IsTopLevel() ? line : Block + ":" + ending + Indentation + line);
    }

    /// <summary><c>prLanguage</c>, <c>traffic.retentionDays</c>.</summary>
    private string Name() => IsTopLevel() ? Key : Block + "." + Key;

    private bool IsTopLevel() => Block.Length == 0;

    /// <summary>The lines a key is read from: the whole file, or the indented lines of a block, which always start after its header line.</summary>
    private sealed record ConfigurationSection(string Text, SectionSpan Span)
    {
        private static readonly Regex NextTopLevel = new(JavaLineAnchors.LineStart + JavaLineAnchors.NotSpaceNorHash, RegexOptions.CultureInvariant);
        private static readonly Regex Indented = new(JavaLineAnchors.LineStart + "([ \\t]+)" + JavaLineAnchors.NotSpaceNorHash, RegexOptions.CultureInvariant);

        internal static ConfigurationSection Whole(string text) => new(text, new SectionSpan(0, text.Length));

        /// <summary>The block whose lines start there, up to the next top-level line.</summary>
        internal static ConfigurationSection From(string text, int start)
        {
            var next = NextTopLevel.Match(text, start, text.Length - start);
            return new ConfigurationSection(text, new SectionSpan(start, next.Success ? next.Index : text.Length));
        }

        internal static string EndingOf(string text) => text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

        /// <summary>
        /// The value of the key's line, alone or followed by a comment; a line holding anything else (an anchor, a tag, a
        /// second word) is <see cref="SettingNotEditableException"/>: it would not be revised line by line.
        /// </summary>
        internal Match? Line(string key, string setting)
        {
            var plain = Found(key, Value + Comment);
            return plain is null && Found(key, "") is not null ? throw new SettingNotEditableException(setting) : plain;
        }

        internal string Written(string key, string value, string setting)
        {
            var line = Line(key, setting);
            return line is null ? Inserted(key, value) : Text[..line.Groups[2].Index] + value + Text[(line.Groups[2].Index + line.Groups[2].Length)..];
        }

        private Match? Found(string key, string rest)
        {
            var line = new Regex(
                JavaLineAnchors.LineStart + "(" + Regex.Escape(BlockIndentation() + key) + ":[ \\t]*)" + rest,
                RegexOptions.CultureInvariant).Match(Text, Span.Start, Span.End - Span.Start);
            return line.Success ? line : null;
        }

        /// <summary>The key added as the first line of a block; at the end of the file.</summary>
        private string Inserted(string key, string value)
        {
            var at = IsWhole() ? Text.Length : Span.Start;
            var ending = EndingOf(Text);
            var before = Text[..at];
            var ended = before.Length == 0 || before.EndsWith('\n') ? before : before + ending;
            return ended + BlockIndentation() + key + ": " + value + ending + Text[at..];
        }

        /// <summary>The indentation of the block's first line; none for the whole file.</summary>
        private string BlockIndentation()
        {
            if (IsWhole())
            {
                return TopLevelBlock;
            }

            var indented = Indented.Match(Text, Span.Start, Span.End - Span.Start);
            return indented.Success ? indented.Groups[1].Value : Indentation;
        }

        private bool IsWhole() => Span.Start == 0;
    }

    /// <summary>Where the lines of a section start and end in the text (Java <c>Span</c>).</summary>
    private readonly record struct SectionSpan(int Start, int End);
}
