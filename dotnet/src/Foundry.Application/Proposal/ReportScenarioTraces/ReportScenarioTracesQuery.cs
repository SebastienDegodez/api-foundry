using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: how many Gherkin scenarios of a proposal are traced to an example that would leave, on the scenarios read
/// (E1.3, E5.2).
/// </summary>
public sealed record ReportScenarioTracesQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
