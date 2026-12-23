using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the masks of the APIs, first-class collection (FR-602), in the order they were traced: nothing is masked
/// before the first decision, then the last one about a part of an API decides. Two people who decide the same at once are
/// one decision, the first traced: an entry that changes nothing is not one.
/// </summary>
public sealed class PartnerMaskDecisions : IEnumerable<PartnerMaskDecision>
{
    private readonly IReadOnlyList<PartnerMaskDecision> decisions;

    private PartnerMaskDecisions(IEnumerable<PartnerMaskDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>Before the first decision.</summary>
    public static PartnerMaskDecisions None { get; } = new([]);

    /// <summary>These decisions, in the order they were traced, but those that changed nothing.</summary>
    public static PartnerMaskDecisions Of(IEnumerable<PartnerMaskDecision> traced)
    {
        HashSet<(ApiName, MaskedPart)> masked = [];
        return new(traced.Where(decision => Changes(masked, decision)));
    }

    /// <summary>The masks of this API in force, in the order they were put.</summary>
    public PartnerMasks InForce(ApiName api) =>
        PartnerMasks.Of(Of(api).Where(decision => decision.Masks && ReferenceEquals(decision, LastAbout(api, decision.Mask.Part))).Select(decision => decision.Mask));

    /// <summary>The decisions about this API, the most recent first.</summary>
    public IReadOnlyList<PartnerMaskDecision> About(ApiName api) => [.. Of(api).Reverse()];

    /// <summary>The decisions about any of these APIs, the most recent first: what the journal of the team that owns them shows.</summary>
    public IReadOnlyList<PartnerMaskDecision> About(IReadOnlySet<ApiName> apis) => [.. decisions.Where(decision => apis.Contains(decision.Api)).Reverse()];

    /// <summary>
    /// The decision that makes this move, traced by <paramref name="trace"/>; none when it changes nothing: masking what is
    /// masked already, or lifting a mask that is not there. Lifting names the operation as the mask did.
    /// </summary>
    public PartnerMaskDecision? Decide(PartnerMaskMove move, PartnerDecisionTrace trace)
    {
        var (subject, kind) = move;
        var masked = InForce(subject.Api).FirstOrDefault(mask => mask.Part == subject.Mask.Part);
        return (masked, kind) switch
        {
            (null, PartnerMaskKind.Masking) => new(move, trace),
            ({ } mask, PartnerMaskKind.Lifting) => new(new(subject with { Mask = mask }, kind), trace),
            _ => null,
        };
    }

    public IEnumerator<PartnerMaskDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool Changes(HashSet<(ApiName, MaskedPart)> masked, PartnerMaskDecision decision)
    {
        var subject = (decision.Api, decision.Mask.Part);
        return decision.Masks ? masked.Add(subject) : masked.Remove(subject);
    }

    private PartnerMaskDecision? LastAbout(ApiName api, MaskedPart part) => Of(api).LastOrDefault(decision => decision.Mask.Part == part);

    private IEnumerable<PartnerMaskDecision> Of(ApiName api) => decisions.Where(decision => decision.Api == api);
}
