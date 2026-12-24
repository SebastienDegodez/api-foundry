using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the partner companies, first-class collection (FR-603): the declarations, the changes and the withdrawals, in
/// the order they were traced. It still names a company withdrawn since, and tells a company declared again from the one that
/// had its slug before.
/// </summary>
public sealed class PartnerCompanyDecisions : IEnumerable<PartnerCompanyDecision>
{
    private readonly IReadOnlyList<PartnerCompanyDecision> decisions;

    private PartnerCompanyDecisions(IReadOnlyList<PartnerCompanyDecision> decisions)
    {
        this.decisions = decisions;
    }

    /// <summary>Before the first decision.</summary>
    public static PartnerCompanyDecisions None { get; } = new([]);

    /// <summary>These decisions, then this one.</summary>
    public PartnerCompanyDecisions Then(PartnerCompanyDecision decision) => new([.. decisions, decision]);

    /// <summary>The last decision about this company, in this very partnership; none for a company the settings seed.</summary>
    public PartnerCompanyDecision? LastAbout(PartnerCompanyId company) => decisions.LastOrDefault(decision => decision.Change.Id == company);

    /// <summary>The last withdrawal of a company of this slug; none when none ever left.</summary>
    public PartnerCompanyDecision? LastWithdrawalOf(PartnerCompanyId company) =>
        decisions.LastOrDefault(decision => decision.Change.Withdraws && decision.Change.Id.Value == company.Value);

    /// <summary>The company of this slug, in the partnership that begins now: it follows the last withdrawal, if any.</summary>
    public PartnerCompanyId Beginning(PartnerCompanyId company) => new(company.Value, LastWithdrawalOf(company)?.By.Id.Value);

    /// <summary>The journal as it is read, the most recent decision first.</summary>
    public IReadOnlyList<PartnerCompanyDecision> MostRecentFirst() => [.. decisions.Reverse()];

    public IEnumerator<PartnerCompanyDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
