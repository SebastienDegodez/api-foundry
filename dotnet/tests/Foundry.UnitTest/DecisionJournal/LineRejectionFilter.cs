using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.DecisionJournal;

/// <summary>
/// Rejection filter of the acceptance tests: their files hold one example per line, written <c>&lt;operation&gt; &lt;item
/// name&gt;</c>, and the filter drops the lines of the rejected items. The real filter edits APIExamples YAML. Port of
/// LineRejectionFilter.java.
/// </summary>
internal sealed class LineRejectionFilter : IRejectionFilter
{
    public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected)
    {
        var dropped = rejected.Select(Line).ToList();
        return new ProposedFiles(files.Select(file => new ProposedFile(
            file.Path, string.Join("\n", Lines(file.Content).Where(line => !dropped.Contains(line))))));
    }

    /// <summary>The lines of a text as Java's <c>String.lines()</c> reads them: blank lines kept, no trailing empty line.</summary>
    public static IEnumerable<string> Lines(string text)
    {
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    /// <summary>How the scenarios write an example in a file.</summary>
    public static string Line(ReviewItemKey key) => key.Operation.Value + " " + key.ItemName.Value;
}
