using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The claims on the APIs as a person of another team answers them (A4.6, A4.8): they validate the only claim on an API when they contribute
/// to another team space and belong in no way to the one that claims. Refusing, choosing between several teams and opening an API to partners
/// again stay with the administrators of the instance.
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
        [.. Answerable(apis).Where(entry => validator.ContributesBeside(entry.Change.Claim.Wanted.Space))];

    /// <summary>What keeps them from validating the claim of this space on this API, open to these partner companies now; none when nothing does.</summary>
    public ClaimObstacle? ObstacleTo(ApiAssignment wanted, ApiProvenances apis, IReadOnlyList<NamedPartner> partners)
    {
        if (claims.Waiting(apis).Count(entry => entry.Change.Claim.Wanted.Api == wanted.Api) > 1)
        {
            return ClaimObstacle.SeveralTeamsClaim;
        }

        return validator.ObstacleBefore(wanted.Space) ?? KeptForAdministrator(partners);
    }

    /// <summary>
    /// The decision that assigns the API to the space of this claim, the same as when an administrator validates it (<see cref="ApiClaims.Validate"/>).
    /// Refused with <see cref="ApiClaimNotWaitingException"/> when the claim waits no more or its API is not among these without owner, with
    /// <see cref="ClaimNotTheirsToValidateException"/> when something keeps them from it.
    /// </summary>
    public ApiClaimAnswer Validate(ApiClaim claim, ApiProvenances apis, IReadOnlyList<NamedPartner> partners, ApiAssignmentTrace trace)
    {
        if (Answerable(apis).All(entry => entry.Change.Claim.Id != claim.Id))
        {
            throw new ApiClaimNotWaitingException();
        }

        if (ObstacleTo(claim.Wanted, apis, partners) is { } obstacle)
        {
            throw new ClaimNotTheirsToValidateException(obstacle);
        }

        return claims.Validate(claim, apis, new ConfirmedPartners(partners, PartnersRead.None), trace);
    }

    private IEnumerable<ApiClaimEntry> Answerable(ApiProvenances apis) =>
        claims.Waiting(apis).Where(entry => apis.Of(entry.Change.Claim.Wanted.Api)?.Owner.IsCommon() == true);

    /// <summary>Nobody reads the partners of an API without owner but the administrators: whoever may not read their names does not open the API to them again.</summary>
    private static ClaimObstacle? KeptForAdministrator(IReadOnlyList<NamedPartner> partners) =>
        partners.Count > 0 ? ClaimObstacle.ClaimKeptForAdministrator : null;
}
