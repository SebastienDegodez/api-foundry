using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: a person of the team space decides who is right on one divergence (<c>contract-outdated</c>,
/// <c>implementation-suspect</c>) or ignores its rule for its API (<c>rule-ignored</c>) (E2.10, E2.6, principle 1).
/// </summary>
public sealed record DecideDivergenceCommand(TeamSpaceId TeamSpaceId, DivergenceReference Divergence, string Choice, Decider Decider);
