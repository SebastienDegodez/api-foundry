using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Handles <see cref="ListSentEvolutionsQuery"/> for a member of the team space, the most recent first.</summary>
public sealed class ListSentEvolutionsUseCase(IContractEvolutionRepository evolutions, IUserAuthorization user)
{
    public async Task<ValueList<SentEvolutionViewModel>> HandleAsync(ListSentEvolutionsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var sent = await evolutions.ProposedByAsync(query.TeamSpaceId, cancellationToken);
        return [.. sent.Select(SentEvolutionViewModel.Of).OrderByDescending(evolution => evolution.Sent.Filed.At).ThenBy(evolution => evolution.Sent.Id.Value, StringComparer.Ordinal)];
    }
}
