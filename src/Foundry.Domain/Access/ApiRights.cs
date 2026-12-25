using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The rights given on single APIs of a team space (A2.2): what the decisions of its journal, in the order they were
/// recorded, give each group and each person beside their role. Whether the space owns the API is not told here: a right on an
/// API that left the space gives nothing on the API, its owner being asked too; it still lets the person decide on the proposals the space
/// keeps about it, as its contributors may.
/// </summary>
public sealed class ApiRights
{
    private readonly IReadOnlyList<ApiRightDecision> decisions;

    private ApiRights(TeamSpaceId space, IEnumerable<ApiRightDecision> decisions)
    {
        Space = space;
        this.decisions = [.. decisions];
    }

    /// <summary>The team space they are given in.</summary>
    public TeamSpaceId Space { get; }

    /// <summary>The rights these decisions, in the order they were recorded, give in this team space.</summary>
    public static ApiRights Of(TeamSpaceId space, IEnumerable<ApiRightDecision> decisions) => new(space, decisions);

    /// <summary>The same rights but those on these APIs, as someone who must not be told of them reads them.</summary>
    public ApiRights Except(IReadOnlySet<ApiName> apis) => new(Space, decisions.Where(decision => !apis.Contains(decision.Change.On.Api)));

    /// <summary>The decisions, the most recent first.</summary>
    public IReadOnlyList<ApiRightDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>The decisions in force, by API, then the groups before the persons, each by name.</summary>
    public IReadOnlyList<ApiRightDecision> InForce() =>
        [.. decisions.Select(decision => decision.Change.On).Distinct().Select(LatestOn).OfType<ApiRightDecision>().Where(latest => latest.Change.Right.To is not null)
            .OrderBy(given => given.Change.On.Api.Value, StringComparer.Ordinal).ThenBy(given => given.Change.On.Holder is PersonEmail).ThenBy(given => given.Change.On.Holder.Value, StringComparer.Ordinal)];

    /// <summary>
    /// The decision that gives this right on an API, or withdraws the one given when <paramref name="right"/> is none; no decision when it
    /// changes nothing.
    /// </summary>
    public ApiRightDecision? Decide(HeldApi on, ApiRight? right, RoleTrace trace) =>
        LatestOn(on)?.Change.Right.To is var given && given == right ? null : new ApiRightDecision(new ApiRightChange(on, new ApiRightReplacement(given, right)), trace);

    /// <summary>The decisions that withdraw every right in force on this API, whoever holds it.</summary>
    public IReadOnlyList<ApiRightDecision> WithdrawAllOn(ApiName api, RoleTrace trace) =>
        [.. InForce().Select(given => given.Change.On).Where(on => on.Api == api).Select(on => Decide(on, null, trace)).OfType<ApiRightDecision>()];

    /// <summary>
    /// Why each group and each person has a right on this API: those with a role in the team space, as <paramref name="roles"/> gives
    /// them, then those who were only given the API.
    /// </summary>
    public IReadOnlyList<ExplainedRight> Explain(SpaceRoles roles, ApiName api)
    {
        var held = roles.Given();
        var given = InForce().Where(one => one.Change.On.Api == api).ToList();
        return [.. held.Select(one => one.Holder).Concat(given.Select(one => one.Change.On.Holder)).Distinct()
            .Select(holder => new ExplainedRight(holder, RightOrigin.Of(held.FirstOrDefault(one => one.Holder == holder)?.Role, given.Find(one => one.Change.On.Holder == holder))))];
    }

    private ApiRightDecision? LatestOn(HeldApi on) => decisions.LastOrDefault(decision => decision.Change.On == on);
}
