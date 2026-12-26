using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListOtherTeamClaimsQuery"/> (A4.6): for a person signed in to the web page who contributes to a team space, the claims
/// of the others, each with what keeps them from validating it. Anyone else reads none, nor does anybody while the option is disabled (A4.7).
/// An API they are not told of is not named.
/// </summary>
public sealed class ListOtherTeamClaimsUseCase(IKeptApiClaimsGateway journal, IOtherTeamClaimSources sources, IUserAuthorization authorization)
{
    public async Task<OtherTeamClaimsViewModel> HandleAsync(ListOtherTeamClaimsQuery query, CancellationToken cancellationToken)
    {
        var validator = ClaimValidators.Of(authorization);
        if (sources.Person() is null || !(await sources.OtherTeamValidationAsync(cancellationToken)).IsActive())
        {
            return OtherTeamClaimsViewModel.None;
        }

        var claims = OtherTeamClaims.Of(await journal.ReadAsync(cancellationToken), validator);
        var apis = (await sources.ApisAsync(cancellationToken)).SeenBy(validator.Spaces);
        List<OtherTeamClaimViewModel> shown = [];
        foreach (var claimed in claims.Shown(apis))
        {
            var wanted = claimed.Change.Claim.Wanted;
            shown.Add(OtherTeamClaimViewModel.Of(claimed, claims.ObstacleTo(wanted, apis, await sources.PartnersOfAsync(wanted.Api, cancellationToken))));
        }

        return new OtherTeamClaimsViewModel(shown);
    }
}
