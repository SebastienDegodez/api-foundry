using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the YAML editing of the proposed APIExamples files until it is ported (Java's <c>YamlRejectionFilter</c>,
/// <c>YamlExampleCorrector</c> and <c>ContractValueConformance</c>). Fails closed: files without a rejected item go out as
/// they are, a rejected item cannot be taken out (501, <see cref="AdapterNotPortedException"/>), and a correction is refused as one whose path the
/// example cannot follow (<c>CorrectedPathNotWritable</c>, 422).
/// </summary>
public sealed class PendingYamlEditing : IRejectionFilter, IExampleCorrector, IValueConformance
{
    public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected)
    {
        ArgumentNullException.ThrowIfNull(rejected);
        return rejected.Count == 0
            ? files
            : throw new AdapterNotPortedException("rejection filter of the APIExamples files");
    }

    public ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction)
    {
        ArgumentNullException.ThrowIfNull(correction);
        throw new CorrectedPathNotWritableException(correction.Path.Text);
    }

    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) => ConformanceFindings.None();
}
