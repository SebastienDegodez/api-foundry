using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The assignments of the APIs of the instance to its team spaces (A4.1): the decisions of its administrators, in the order they were
/// recorded. The last one about an API tells the one space it is assigned to, whatever its repositories say; withdrawn, its
/// repositories tell its owner again.
/// </summary>
public sealed class ApiAssignments
{
    private readonly ValueList<ApiAssignmentDecision> decisions;

    private ApiAssignments(IEnumerable<ApiAssignmentDecision> decisions, ArchivedSpaces archived)
    {
        this.decisions = new ValueList<ApiAssignmentDecision>(decisions);
        Archived = archived;
    }

    /// <summary>What these decisions assign, in the order they were recorded.</summary>
    public static ApiAssignments Of(IEnumerable<ApiAssignmentDecision> decisions) => new(decisions, ArchivedSpaces.None);

    /// <summary>The same assignments, those to a space archived giving the API no owner until it is restored (A2.2).</summary>
    public ApiAssignments Archiving(ArchivedSpaces archived) => new(decisions, archived);

    /// <summary>The spaces archived.</summary>
    internal ArchivedSpaces Archived { get; }

    /// <summary>What is assigned now.</summary>
    public AssignedApis InForce() => new(decisions
        .GroupBy(decision => decision.Change.Subject.Api)
        .Select(about => about.Last().Change)
        .Where(last => last.Step == ApiAssignmentStep.Assignment)
        .ToDictionary(last => last.Subject.Api, last => last.Subject.Space), Archived);

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<ApiAssignmentDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>How many decisions there are.</summary>
    internal int Count => decisions.Count;

    /// <summary>The last decision about this API; none when it was never assigned.</summary>
    internal ApiAssignmentDecision? LastOf(ApiName api) => decisions.LastOrDefault(decision => decision.Change.Subject.Api == api);

    /// <summary>Whether something was decided of this API after the first <paramref name="since"/> decisions.</summary>
    internal bool Decided(ApiName api, int since) => decisions.Skip(since).Any(decision => decision.Change.Subject.Api == api);

    /// <summary>The team spaces an API is or was assigned to: names of the company, even once withdrawn (FR-607).</summary>
    public IReadOnlyList<TeamSpaceId> SpacesEverAssigned() => [.. decisions.Select(decision => decision.Change.Subject.Space).Distinct()];

    /// <summary>
    /// The names, among these private APIs the catalogue holds no more, that a person of these teams must not be told of: every one but
    /// those assigned to one of their teams, since nothing but its assignment still tells the team of such an API.
    /// </summary>
    public IReadOnlySet<ApiName> Withheld(IReadOnlySet<ApiName> gone, IReadOnlyCollection<TeamSpaceId> teams)
    {
        var assigned = InForce();
        return gone.Where(api => assigned.SpaceOf(api) is not { } space || !teams.Contains(space)).ToHashSet();
    }

    /// <summary>
    /// The decision that assigns this API to this space alone. Refused with <see cref="SpaceArchivedException"/> when it is archived, with <see cref="ApiAlreadyAssignedException"/> when it is
    /// already, and with <see cref="ApiOpenToPartnersException"/> unless the person read every partner it is open to.
    /// </summary>
    public ApiAssignmentDecision Assign(ApiAssignment asked, IReadOnlyList<NamedPartner> partners, PartnersRead read, ApiAssignmentTrace trace)
    {
        Archived.RequireOpen(asked.Space);
        if (InForce().SpaceOf(asked.Api) == asked.Space)
        {
            throw new ApiAlreadyAssignedException(asked);
        }

        read.RequireAll(asked.Api, partners);
        return new ApiAssignmentDecision(new ApiAssignmentChange(ApiAssignmentStep.Assignment, asked), trace);
    }

    /// <summary>
    /// The decision that withdraws this API from the space it is assigned to. Refused with <see cref="ApiNotAssignedException"/> when it
    /// is assigned to none, with <see cref="SpaceArchivedException"/> when that space is archived, and as <see cref="PartnersOnceWithdrawn.RequireRead"/> says unless the person read what becomes of every
    /// partner it is open to.
    /// </summary>
    public ApiAssignmentDecision Withdraw(ApiName api, PartnersOnceWithdrawn partners, PartnersRead read, ApiAssignmentTrace trace)
    {
        var space = InForce().SpaceOf(api) ?? throw new ApiNotAssignedException(api);
        Archived.RequireOpen(space);
        partners.RequireRead(api, read);
        return new ApiAssignmentDecision(new ApiAssignmentChange(ApiAssignmentStep.Withdrawal, new ApiAssignment(api, space)), trace);
    }
}
