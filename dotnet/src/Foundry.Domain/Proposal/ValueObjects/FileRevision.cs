namespace Foundry.Domain.Proposal;

/// <summary>
/// One file as it is and as an edit revises it (E5.3): its current and its revised text. Lines are compared without
/// their endings.
/// </summary>
public sealed record FileRevision(DocumentText Current, DocumentText Revised)
{
    public FileRevision(string current, string revised)
        : this(new DocumentText(current), new DocumentText(revised))
    {
    }

    public LineDifferences Differences()
    {
        List<string> currentLines = [.. TextLines.Of(Current.Value)];
        List<string> revisedLines = [.. TextLines.Of(Revised.Value)];
        int prefix = CommonPrefix(currentLines, revisedLines);
        int suffix = CommonSuffix(currentLines.Skip(prefix).ToList(), revisedLines.Skip(prefix).ToList());
        RevisionLines middle = new(
            [.. currentLines.Skip(prefix).Take(currentLines.Count - suffix - prefix)],
            [.. revisedLines.Skip(prefix).Take(revisedLines.Count - suffix - prefix)]);
        return new LineDifferences(
        [
            .. Kept(currentLines.Take(prefix)),
            .. middle.Differences().Stream(),
            .. Kept(currentLines.Skip(currentLines.Count - suffix)),
        ]);
    }

    internal bool ChangesNothing()
    {
        return TextLines.Of(Current.Value).SequenceEqual(TextLines.Of(Revised.Value));
    }

    private static int CommonPrefix(List<string> first, List<string> second)
    {
        return Enumerable.Range(0, Math.Min(first.Count, second.Count))
            .TakeWhile(index => first[index] == second[index]).Count();
    }

    private static int CommonSuffix(List<string> first, List<string> second)
    {
        return Enumerable.Range(0, Math.Min(first.Count, second.Count))
            .TakeWhile(index => first[first.Count - 1 - index] == second[second.Count - 1 - index]).Count();
    }

    private static IEnumerable<LineDifference> Kept(IEnumerable<string> lines)
    {
        return lines.Select(text => new LineDifference(LineChange.Unchanged, text));
    }
}
