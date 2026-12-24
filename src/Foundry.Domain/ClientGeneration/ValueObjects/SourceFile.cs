namespace Foundry.Domain.ClientGeneration;

/// <summary>A file of the consumer's code as it was read, which Foundry may change (FR-505).</summary>
public sealed record SourceFile(RepositoryPath Path, string Text)
{
    private const char NewLine = '\n';

    /// <summary>The file once these edits are made.</summary>
    internal string With(CodeEdits edits) => edits.Made(Text, new CodeSpan(0, Text.Length));

    /// <summary>
    /// The lines these edits change, before and after. When others of <paramref name="all"/> change the same lines, theirs are
    /// shown too, so that what is shown is what is written.
    /// </summary>
    internal ChangedLines LinesOf(CodeEdits edits, CodeEdits all)
    {
        var piece = Widened(edits.Whole(), all);
        return ChangedLines.Of(LinesIn(Text[piece.Start..piece.End]), LinesIn(all.In(piece).Made(Text, piece)));
    }

    /// <summary>The numbers of the lines these edits do not leave as they are: a line one of them is written under is left.</summary>
    internal IEnumerable<int> LinesChanged(CodeEdits edits)
    {
        var piece = Widened(edits.Whole(), edits);
        var (before, left) = (LinesIn(Text[piece.Start..piece.End]), LinesIn(edits.Made(Text, piece)).ToLookup(line => line));
        var first = NumberAt(piece.Start);
        return before.Index().Where(line => left[line.Item].Count() < before.Count(other => other == line.Item)).Select(line => first + line.Index);
    }

    /// <summary>Whether the line <paramref name="made"/> of the file, once these edits are made, came from this one of the file as it was read.</summary>
    internal bool CameFrom(int line, CodeEdits edits, int made) => LinesBefore(edits, made).Meets(new CodeSpan(line, line + 1));

    /// <summary>Whether the line <paramref name="made"/> of the file, once all are made, came from this line or from those these edits change.</summary>
    internal bool Holds(int line, CodeEdits edits, CodeEdits all, int made)
    {
        var changed = Numbers(edits.Whole());
        return LinesBefore(all, made).Meets(changed.With(new CodeSpan(line, line + 1)));
    }

    /// <summary>The numbers of the lines of the file as it was read that became this line once these edits are made.</summary>
    private CodeSpan LinesBefore(CodeEdits edits, int made) => Numbers(edits.Before(LineAt(With(edits), made)));

    /// <summary>The numbers of the lines that hold this piece, from the first to the one after the last.</summary>
    private CodeSpan Numbers(CodeSpan piece) => new(NumberAt(piece.Start), NumberAt(piece.End) + 1);

    private int NumberAt(int place) => 1 + Text.AsSpan(0, place).Count(NewLine);

    /// <summary>The line of this number, without its end.</summary>
    private static CodeSpan LineAt(string text, int number)
    {
        var start = Enumerable.Range(1, number - 1).Aggregate(0, (from, _) => After(text, from));
        var end = text.IndexOf(NewLine, start);
        return new CodeSpan(start, end < 0 ? text.Length : end);
    }

    /// <summary>
    /// The whole lines that hold this piece, and each edit made in them, which may bring lines of its own: the edits are in the
    /// order of the text, so that one way then the other meets them all.
    /// </summary>
    private CodeSpan Widened(CodeSpan piece, CodeEdits all) => all.Concat(all.Reverse()).Aggregate(Lines(piece), (wider, edit) => edit.Span.Meets(wider) ? Lines(wider.With(edit.Span)) : wider);

    /// <summary>The whole lines that hold this piece, the end of the last one included.</summary>
    private CodeSpan Lines(CodeSpan piece) =>
        new(Text.AsSpan(0, piece.Start).LastIndexOf(NewLine) + 1, After(Text, Math.Max(piece.End - 1, piece.Start)));

    /// <summary>Where the line after this place starts; the end of the text after the last one.</summary>
    private static int After(string text, int place) => text.IndexOf(NewLine, place) is >= 0 and var end ? end + 1 : text.Length;

    private static List<string> LinesIn(string text) =>
        [.. (text.EndsWith(NewLine) ? text[..^1] : text).Split(NewLine).Take(text.Length == 0 ? 0 : int.MaxValue).Select(line => line.TrimEnd('\r'))];
}
