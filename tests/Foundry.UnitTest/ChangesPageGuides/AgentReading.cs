namespace Foundry.UnitTest.ChangesPageGuides;

/// <summary>A change as an agent reads it in the Markdown: its sentence, its verdict, the text of its guide when it is given, and every line outside the blocks under it.</summary>
internal sealed record ReadChange(string Sentence, string Verdict, string? Guide, IReadOnlyList<string> Lines);

/// <summary>
/// The French Markdown of the « Changements » page as an agent reads it: the lines outside the fenced blocks, and each
/// change, from its block « Changement : … » to the next change, operation or version.
/// </summary>
internal sealed record AgentReading(IReadOnlyList<string> Outside, IReadOnlyList<ReadChange> Changes)
{
    private const string Sentence = "Changement : ";
    private const string Verdict = "Classement : ";

    public static AgentReading Of(string markdown)
    {
        var parts = PartsOf(markdown);
        var starts = Enumerable.Range(0, parts.Count).Where(at => parts[at].Block && parts[at].Text.StartsWith(Sentence, StringComparison.Ordinal)).ToList();
        return new([.. parts.Where(part => !part.Block).Select(part => part.Text)], [.. starts.Select(at => ChangeAt(parts, at))]);
    }

    private static ReadChange ChangeAt(List<Part> parts, int at)
    {
        List<Part> under = [.. parts.Skip(at + 1).TakeWhile(part => part.Block ? !part.Text.StartsWith(Sentence, StringComparison.Ordinal) : !part.Text.StartsWith('#'))];
        var guide = under.FindIndex(part => !part.Block && part.Text == "Guide de migration :");
        List<string> lines = [.. under.Where(part => !part.Block).Select(part => part.Text)];
        return new(parts[at].Text[Sentence.Length..], lines.First(line => line.StartsWith(Verdict, StringComparison.Ordinal))[Verdict.Length..], guide < 0 ? null : under[guide + 1].Text, lines);
    }

    private static List<Part> PartsOf(string markdown)
    {
        List<Part> parts = [];
        List<string>? open = null;
        var fence = string.Empty;
        foreach (var line in markdown.Split('\n'))
        {
            if (open is null && line.StartsWith("```", StringComparison.Ordinal))
            {
                (open, fence) = ([], new string('`', line.TakeWhile(character => character == '`').Count()));
            }
            else if (open is not null && line == fence)
            {
                parts.Add(new Part(true, string.Join('\n', open)));
                open = null;
            }
            else if (open is not null)
            {
                open.Add(line);
            }
            else if (line.Length > 0)
            {
                parts.Add(new Part(false, line));
            }
        }

        return parts;
    }

    private sealed record Part(bool Block, string Text);
}
