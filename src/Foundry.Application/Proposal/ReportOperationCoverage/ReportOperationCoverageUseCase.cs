using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReportOperationCoverageQuery"/>: for each operation given, in its order, the techniques of the
/// proposal's items that would leave; or <see cref="ProposalNotFoundException"/>. Nothing is stored, no event is raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReportOperationCoverageUseCase(IProposalRepository proposals, IUserAuthorization user)
{
    public async ValueTask<OperationCoverageReportViewModel> HandleAsync(ReportOperationCoverageQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return ReportOf(await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId), query);
    }

    private static OperationCoverageReportViewModel ReportOf(Foundry.Domain.Proposal.Proposal proposal, ReportOperationCoverageQuery query)
    {
        var techniques = new TechniquesByOperation();
        proposal.DescribeTo(techniques);
        return new OperationCoverageReportViewModel(new ValueList<OperationCoverage>(query.Operations.Select(techniques.CoverageOf)));
    }
}
