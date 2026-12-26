using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>Team context's <see cref="IApiClaimSources"/>: the person and the spaces told by Access, the APIs and their partners by the Catalogue. It decides nothing.</summary>
internal sealed class ApiClaimSources(IPersonAtTheWebPage person, IKnownTeamSpaces spaces, IApiProvenances apis, IAssignableApis partners) : IApiClaimSources
{
    public string? Person() => person.Name();

    public Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken) => spaces.KnowsAsync(space, cancellationToken);

    public async Task<ApiProvenances> ApisAsync(CancellationToken cancellationToken)
    {
        var (known, privates) = await apis.ReadAsync(cancellationToken);
        return new ApiProvenances(known, privates);
    }

    public Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) => partners.PartnersOfAsync(api, cancellationToken);
}
