using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: download the examples archive of an approved proposal (E1.5).</summary>
public sealed record DownloadExamplesArchiveQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
