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
        return ReportOf(proposals.Find(query.ProposalId, query.TeamSpaceId) ?? throw new ProposalNotFoundException(query.ProposalId), query);
    }

    public async ValueTask<OperationCoverageReportViewModel> HandleAsync(ReportOperationCoverageQuery query, CancellationToken cancellationToken) =>
        ReportOf(await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId), query);

    private static OperationCoverageReportViewModel ReportOf(Foundry.Domain.Proposal.Proposal proposal, ReportOperationCoverageQuery query)
    {
        var techniques = new TechniquesByOperation();
        proposal.DescribeTo(techniques);
        return new OperationCoverageReportViewModel(new ValueList<OperationCoverage>(query.Operations.Select(techniques.CoverageOf)));
    }
}
