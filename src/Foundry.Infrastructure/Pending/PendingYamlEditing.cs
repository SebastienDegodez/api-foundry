using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the correction of the proposed APIExamples files and its conformance to the contract until they are ported
/// (Java's <c>YamlExampleCorrector</c> and <c>ContractValueConformance</c>). Fails closed: a correction is refused as one
/// whose path the example cannot follow (<c>CorrectedPathNotWritable</c>, 422), and the conformance of an edited value is
/// not judged (501), never answered as conforming.
/// </summary>
public sealed class PendingYamlEditing : IExampleCorrector, IValueConformance
{
    public ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction)
    {
        ArgumentNullException.ThrowIfNull(correction);
        throw new CorrectedPathNotWritableException(correction.Path.Text);
    }

    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) =>
        throw new AdapterNotPortedException("schema conformance of an edited value");
}
