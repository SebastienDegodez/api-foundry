using System.Globalization;
using System.Text;

namespace Foundry.Infrastructure.Messages;

/// <summary>Reads a Java <c>.properties</c> file: <c>key=value</c> lines, comments, continuation lines and escapes.</summary>
internal static class PropertiesFile
{
    public static Dictionary<string, string> Read(string content)
    {
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in LogicalLines(content).Where(IsEntry))
        {
            var separator = SeparatorIndex(line);
            entries[Unescape(line[..separator])] = Unescape(line[Math.Min(line.Length, ValueStart(line, separator))..]);
        }
        return entries;
    }

    private static bool IsEntry(string line) => line.Length > 0 && line[0] is not ('#' or '!');

    private static List<string> LogicalLines(string content)
    {
        List<string> lines = [];
        var pending = new StringBuilder();
        foreach (var physical in content.Split('\n').Select(text => text.TrimEnd('\r')))
        {
            var line = physical.TrimStart();
            var continued = TrailingBackslashes(line) % 2 == 1;
            pending.Append(continued ? line[..^1] : line);
            if (!continued)
            {
                lines.Add(pending.ToString());
                pending.Clear();
            }
        }
        return lines;
    }

    private static int TrailingBackslashes(string line) => line.Length - line.TrimEnd('\\').Length;

    private static int SeparatorIndex(string line)
    {
        var index = 0;
        while (index < line.Length && !IsSeparator(line[index]))
        {
            index += line[index] == '\\' ? 2 : 1;
        }
        return Math.Min(index, line.Length);
    }

    private static bool IsSeparator(char character) => character is '=' or ':' or ' ' or '\t';

    private static int ValueStart(string line, int separator)
    {
        var index = separator;
        while (index < line.Length && line[index] is ' ' or '\t')
        {
            index++;
        }
        var hasSign = index < line.Length && line[index] is '=' or ':';
        return hasSign ? SkipBlanks(line, index + 1) : index;
    }

    private static int SkipBlanks(string line, int index) =>
        index + line[index..].TakeWhile(character => character is ' ' or '\t').Count();

    private static string Unescape(string text)
    {
        var result = new StringBuilder();
        for (var index = 0; index < text.Length; index++)
        {
            index = text[index] == '\\' && index + 1 < text.Length ? Escape(text, index, result) : Append(result, text[index], index);
        }
        return result.ToString();
    }

    private static int Append(StringBuilder result, char character, int index)
    {
        result.Append(character);
        return index;
    }

    private static int Escape(string text, int index, StringBuilder result)
    {
        var next = text[index + 1];
        var isUnicode = next == 'u' && index + 6 <= text.Length;
        result.Append(isUnicode ? (char)int.Parse(text.AsSpan(index + 2, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : next switch { 'n' => '\n', 't' => '\t', 'r' => '\r', 'f' => '\f', _ => next });
        return index + (isUnicode ? 5 : 1);
    }
}
