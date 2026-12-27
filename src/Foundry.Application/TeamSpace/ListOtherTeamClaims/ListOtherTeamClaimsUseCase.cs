using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListOtherTeamClaimsQuery"/> (A4.6): for a person signed in to the web page who contributes to a team space, the claims
/// of the others, each with what keeps them from validating it. Anyone else reads none, nor does anybody while the option is disabled (A4.7).
/// An API they are not told of is not named, and the claim of a space Foundry no longer knows, which nobody can validate, is not shown.
/// </summary>
public sealed class ListOtherTeamClaimsUseCase(IKeptApiClaimsGateway journal, IOtherTeamClaimSources sources, IUserAuthorization authorization)
{
    public async Task<OtherTeamClaimsViewModel> HandleAsync(ListOtherTeamClaimsQuery query, CancellationToken cancellationToken)
    {
        if (sources.Person() is not { } person || !(await sources.OtherTeamValidationAsync(cancellationToken)).IsActive())
        {
            return OtherTeamClaimsViewModel.None;
        }

        var recognised = await sources.RecognisedSpacesAsync(cancellationToken);
        var validator = ClaimValidators.Of(person, authorization, recognised);
        var claims = OtherTeamClaims.Of(await journal.ReadAsync(cancellationToken), validator);
        var apis = (await sources.ApisAsync(cancellationToken)).SeenBy(authorization.TeamSpaces());
        var shown = await OfKnownSpacesAsync(claims.Shown(apis), recognised, cancellationToken);
        var outside = await sources.ReadersOnceOwnedAsync([.. shown.Select(claimed => claimed.Change.Claim.Wanted.Api).Distinct()], cancellationToken);
        return new OtherTeamClaimsViewModel(
            [.. shown.Select(claimed => OtherTeamClaimViewModel.Of(claimed, claims.ObstacleTo(claimed, apis, outside(claimed.Change.Claim.Wanted.Api))))]);
    }

    private async Task<IReadOnlyList<ApiClaimEntry>> OfKnownSpacesAsync(
        IReadOnlyList<ApiClaimEntry> claimed, IReadOnlyCollection<TeamSpaceId> recognised, CancellationToken cancellationToken)
    {
        var unknown = new HashSet<TeamSpaceId>();
        foreach (var space in claimed.Select(entry => entry.Change.Claim.Wanted.Space).Distinct().Except(recognised))
        {
            if (!await sources.KnowsAsync(space, cancellationToken))
            {
                unknown.Add(space);
            }
        }

        return [.. claimed.Where(entry => !unknown.Contains(entry.Change.Claim.Wanted.Space))];
    }
}
