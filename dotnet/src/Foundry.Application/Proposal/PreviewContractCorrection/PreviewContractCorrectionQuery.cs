using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request the corrected version of an audited contract would open (E1.9, E1.15); nothing is written.</summary>
public sealed record PreviewContractCorrectionQuery(TeamSpaceId TeamSpaceId, string Contract, Reviewer Author);
