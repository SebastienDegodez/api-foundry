using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Handles <see cref="ListSentEvolutionsQuery"/> for a member of the team space, the most recent first.</summary>
#pragma warning disable CS9113, CA1822 // to write
public sealed class ListSentEvolutionsUseCase(IContractEvolutionRepository evolutions, IUserAuthorization user)
{
    public Task<ValueList<SentEvolutionViewModel>> HandleAsync(ListSentEvolutionsQuery query, CancellationToken cancellationToken) => Task.FromResult<ValueList<SentEvolutionViewModel>>([]);
}
