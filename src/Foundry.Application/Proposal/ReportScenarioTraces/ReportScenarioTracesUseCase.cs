using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReportScenarioTracesQuery"/>: the scenarios of the proposal's items and those its producer reports
/// nothing links, and among them the ones an item that would leave traces; or <see cref="ProposalNotFoundException"/>.
/// Nothing is stored, no event is raised.
/// </summary>
public sealed class ReportScenarioTracesUseCase(IProposalRepository proposals)
{
    public ScenarioTraceReportViewModel Handle(ReportScenarioTracesQuery query)
    {
        var traces = new ScenarioTraces();
        (proposals.Find(query.ProposalId, query.TeamSpaceId) ?? throw new ProposalNotFoundException(query.ProposalId)).DescribeTo(traces);
        return traces.Report();
    }
}
