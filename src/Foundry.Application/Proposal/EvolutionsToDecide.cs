using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The evolution a person decides on: one proposed for an API their team space owns now (<see cref="EvolutionReservedToOwnerTeamException"/>
/// otherwise), which they may change (<see cref="IUserAuthorization.RequireChange(TeamSpaceId, ApiName)"/>, A2.2), and still in review.
/// </summary>
internal static class EvolutionsToDecide
{
    /// <summary>A person decides, never their agent (A6.8), for a team space they belong to.</summary>
    public static void RequireDecider(IUserAuthorization user, TeamSpaceId space)
    {
        user.RequireReviewer();
        user.RequireTeamMember(space);
    }

    public static ContractEvolution Of(IReadOnlyList<ContractEvolution> owned, EvolutionId id, TeamSpaceId space, IUserAuthorization user)
    {
        var evolution = owned.FirstOrDefault(evolution => evolution.Id == id) ?? throw new EvolutionReservedToOwnerTeamException();
        user.RequireChange(space, evolution.File().Subject.Api.Name);
        evolution.RequireInReview();
        return evolution;
    }
}
