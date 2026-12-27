using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The claims on the APIs as a person of another team answers them (A4.6, A4.8): they validate the only claim on an API when they contribute
/// to another team space, belong in no way to the one that claims and did not make the claim. Refusing, choosing between several teams and
/// showing an API outside the company again stay with the administrators of the instance.
/// </summary>
public sealed class OtherTeamClaims
{
    private readonly ApiClaims claims;
    private readonly ClaimValidator validator;

    private OtherTeamClaims(ApiClaims claims, ClaimValidator validator)
    {
        this.claims = claims;
        this.validator = validator;
    }

    /// <summary>These claims, before this person.</summary>
    public static OtherTeamClaims Of(ApiClaims claims, ClaimValidator validator) => new(claims, validator);

    /// <summary>
    /// The claims shown to them, in the order they were recorded: those of the other teams on an API without owner among these. None for who
    /// contributes to no other team space.
    /// </summary>
    public IReadOnlyList<ApiClaimEntry> Shown(ApiProvenances apis) =>
        [.. Answerable(apis).Where(entry => validator.Memberships.ContributeBeside(entry.Change.Claim.Wanted.Space))];

    /// <summary>What keeps them from validating this claim, on an API these readers outside the company would read again; none when nothing does.</summary>
    public ClaimObstacle? ObstacleTo(ApiClaimEntry claimed, ApiProvenances apis, ReadersOnceOwned outside)
    {
        if (claims.Waiting(apis).Count(entry => entry.Change.Claim.Wanted.Api == claimed.Change.Claim.Wanted.Api) > 1)
        {
            return ClaimObstacle.SeveralTeamsClaim;
        }

        return validator.ObstacleBefore(claimed) ?? KeptForAdministrator(outside);
    }

    /// <summary>
    /// The decision that assigns the API to the space of this claim, the same as when an administrator validates it (<see cref="ApiClaims.Validate"/>).
    /// Refused with <see cref="ApiClaimNotWaitingException"/> when the claim waits no more or its API is not among these without owner, with
    /// <see cref="ClaimNotTheirsToValidateException"/> when something keeps them from it.
    /// </summary>
    public ApiClaimAnswer Validate(ApiClaim claim, ApiProvenances apis, ReadersOnceOwned outside, ApiAssignmentTrace trace)
    {
        var claimed = Answerable(apis).FirstOrDefault(entry => entry.Change.Claim.Id == claim.Id) ?? throw new ApiClaimNotWaitingException();
        if (ObstacleTo(claimed, apis, outside) is { } obstacle)
        {
            throw new ClaimNotTheirsToValidateException(obstacle);
        }

        return claims.Validate(claim, apis, new ConfirmedPartners(outside.Partners, PartnersRead.None), trace);
    }

    private IEnumerable<ApiClaimEntry> Answerable(ApiProvenances apis) =>
        claims.Waiting(apis).Where(entry => apis.Of(entry.Change.Claim.Wanted.Api)?.Owner.IsCommon() == true);

    /// <summary>
    /// The one place of this rule: a claim whose validation would show the API outside the company again is left to an administrator. The same
    /// reason whoever the readers are, whose names only the administrators read while the API has no owner.
    /// </summary>
    private static ClaimObstacle? KeptForAdministrator(ReadersOnceOwned outside) =>
        outside.Any() ? ClaimObstacle.ClaimKeptForAdministrator : null;
}
