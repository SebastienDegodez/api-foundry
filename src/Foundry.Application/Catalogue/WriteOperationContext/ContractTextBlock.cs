using System.Text.RegularExpressions;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A fenced code block of texts of the contract (Q3, as P4.8 for the generated code): its fence is a run of backticks longer
/// than any run the texts hold, three at least, so that no text of the contract closes it, and a text is never read as
/// Markdown (a heading, a link, an instruction for an agent). The line breaks of a text, whatever their kind, stay inside
/// the block.
/// </summary>
internal static partial class ContractTextBlock
{
    private const int Shortest = 3;

    [GeneratedRegex("`+")]
    private static partial Regex Backticks { get; }

    public static string Of(IReadOnlyList<string> lines) => Of(lines, "text");

    /// <summary>The block, its fence announcing the language its lines are written in (<c>csharp</c> for a call).</summary>
    public static string Of(IReadOnlyList<string> lines, string language)
    {
        var content = string.Join('\n', lines.Select(line => line.ReplaceLineEndings("\n")));
        var longest = Backticks.Matches(content).Select(run => run.Length).DefaultIfEmpty(0).Max();
        var fence = new string('`', Math.Max(Shortest, longest + 1));
        return fence + language + "\n" + content + "\n" + fence;
    }
}
