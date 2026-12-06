using System.Globalization;
using System.Text;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The <c>java.text.MessageFormat</c> subset of the message files: <c>{n}</c>, <c>{n,number,#}</c>,
/// <c>{n,choice,limit#text|limit&lt;text}</c> and quotes (<c>''</c> is one quote, a text between quotes is literal). A
/// whole number written by <c>{n}</c> is grouped by thousands as the language's <c>NumberFormat</c> does (<c>1,234</c>,
/// the narrow no-break space in French); <c>{n,number,#}</c> is never grouped.
/// </summary>
internal static class MessagePattern
{
    public static string Format(string pattern, object[] arguments, string grouping = ",")
    {
        var result = new StringBuilder();
        var index = 0;
        while (index < pattern.Length)
        {
            index = Next(pattern, index, arguments, grouping, result);
        }
        return result.ToString();
    }

    private static int Next(string pattern, int index, object[] arguments, string grouping, StringBuilder result)
    {
        var character = pattern[index];
        return character switch
        {
            '\'' => Quoted(pattern, index, result),
            '{' => Argument(pattern, index, arguments, grouping, result),
            _ => Literal(character, index, result),
        };
    }

    private static int Literal(char character, int index, StringBuilder result)
    {
        result.Append(character);
        return index + 1;
    }

    private static int Quoted(string pattern, int index, StringBuilder result)
    {
        var isEscapedQuote = index + 1 < pattern.Length && pattern[index + 1] == '\'';
        var close = isEscapedQuote ? index + 1 : pattern.IndexOf('\'', index + 1);
        var end = close < 0 ? pattern.Length : close;
        result.Append(isEscapedQuote ? "'" : pattern[(index + 1)..end]);
        return end + 1;
    }

    private static int Argument(string pattern, int index, object[] arguments, string grouping, StringBuilder result)
    {
        var close = Closing(pattern, index);
        var parts = Split(pattern[(index + 1)..close], ',', 3);
        var value = arguments[int.Parse(parts[0], CultureInfo.InvariantCulture)];
        result.Append(parts.Count > 2 && parts[1].Trim() == "choice" ? Choice(parts[2], value, arguments, grouping) : Plain(parts, value, grouping));
        return close + 1;
    }

    private static string Plain(List<string> parts, object value, string grouping) =>
        value is int or long && parts.Count > 2 && parts[1].Trim() == "number" && parts[2].Trim() == "#" ? Convert.ToString(value, CultureInfo.InvariantCulture)!
        : value is int or long && parts.Count == 1 ? Grouped(Convert.ToInt64(value, CultureInfo.InvariantCulture), grouping)
        : Convert.ToString(value, CultureInfo.InvariantCulture)!;

    private static string Grouped(long number, string grouping)
    {
        var digits = Math.Abs((decimal)number).ToString("0", CultureInfo.InvariantCulture);
        var groups = new List<string>();
        for (var end = digits.Length; end > 0; end -= 3)
        {
            groups.Insert(0, digits[Math.Max(0, end - 3)..end]);
        }
        return (number < 0 ? "-" : string.Empty) + string.Join(grouping, groups);
    }

    private static int Closing(string pattern, int open)
    {
        var depth = 0;
        var index = open;
        do
        {
            depth += pattern[index] == '{' ? 1 : pattern[index] == '}' ? -1 : 0;
            index++;
        }
        while (depth > 0 && index < pattern.Length);
        return index - 1;
    }

    private static List<string> Split(string text, char separator, int maximum)
    {
        List<string> parts = [];
        var start = 0;
        var depth = 0;
        for (var index = 0; index < text.Length && parts.Count < maximum - 1; index++)
        {
            depth += text[index] == '{' ? 1 : text[index] == '}' ? -1 : 0;
            if (text[index] == separator && depth == 0)
            {
                parts.Add(text[start..index]);
                start = index + 1;
            }
        }
        parts.Add(text[start..]);
        return parts;
    }

    private static string Choice(string style, object value, object[] arguments, string grouping)
    {
        // As java.text.ChoiceFormat: the last limit the number reaches wins; under the first limit, the first choice.
        var number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
        var choices = SplitChoices(style);
        var chosen = Text(choices[0]);
        foreach (var choice in choices)
        {
            chosen = Reaches(choice, number) ? Text(choice) : chosen;
        }
        return Format(chosen, arguments, grouping);
    }

    private static int Mark(string choice) => choice.IndexOfAny(['#', '<', '\u2264']);

    private static string Text(string choice) => choice[(Mark(choice) + 1)..];

    private static bool Reaches(string choice, double number)
    {
        var mark = Mark(choice);
        var limit = double.Parse(choice[..mark], CultureInfo.InvariantCulture);
        return choice[mark] == '<' ? number > limit : number >= limit;
    }

    private static List<string> SplitChoices(string style) => Split(style, '|', int.MaxValue);
}
