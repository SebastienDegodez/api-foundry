using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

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
        return new ProposedFiles(files.Select(file => new ProposedFile(file.Path,
            string.Join("\n", PlainText.Lines(file.Content).Where(line => !dropped.Contains(line))))));
    }

    /// <summary>How the scenarios write an example in a file.</summary>
    public static string Line(ReviewItemKey key) => key.Operation.Value + " " + key.ItemName.Value;
}
