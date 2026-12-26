using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>Team context's <see cref="IOtherTeamClaimSources"/>: what any claim reads, and the option of the administrators. It decides nothing.</summary>
internal sealed class OtherTeamClaimSources(IApiClaimSources claims, IKeptOtherTeamValidationGateway validation) : IOtherTeamClaimSources
{
    public string? Person() => claims.Person();

    public Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken) => claims.KnowsAsync(space, cancellationToken);

    public Task<ApiProvenances> ApisAsync(CancellationToken cancellationToken) => claims.ApisAsync(cancellationToken);

    public Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) => claims.PartnersOfAsync(api, cancellationToken);

    public Task<OtherTeamValidation> OtherTeamValidationAsync(CancellationToken cancellationToken) => validation.ReadAsync(cancellationToken);
}
