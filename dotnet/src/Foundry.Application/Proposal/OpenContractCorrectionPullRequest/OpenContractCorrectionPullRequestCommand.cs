using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: a person opens the pull request of the corrected version of an audited contract, onto the repository and
/// branch it was read from (E1.9, E1.15, E2.4), as she previewed it: <paramref name="Previewed"/> is the digest of the
/// corrected text her preview showed.
/// </summary>
public sealed record OpenContractCorrectionPullRequestCommand(TeamSpaceId TeamSpaceId, string Contract, string Previewed, Reviewer Author);
