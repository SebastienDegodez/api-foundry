using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ListAgentFindingsQuery"/>: for each API the team space owns, the criteria its last score does not earn in full for the
/// agents, as the score kept them, but those its audit already tells. Only a member of the team space reads them (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListAgentFindingsUseCase(IKeptScoresGateway scores, IScorableContracts contracts, ITeamApis apis, IAuditedDefects audited, IUserAuthorization user)
{
    private static readonly IReadOnlySet<string> NoRule = new HashSet<string>();

    public async Task<AgentFindingsViewModel> HandleAsync(ListAgentFindingsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var owned = (await apis.OwnedByAsync(query.TeamSpaceId, user.TeamSpaces(), cancellationToken)).ToHashSet();
        owned.IntersectWith((await contracts.ApisAsync(cancellationToken)).Select(api => api.Name));
        var rules = await audited.OfAsync(query.TeamSpaceId, cancellationToken);
        return new([.. (await scores.LastOfAsync(owned, cancellationToken))
            .OrderBy(kept => kept.Origin.Text.Api.Name.Value, StringComparer.Ordinal)
            .SelectMany(kept => FindingsOf(kept, rules))]);
    }

    private static IEnumerable<AgentFindingViewModel> FindingsOf(KeptScore kept, IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>> rules)
    {
        var api = kept.Origin.Text.Api;
        return kept.LackedByAgents(rules.GetValueOrDefault(api, NoRule)).Select(lack => AgentFindingViewModel.Of(api, lack));
    }
}
