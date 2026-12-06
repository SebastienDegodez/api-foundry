using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the files a proposal would let out, once the checks of E1.10 found no failure in them, for a pipeline
/// generation (E1.6).
/// </summary>
public sealed record ExportDeliveryQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
