using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReportOperationCoverageQuery"/>: for each operation given, in its order, the techniques of the
/// proposal's items that would leave; or <see cref="ProposalNotFoundException"/>. Nothing is stored, no event is raised.
/// </summary>
public sealed class ReportOperationCoverageUseCase(IProposalRepository proposals)
{
    public OperationCoverageReportViewModel Handle(ReportOperationCoverageQuery query)
    {
        var techniques = new TechniquesByOperation();
        (proposals.Find(query.ProposalId, query.TeamSpaceId) ?? throw new ProposalNotFoundException(query.ProposalId)).DescribeTo(techniques);
        return new OperationCoverageReportViewModel(new ValueList<OperationCoverage>(query.Operations.Select(techniques.CoverageOf)));
    }
}
