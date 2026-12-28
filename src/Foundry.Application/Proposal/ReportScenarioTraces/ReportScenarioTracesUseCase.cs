using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReportScenarioTracesQuery"/>: the scenarios of the proposal's items and those its producer reports
/// nothing links, and among them the ones an item that would leave traces; or <see cref="ProposalNotFoundException"/>.
/// Nothing is stored, no event is raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReportScenarioTracesUseCase(IProposalRepository proposals, IUserAuthorization user)
{
    public async Task<ScenarioTraceReportViewModel> HandleAsync(ReportScenarioTracesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var traces = new ScenarioTraces();
        (await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(query.ProposalId)).DescribeTo(traces);
        return traces.Report();
    }
}
