using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What the contract says of an edited value (E5.5): one finding per broken constraint; none when the value
/// conforms.
/// </summary>
public sealed record ConformanceFindings(ValueList<ConformanceFinding> Findings)
{
    public static ConformanceFindings None()
    {
        return new ConformanceFindings([]);
    }

    public bool Conforms()
    {
        return Findings.Count == 0;
    }

    internal void RequireConforming(CorrectedPath path)
    {
        if (!Conforms())
        {
            throw new CorrectedValueOutOfContractException(path.Text, this);
        }
    }

    public IEnumerable<ConformanceFinding> Stream()
    {
        return Findings;
    }
}
