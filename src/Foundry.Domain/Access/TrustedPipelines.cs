using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The pipelines trusted to read the contract of an API (EP-007): the decisions of those who manage the APIs, in the order they were
/// recorded, and the SDK repositories the administrators gave (<see cref="With"/>), trusted from their gift on. The last decision about a
/// repository and an API tells whether it is trusted.
/// </summary>
public sealed class TrustedPipelines
{
    private readonly IReadOnlyList<PipelineDecision> decisions;
    private readonly IReadOnlyList<SdkPipeline> given;

    private TrustedPipelines(IEnumerable<PipelineDecision> decisions, IEnumerable<SdkPipeline> given)
    {
        this.decisions = [.. decisions];
        this.given = [.. given];
    }

    /// <summary>What these decisions trust, in the order they were recorded.</summary>
    public static TrustedPipelines Of(IEnumerable<PipelineDecision> decisions) => new(decisions, []);

    /// <summary>The same, beside the SDK repositories given to Foundry.</summary>
    public TrustedPipelines With(IEnumerable<SdkPipeline> sdks) => new(decisions, sdks);

    /// <summary>What concerns this API alone.</summary>
    public TrustedPipelines About(ApiName api) => Where(access => access.Api == api);

    /// <summary>The same but what concerns these APIs, as someone who must not be told of them reads it.</summary>
    public TrustedPipelines Except(IReadOnlySet<ApiName> apis) => Where(access => !apis.Contains(access.Api));

    /// <summary>Every pipeline trusted now, by API, then by repository.</summary>
    public IReadOnlyList<TrustedPipeline> InForce() =>
    [
        .. Authorised()
            .Concat(given.Where(sdk => LastOn(sdk.Access)?.Change.Grant is null && !Revokes(sdk.Access, sdk.Given?.At)).Select(sdk => new TrustedPipeline(sdk.Access, new PipelineOrigin(sdk.Given, null))))
            .OrderBy(trusted => trusted.Access.Api.Value, StringComparer.Ordinal)
            .ThenBy(trusted => trusted.Access.Repository.Value, StringComparer.Ordinal),
    ];

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<PipelineDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>Whether this repository was given to hold the SDK of this API.</summary>
    public bool HoldsTheSdk(PipelineAccess access) => given.Any(sdk => sdk.Access == access);

    /// <summary>
    /// The decision that trusts this repository with this API; refused with <see cref="PipelineAlreadyAuthorisedException"/> when a decision in
    /// force already does, under this name or, the repository being renamed, under another one. That of an SDK repository is a decision like any other.
    /// </summary>
    public PipelineDecision Authorise(PipelineAccess access, PipelineGrant grant, RoleTrace trace)
    {
        if (Authorised().FirstOrDefault(known => known.Access.Api == access.Api && (known.Access == access || known.Origin.Grant!.Repository == grant.Repository)) is { } holder)
        {
            throw new PipelineAlreadyAuthorisedException(holder.Access.Repository);
        }

        return new PipelineDecision(new PipelineChange(access, grant), trace);
    }

    /// <summary>
    /// The decision that stops trusting this repository with this API; refused with <see cref="PipelineNotAuthorisedException"/> when it is not trusted
    /// with it. It is never dated before the gift of the SDK repository it is about, whatever the clock of who decides, so that it counts.
    /// </summary>
    public PipelineDecision Revoke(PipelineAccess access, RoleTrace trace) =>
        InForce().Any(trusted => trusted.Access == access) ? new(new PipelineChange(access, null), NotBeforeTheGift(access, trace)) : throw new PipelineNotAuthorisedException();

    /// <summary>
    /// Whether the pipeline of an SDK repository, given at <paramref name="givenAt"/>, was revoked, and not authorised again since. A repository given
    /// after the revocation is trusted again; one whose gift has no date, or the date of the revocation, is not.
    /// </summary>
    public bool Revokes(PipelineAccess access, DateTimeOffset? givenAt) =>
        LastOn(access) is { Change.Grant: null } revocation && !(givenAt > revocation.Trace.At);

    /// <summary>
    /// What trusts the repository of this run with this API, by its identifier and whatever its name; none when nothing does, nor for a run no branch
    /// would make safe (<see cref="WorkflowStart.IsOfItsTeam"/>), so that its forge is asked nothing.
    /// </summary>
    public TrustedPipeline? AuthorisedFor(ApiName api, WorkflowRun run) =>
        Authorised().FirstOrDefault(trusted => run.Start.IsOfItsTeam() && trusted.Access.Api == api && trusted.Origin.Grant!.Repository.Value == run.Repository.Id);

    private RoleTrace NotBeforeTheGift(PipelineAccess access, RoleTrace trace)
    {
        var givenAt = given.FirstOrDefault(sdk => sdk.Access == access)?.Given?.At ?? trace.At;
        return trace with { At = new[] { givenAt, trace.At }.Max() };
    }

    private IEnumerable<TrustedPipeline> Authorised() =>
        decisions.Select(decision => decision.Change.Access).Distinct().Select(access => LastOn(access)!)
            .Where(last => last.Change.Grant is not null)
            .Select(last => new TrustedPipeline(last.Change.Access, new PipelineOrigin(last.Trace, last.Change.Grant)));

    private PipelineDecision? LastOn(PipelineAccess access) => decisions.LastOrDefault(decision => decision.Change.Access == access);

    private TrustedPipelines Where(Func<PipelineAccess, bool> kept) =>
        new(decisions.Where(decision => kept(decision.Change.Access)), given.Where(sdk => kept(sdk.Access)));
}
