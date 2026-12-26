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

    private ApiAssignments(IEnumerable<ApiAssignmentDecision> decisions)
    {
        this.decisions = new ValueList<ApiAssignmentDecision>(decisions);
    }

    /// <summary>What these decisions assign, in the order they were recorded.</summary>
    public static ApiAssignments Of(IEnumerable<ApiAssignmentDecision> decisions) => new(decisions);

    /// <summary>What is assigned now.</summary>
    public AssignedApis InForce() => new(decisions
        .GroupBy(decision => decision.Change.Subject.Api)
        .Select(about => about.Last().Change)
        .Where(last => last.Step == ApiAssignmentStep.Assignment)
        .ToDictionary(last => last.Subject.Api, last => last.Subject.Space));

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<ApiAssignmentDecision> Journal() => [.. decisions.Reverse()];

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
    /// The decision that assigns this API to this space alone. Refused with <see cref="ApiAlreadyAssignedException"/> when it is
    /// already, and with <see cref="ApiOpenToPartnersException"/> unless the person read every partner it is open to.
    /// </summary>
    public ApiAssignmentDecision Assign(ApiAssignment asked, IReadOnlyList<NamedPartner> partners, PartnersRead read, ApiAssignmentTrace trace)
    {
        if (InForce().SpaceOf(asked.Api) == asked.Space)
        {
            throw new ApiAlreadyAssignedException(asked);
        }

        read.RequireAll(asked.Api, partners);
        return new ApiAssignmentDecision(new ApiAssignmentChange(ApiAssignmentStep.Assignment, asked), trace);
    }

    /// <summary>
    /// The decision that withdraws this API from the space it is assigned to. Refused with <see cref="ApiNotAssignedException"/> when it
    /// is assigned to none, and with <see cref="ApiOpenToPartnersException"/> unless the person read every partner it is open to.
    /// </summary>
    public ApiAssignmentDecision Withdraw(ApiName api, IReadOnlyList<NamedPartner> partners, PartnersRead read, ApiAssignmentTrace trace)
    {
        var withdrawn = Withdrawn(api, trace);
        read.RequireAll(api, partners);
        return withdrawn;
    }

    /// <summary>
    /// The same decision for an API that its assignment alone gives an owner (A4.2): it is refused with
    /// <see cref="PartnersLoseAccessException"/> instead, since the partners do not follow the API to another team but no longer read it.
    /// </summary>
    public ApiAssignmentDecision WithdrawFromItsLastTeam(ApiName api, IReadOnlyList<NamedPartner> partners, PartnersRead read, ApiAssignmentTrace trace)
    {
        var withdrawn = Withdrawn(api, trace);
        read.RequireAllLost(api, partners);
        return withdrawn;
    }

    private ApiAssignmentDecision Withdrawn(ApiName api, ApiAssignmentTrace trace)
    {
        var space = InForce().SpaceOf(api) ?? throw new ApiNotAssignedException(api);
        return new ApiAssignmentDecision(new ApiAssignmentChange(ApiAssignmentStep.Withdrawal, new ApiAssignment(api, space)), trace);
    }
}
