using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: what the producer of a proposal reports about the values of the items that would leave, so that a pipeline says
/// what remains to complete (E1.6, E1.8).
/// </summary>
public sealed record ReportValueNotesQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
