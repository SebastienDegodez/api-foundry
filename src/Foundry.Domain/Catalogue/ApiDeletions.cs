using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs the administrators of the instance deleted from the catalogue (A2.9): their decisions, in the order they were recorded. The last
/// one about a name tells whether the API is deleted, every version of it, those imported since included: nothing Microcks does ends a
/// deletion, a restoration alone does. A deletion takes nothing else away: the team, the partners and the masks of the API are kept where
/// they are decided.
/// </summary>
public sealed class ApiDeletions
{
    private readonly ValueList<ApiDeletionDecision> decisions;

    private ApiDeletions(IEnumerable<ApiDeletionDecision> decisions)
    {
        this.decisions = new ValueList<ApiDeletionDecision>(decisions);
    }

    /// <summary>What these decisions delete, in the order they were recorded.</summary>
    public static ApiDeletions Of(IEnumerable<ApiDeletionDecision> decisions) => new(decisions);

    /// <summary>The deletion in force of each API deleted, the most recent first.</summary>
    public IReadOnlyList<ApiDeletionDecision> InForce() => [.. decisions.Reverse().DistinctBy(decision => decision.Api()).Where(last => last.Deletes())];

    /// <summary>The names of the APIs deleted now.</summary>
    public IReadOnlySet<ApiName> Names() => InForce().Select(decision => decision.Api()).ToHashSet();

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<ApiDeletionDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>
    /// Whether the last decision about this API found it owned by one of these teams, or by none: a person of these teams may be told of it once
    /// nobody can tell its owner any more (A5.2).
    /// </summary>
    public bool WereAboutOneOf(IReadOnlyCollection<TeamSpaceId> teams, ApiName api) =>
        decisions.LastOrDefault(decision => decision.Api() == api)?.Change.Api.WasOfOneOf(teams) is true;

    /// <summary>
    /// The decision that deletes this API, which this owner has now. Refused with <see cref="ApiAlreadyDeletedException"/> when it is deleted,
    /// and with <see cref="ApiReadByPartnersException"/> unless the person was told of every partner that reads it.
    /// </summary>
    public ApiDeletionDecision Delete(ApiName api, ApiOwner owner, OutsideReaders partners, ApiDeletionTrace trace)
    {
        if (Names().Contains(api))
        {
            throw new ApiAlreadyDeletedException(api);
        }

        return Decided(new ApiDeletionChange(ApiDeletionStep.Deletion, new DecidedApi(api, owner)), partners, trace);
    }

    /// <summary>
    /// The decision that restores this API, which this owner has now, or had when it was deleted if nobody can tell any more. Refused with
    /// <see cref="ApiNotDeletedException"/> when it is not deleted, and with <see cref="ApiReadByPartnersException"/> unless the person was told of every partner that will read it again.
    /// </summary>
    public ApiDeletionDecision Restore(ApiName api, ApiOwner? owner, OutsideReaders partners, ApiDeletionTrace trace)
    {
        if (InForce().FirstOrDefault(decision => decision.Api() == api) is not { } deletion)
        {
            throw new ApiNotDeletedException(api);
        }

        return Decided(new ApiDeletionChange(ApiDeletionStep.Restoration, new DecidedApi(api, owner ?? deletion.Change.Api.Owner)), partners, trace);
    }

    private static ApiDeletionDecision Decided(ApiDeletionChange change, OutsideReaders partners, ApiDeletionTrace trace)
    {
        partners.RequireTold(change);
        return new ApiDeletionDecision(change, trace);
    }
}
