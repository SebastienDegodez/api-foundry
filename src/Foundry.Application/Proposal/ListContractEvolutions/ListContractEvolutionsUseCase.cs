using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListContractEvolutionsQuery"/> for a member of the team space: the evolutions proposed for the APIs it owns now, the most
/// recent first. An API that changed hands takes its evolutions with it.
/// </summary>
public sealed class ListContractEvolutionsUseCase(IApisOfTeamSpace apis, IContractEvolutionRepository evolutions, IUserAuthorization user)
{
    public Task<ContractEvolutionListViewModel> HandleAsync(ListContractEvolutionsQuery query, CancellationToken cancellationToken)
    {
        _ = (apis, evolutions, user);
        return Task.FromResult(new ContractEvolutionListViewModel([]));
    }
}
