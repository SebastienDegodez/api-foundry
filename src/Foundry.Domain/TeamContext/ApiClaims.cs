using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The claims of the team spaces on the APIs without owner (A4.4, A4.5, A4.8): what the entries of their journal, in the order they were
/// recorded, and the journals that give the APIs their owners make of them. A claim waits as long as it is the last thing recorded of its
/// space for the API and the API had no owner since: validating it is assigning the API, so nothing else is written that could disagree
/// with the owner, and an assignment given directly or a repository attached closes it as well, even once the API has lost that owner. Archiving
/// the space closes it too, for good (A2.2).
/// </summary>
public sealed class ApiClaims
{
    private readonly RecordedClaims recorded;
    private readonly OwnershipJournals owners;

    private ApiClaims(RecordedClaims recorded, OwnershipJournals owners)
    {
        this.recorded = recorded;
        this.owners = owners;
    }

    /// <summary>The claims that what was recorded of them and these journals give.</summary>
    public static ApiClaims Of(RecordedClaims recorded, OwnershipJournals owners) => new(recorded, owners);

    /// <summary>The same claims, but those on the APIs of these names, which nobody is told of for now (A2.9): they stand again as they did afterwards.</summary>
    public ApiClaims Without(IReadOnlySet<ApiName> names) => new(recorded.Without(names), owners);

    /// <summary>The same claims, which know the spaces archived.</summary>
    public ApiClaims Archiving(ArchivedSpaces archived) => new(recorded, owners.Archiving(archived));

    /// <summary>The claims that wait for an administrator, in the order they were recorded, each as it was made.</summary>
    public IReadOnlyList<ApiClaimEntry> Waiting(ApiProvenances apis) =>
        [.. recorded.Latest().Where(last => last.Change.Step is ApiClaimStep.Claim && !IsClosed(last, apis))];

    /// <summary>The claim of this identifier; refused with <see cref="ApiClaimNotWaitingException"/> when it does not wait for an answer.</summary>
    public ApiClaim WaitingAs(ApiClaimId id, ApiProvenances apis) =>
        Waiting(apis).Select(entry => entry.Change.Claim).FirstOrDefault(claim => claim.Id == id) ?? throw new ApiClaimNotWaitingException();

    /// <summary>
    /// What this space reads of its last claim on this API (A4.9); none once it is withdrawn, nor when the API has lost the owner that closed
    /// it, nor for a refusal the API received an owner since.
    /// </summary>
    public ApiClaimReading? ReadBy(ApiAssignment wanted, ApiProvenances apis) =>
        recorded.Latest().FirstOrDefault(last => last.Change.Claim.Wanted == wanted) is { } mine && StandingOf(mine, apis) is { } standing
            ? new ApiClaimReading(mine.Change.Claim.Id, standing)
            : null;

    /// <summary>
    /// The entry of a new claim; refused with <see cref="ClaimedApiUnknownException"/> for an API not among these, with
    /// <see cref="ApiOwnerUnknownException"/> or <see cref="ClaimedApiOwnedException"/> unless it has no owner, and with
    /// <see cref="ApiClaimAlreadyWaitingException"/> while another one of the space waits.
    /// </summary>
    public ApiClaimEntry Claim(ApiClaim claim, ApiProvenances apis, ApiAssignmentTrace trace)
    {
        RequireWithoutOwner(claim.Wanted.Api, apis);
        if (Waiting(apis).Any(entry => entry.Change.Claim.Wanted == claim.Wanted))
        {
            throw new ApiClaimAlreadyWaitingException();
        }

        return EntryOf(ApiClaimStep.Claim, claim, apis, trace);
    }

    /// <summary>The entry that takes back a claim of one of these spaces; refused as <see cref="WaitingAs"/> when it is of none of them.</summary>
    public ApiClaimEntry Withdraw(ApiClaimId id, IReadOnlyCollection<TeamSpaceId> spaces, ApiProvenances apis, ApiAssignmentTrace trace)
    {
        var claim = WaitingAs(id, apis);
        return spaces.Contains(claim.Wanted.Space) ? EntryOf(ApiClaimStep.Withdrawal, claim, apis, trace) : throw new ApiClaimNotWaitingException();
    }

    /// <summary>The entry that refuses a claim; refused as <see cref="WaitingAs"/>.</summary>
    public ApiClaimEntry Refuse(ApiClaimId id, ApiProvenances apis, ApiAssignmentTrace trace) => EntryOf(ApiClaimStep.Refusal, WaitingAs(id, apis), apis, trace);

    /// <summary>
    /// The decision that assigns the API to the space of this claim, answers it and closes every claim on it. Refused as <see cref="WaitingAs"/>, with
    /// <see cref="ClaimedApiUnknownException"/> when the catalogue holds the API no more, with <see cref="ApiOwnerUnknownException"/> while
    /// nobody can tell its owner, and as <see cref="ApiAssignments.Assign"/> unless the person read every partner it is open to.
    /// </summary>
    public ApiClaimAnswer Validate(ApiClaim claim, ApiProvenances apis, ConfirmedPartners partners, ApiAssignmentTrace trace)
    {
        var wanted = WaitingAs(claim.Id, apis).Wanted;
        RequireWithoutOwner(wanted.Api, apis);
        return new ApiClaimAnswer(claim.Id, owners.Assignments.Assign(wanted, partners.Open, partners.Read, trace));
    }

    private static void RequireWithoutOwner(ApiName api, ApiProvenances apis)
    {
        var held = apis.Of(api) ?? throw new ClaimedApiUnknownException(api);
        if (held.Owner.IsUnknown())
        {
            throw new ApiOwnerUnknownException(held.Api);
        }

        if (!held.Owner.IsCommon())
        {
            throw new ClaimedApiOwnedException(api);
        }
    }

    private ApiClaimStanding? StandingOf(ApiClaimEntry last, ApiProvenances apis) => (last.Change.Step, IsClosed(last, apis)) switch
    {
        (ApiClaimStep.Claim, false) => new ApiClaimStanding(ApiClaimOutcome.Waiting, last.Moment.Trace),
        (ApiClaimStep.Claim, true) => ClosingOf(last, apis),
        (ApiClaimStep.Refusal, false) => new ApiClaimStanding(ApiClaimOutcome.Refused, last.Moment.Trace),
        _ => null,
    };

    /// <summary>
    /// How a claim closed: by the assignment in force that answers it, by the archiving of its space, told while it lasts and as long as nothing
    /// was decided of the API since the claim, which could have closed it before; or by an owner the API has now; none once it has none.
    /// </summary>
    private ApiClaimStanding? ClosingOf(ApiClaimEntry claimed, ApiProvenances apis)
    {
        var (id, (api, space)) = claimed.Change.Claim;
        if (owners.Assignments.LastOf(api) is { } decision && recorded.Validated(id, decision))
        {
            return new ApiClaimStanding(ApiClaimOutcome.Validated, decision.Trace);
        }

        if (owners.Assignments.Archived.Contain(space) && owners.ArchivedSince(space, claimed.Moment.Until) && !IsDecided(claimed, apis))
        {
            return new ApiClaimStanding(ApiClaimOutcome.ClosedByArchiving, claimed.Moment.Trace);
        }

        if (apis.Of(api) is not { Owner.Teams: { Count: > 0 } teams })
        {
            return null;
        }

        return new ApiClaimStanding(teams.Contains(space) ? ApiClaimOutcome.ClosedAsYours : ApiClaimOutcome.ClosedElsewhere, claimed.Moment.Trace);
    }

    /// <summary>Whether the space was archived since this entry, or the API has an owner, or had one since this entry: what was decided of it since, or of a repository it was imported from then or is now.</summary>
    private bool IsClosed(ApiClaimEntry last, ApiProvenances apis)
    {
        var (api, space) = last.Change.Claim.Wanted;
        return owners.ArchivedSince(space, last.Moment.Until) || apis.Of(api)?.Owner.Teams.Count > 0 || IsDecided(last, apis);
    }

    /// <summary>Whether something was decided since this entry of its API, or of a repository it was imported from then or is now.</summary>
    private bool IsDecided(ApiClaimEntry last, ApiProvenances apis)
    {
        var api = last.Change.Claim.Wanted.Api;
        return owners.Decided(api, apis.Of(api)?.Repositories ?? [], last.Moment.Until.Owner);
    }

    private ApiClaimEntry EntryOf(ApiClaimStep step, ApiClaim claim, ApiProvenances apis, ApiAssignmentTrace trace) =>
        new(new ApiClaimChange(step, claim), new ApiClaimMoment(trace, owners.Now(claim.Wanted.Space, apis.Of(claim.Wanted.Api)?.Repositories ?? [])));
}
