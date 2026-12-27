using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The person who answers a claim of another team, as these rights say it: everything they belong to, but only the spaces of
/// <see cref="IOtherTeamClaimSources.RecognisedSpacesAsync"/> among those they change. Takes its port as an argument.
/// </summary>
internal static class ClaimValidators
{
    internal static ClaimValidator Of(string person, IUserAuthorization rights, IReadOnlyCollection<TeamSpaceId> recognised) =>
        new(person, new Memberships(rights.TeamSpaces(), [.. rights.ChangeableTeamSpaces().Where(recognised.Contains)]));
}
