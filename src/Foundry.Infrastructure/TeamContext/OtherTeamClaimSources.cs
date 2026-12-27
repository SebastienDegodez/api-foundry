using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Team context's <see cref="IOtherTeamClaimSources"/>: what any claim reads, the option of the administrators, the spaces and the rights told by
/// Access, those the bindings and the assignments name, and the readers outside the company told by the Catalogue. It decides nothing.
/// </summary>
internal sealed class OtherTeamClaimSources(
    IApiClaimSources claims, IKeptOtherTeamValidationGateway validation, IRecognisedSpaces recognised, IInstanceBindings bindings, IRightsReadAgain rights, IReadersOnceOwned outside)
    : IOtherTeamClaimSources
{
    public string? Person() => claims.Person();

    public Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken) => claims.KnowsAsync(space, cancellationToken);

    public Task<ApiProvenances> ApisAsync(CancellationToken cancellationToken) => claims.ApisAsync(cancellationToken);

    public Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) => claims.PartnersOfAsync(api, cancellationToken);

    public Task<OtherTeamValidation> OtherTeamValidationAsync(CancellationToken cancellationToken) => validation.ReadAsync(cancellationToken);

    public async Task<IReadOnlyCollection<TeamSpaceId>> RecognisedSpacesAsync(CancellationToken cancellationToken) =>
        [.. (await recognised.ReadAsync(cancellationToken)).Union((await bindings.OwnersAsync(cancellationToken)).TeamSpaces)];

    public Task<IUserAuthorization> RightsNowAsync(CancellationToken cancellationToken) => rights.ReadAsync(cancellationToken);

    public Task<ReadersOnceOwnedOf> ReadersOnceOwnedAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => outside.ReadAsync(apis, cancellationToken);
}
