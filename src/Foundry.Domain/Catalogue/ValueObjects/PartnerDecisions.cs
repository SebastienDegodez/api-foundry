using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the openings of the APIs to partner companies, first-class collection (FR-601, P6.1): its decisions in
/// the order they were traced. An API is internal by default (principle 7): it is open to a company only while the last
/// decision about them opened it.
/// </summary>
public sealed class PartnerDecisions : IEnumerable<PartnerDecision>
{
    private readonly IReadOnlyList<PartnerDecision> decisions;

    private PartnerDecisions(IEnumerable<PartnerDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>Before the first decision: every API is internal.</summary>
    public static PartnerDecisions None { get; } = new([]);

    /// <summary>These decisions, in the order they were traced.</summary>
    public static PartnerDecisions Of(IEnumerable<PartnerDecision> decisions) => new(decisions);

    /// <summary>Whether the API is open to the company: the last decision about them opened it; never before the first one.</summary>
    public bool IsOpen(PartnerOpening opening) => LastAbout(opening)?.Opens ?? false;

    /// <summary>Whether a decision was made about this API and this company, whatever it was.</summary>
    public bool Concern(PartnerOpening opening) => LastAbout(opening) is not null;

    /// <summary>Whether the last decision about this API and this company was this very move.</summary>
    public bool EndWith(PartnerMove move) => LastAbout(move.Opening)?.Move == move;

    /// <summary>The APIs open to this company.</summary>
    public IReadOnlySet<ApiName> OpenTo(PartnerCompanyId company) =>
        decisions.Where(decision => decision.Company == company).Select(decision => decision.Move.Opening).Distinct()
            .Where(IsOpen).Select(opening => opening.Api).ToHashSet();

    /// <summary>The decisions about this API, the most recent first.</summary>
    public IReadOnlyList<PartnerDecision> About(ApiName api) => [.. decisions.Where(decision => decision.Api == api).Reverse()];

    /// <summary>
    /// The decisions about any of these APIs, the most recent first: what the journal of the team that owns them shows
    /// (FR-601, AC-02 of #593).
    /// </summary>
    public IReadOnlyList<PartnerDecision> About(IReadOnlySet<ApiName> apis) => [.. decisions.Where(decision => apis.Contains(decision.Api)).Reverse()];

    /// <summary>
    /// The decision that makes this move, traced by <paramref name="trace"/>; none when it changes nothing, opening an API
    /// already open to the company or closing one that is not: nothing is traced again.
    /// </summary>
    public PartnerDecision? Decide(PartnerMove move, PartnerDecisionTrace trace) =>
        IsOpen(move.Opening) == move.Opens ? null : new PartnerDecision(move, trace);

    /// <summary>The last decision about this API and this company; none before the first one.</summary>
    public PartnerDecision? LastAbout(PartnerOpening opening) => decisions.LastOrDefault(decision => decision.Concerns(opening));

    public IEnumerator<PartnerDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
