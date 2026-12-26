using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>The person who answers a claim of another team, as their rights say it now. Takes its port as an argument.</summary>
internal static class ClaimValidators
{
    internal static ClaimValidator Of(IUserAuthorization authorization) => new(authorization.TeamSpaces(), authorization.ChangeableTeamSpaces());
}
