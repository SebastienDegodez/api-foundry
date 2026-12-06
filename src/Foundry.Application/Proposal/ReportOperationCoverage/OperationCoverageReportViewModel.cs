using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of <see cref="ReportOperationCoverageQuery"/>: the coverage of each operation of the contract, in its order,
/// how many have a nominal example and an error example (E1.6), and how many each technique covers (E5.2).
/// </summary>
public sealed record OperationCoverageReportViewModel(ValueList<OperationCoverage> Operations)
{
    /// <summary>How many operations the contract has.</summary>
    public int OperationCount() => Operations.Count;

    /// <summary>How many operations have a nominal example.</summary>
    public int WithNominal() => Count(operation => operation.HasNominal());

    /// <summary>How many operations have an example of a declared error response.</summary>
    public int WithError() => Count(operation => operation.HasError());

    /// <summary>How many operations an item of that technique covers (E5.2).</summary>
    public int CoveredBy(TechniqueCode technique) => Count(operation => operation.Techniques.Contains(technique));

    private int Count(Func<OperationCoverage, bool> covered) => Operations.Count(covered);
}
