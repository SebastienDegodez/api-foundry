using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: propose for review the candidate examples observed traffic gives this API, in the caller's team space (E2.3),
/// when the API is the team's own or common (API ownership rule).
/// </summary>
public sealed record ProposeTrafficExamplesCommand(string ProposalId, TeamSpaceId TeamSpaceId, ApiIdentity Api);
