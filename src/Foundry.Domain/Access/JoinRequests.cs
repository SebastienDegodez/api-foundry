using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The requests to join the team spaces of the instance (A2.10, A2.11): what the entries of their journal, in the order they were recorded,
/// and the roles in force make of them. A request waits as long as it is the last thing recorded of a person for a space and nobody gave
/// them a role there since: accepting it is giving that role, so nothing else is written that could disagree with the roles, and a role
/// given directly closes it as well, even once it is withdrawn.
/// </summary>
public sealed class JoinRequests
{
    /// <summary>How many requests a person makes in a day at most, those withdrawn or refused included.</summary>
    public const int MostInADay = 10;

    /// <summary>The role proposed to who accepts a request (A2.11).</summary>
    public const SpaceRole ProposedRole = SpaceRole.Contributor;

    private readonly IReadOnlyList<JoinEntry> entries;
    private readonly InstanceRoles roles;

    private JoinRequests(IEnumerable<JoinEntry> entries, InstanceRoles roles)
    {
        this.entries = [.. entries];
        this.roles = roles;
    }

    /// <summary>The requests these entries, in the order they were recorded, and these roles give.</summary>
    public static JoinRequests Of(IEnumerable<JoinEntry> entries, InstanceRoles roles) => new(entries, roles);

    /// <summary>The requests that wait for an answer, the oldest first, each as it was asked.</summary>
    public IReadOnlyList<JoinEntry> Waiting() => [.. Latest(entries).Where(entry => entry.Standing is JoinStanding.Waiting).OrderBy(entry => entry.Moment.Trace.At)];

    /// <summary>The last request of this person for each team space: the one that waits or the one refused.</summary>
    public IReadOnlyList<JoinEntry> ReadBy(PersonEmail person) =>
        [.. Latest(entries.Where(entry => entry.Change.Request.Wish.Person == person)).Where(entry => entry.Standing is not null)];

    /// <summary>Whether nobody administers this team space: no group and no person has that role there. Who is in a group is not known.</summary>
    public bool HasNoAdministrator(TeamSpaceId space) => roles.In(space).Given().All(held => held.Role != SpaceRole.Administrator);

    /// <summary>The request of this identifier; refused with <see cref="JoinRequestNotWaitingException"/> when it does not wait for an answer.</summary>
    public JoinRequest WaitingAs(JoinRequestId id) =>
        Waiting().Select(entry => entry.Change.Request).FirstOrDefault(request => request.Id == id) ?? throw new JoinRequestNotWaitingException();

    /// <summary>
    /// The entry of a new request; refused with <see cref="AlreadyInTeamSpaceException"/> to who has a role there, with
    /// <see cref="JoinRequestAlreadyWaitingException"/> while another one waits, and with <see cref="TooManyJoinRequestsException"/> past
    /// <see cref="MostInADay"/>.
    /// </summary>
    public JoinEntry Ask(JoinRequest request, RoleTrace trace)
    {
        RequireOutside(request.Wish);
        RequireNoneWaiting(request.Wish);
        RequireFewSince(request.Wish.Person, trace.At.AddDays(-1));
        return EntryOf(JoinStep.Asking, request, trace);
    }

    /// <summary>The entry that takes back a request of this person; refused as <see cref="WaitingAs"/> when it is not theirs.</summary>
    public JoinEntry Withdraw(JoinRequestId id, PersonEmail person, RoleTrace trace)
    {
        var request = WaitingAs(id);
        return request.Wish.Person == person ? EntryOf(JoinStep.Withdrawal, request, trace) : throw new JoinRequestNotWaitingException();
    }

    /// <summary>The entry that refuses a request; refused as <see cref="WaitingAs"/>.</summary>
    public JoinEntry Refuse(JoinRequestId id, RoleTrace trace) => EntryOf(JoinStep.Refusal, WaitingAs(id), trace);

    /// <summary>The decision that gives this role to who made the request, and closes it; refused as <see cref="WaitingAs"/>.</summary>
    public JoinAcceptance Accept(JoinRequestId id, SpaceRole role, RoleTrace trace)
    {
        var (space, person) = WaitingAs(id).Wish;
        return new JoinAcceptance(space, roles.In(space).Decide(person, role, trace) ?? throw new JoinRequestNotWaitingException());
    }

    private void RequireOutside(JoinWish wish)
    {
        if (roles.In(wish.Space).StrongestOf([wish.Person]) is not null)
        {
            throw new AlreadyInTeamSpaceException(wish.Space);
        }
    }

    private void RequireNoneWaiting(JoinWish wish)
    {
        if (Waiting().Any(entry => entry.Change.Request.Wish == wish))
        {
            throw new JoinRequestAlreadyWaitingException();
        }
    }

    private void RequireFewSince(PersonEmail person, DateTimeOffset since)
    {
        if (entries.Count(entry => entry.Change.Step is JoinStep.Asking && entry.Change.Request.Wish.Person == person && entry.Moment.Trace.At > since) >= MostInADay)
        {
            throw new TooManyJoinRequestsException();
        }
    }

    private JoinEntry EntryOf(JoinStep step, JoinRequest request, RoleTrace trace) => new(new JoinChange(step, request), new JoinMoment(trace, GivenTo(request.Wish)));

    /// <summary>The last of these entries about each wish; none for a person given a role there since.</summary>
    private IEnumerable<JoinEntry> Latest(IEnumerable<JoinEntry> among) =>
        among.GroupBy(entry => entry.Change.Request.Wish).Select(wished => wished.Last()).Where(last => GivenTo(last.Change.Request.Wish) == last.Moment.Until);

    private RolesGiven GivenTo(JoinWish wish) => roles.In(wish.Space).GivenTo(wish.Person);
}
