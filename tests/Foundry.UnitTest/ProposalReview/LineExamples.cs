using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ProposalReview;

/// <summary>
/// Examples files of the acceptance tests: one value of an example per line, written <c>&lt;operation&gt; &lt;item name&gt; |
/// &lt;path&gt; = &lt;value&gt;</c>. The rejection filter drops the lines of the rejected items and the corrector rewrites the
/// value of one line. The real gateways edit APIExamples YAML. Port of LineExamples.java.
/// </summary>
internal sealed class LineExamples : IRejectionFilter, IExampleCorrector
{
    private const string Separator = " | ";

    public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected)
    {
        var dropped = rejected.Select(Example).ToList();
        return Rewrite(files,
            line => dropped.Any(example => line.StartsWith(example + Separator, StringComparison.Ordinal)) ? null : line);
    }

    public ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction)
    {
        var corrected = Line(key, correction.Path.Text, "");
        return Rewrite(files,
            line => line.StartsWith(corrected, StringComparison.Ordinal) ? Line(key, correction.Path.Text, correction.Value.Text) : line);
    }

    /// <summary>How the scenarios write one value of an example in a file.</summary>
    public static string Line(ReviewItemKey key, string path, string value) => Example(key) + Separator + path + " = " + value;

    private static string Example(ReviewItemKey key) => key.Operation.Value + " " + key.ItemName.Value;

    private static ProposedFiles Rewrite(ProposedFiles files, Func<string, string?> edit) =>
        new(files.Select(file => new ProposedFile(file.Path,
            string.Join("\n", PlainText.Lines(file.Content).Select(edit).OfType<string>()))));
}
