using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query of the open host service: may this proposal leave Foundry, check by check (E1.10)?</summary>
public sealed record CheckDeliveryQuery(string ProposalId, TeamSpaceId TeamSpaceId);
