using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListContractEvolutionsQuery"/> for a member of the team space: the evolutions proposed for the APIs it owns now, the most
/// recent first. An API that changed hands takes its evolutions with it, without the reasons of its former team.
/// </summary>
public sealed class ListContractEvolutionsUseCase(IApisOfTeamSpace apis, IContractEvolutionRepository evolutions, IUserAuthorization user)
{
    public async Task<ContractEvolutionListViewModel> HandleAsync(ListContractEvolutionsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var proposed = await evolutions.AboutAsync(await apis.OwnedByAsync(query.TeamSpaceId, cancellationToken), cancellationToken);
        return new([.. proposed.Select(evolution => new ContractEvolutionViewModel(evolution.Id, evolution.File().Filed, evolution.File().Subject, evolution.State, evolution.Decision()?.AsReadBy(query.TeamSpaceId))).OrderByDescending(evolution => evolution.Filed.At).ThenBy(evolution => evolution.Id.Value, StringComparer.Ordinal)]);
    }
}
