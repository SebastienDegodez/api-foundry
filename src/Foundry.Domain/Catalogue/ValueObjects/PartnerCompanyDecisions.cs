using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the partner companies, first-class collection (FR-603): the declarations, the changes and the withdrawals, in
/// the order they were traced. It still names a company withdrawn since, and tells a company declared again from the one that
/// had its slug before, whether that one was withdrawn or closed (<see cref="PartnerCompanies.Closed"/>).
/// </summary>
public sealed class PartnerCompanyDecisions : IEnumerable<PartnerCompanyDecision>
{
    private readonly IReadOnlyList<PartnerCompanyDecision> decisions;

    /// <summary>For each partnership that ended, the one that may follow it under the same slug, the last to end last.</summary>
    private readonly IReadOnlyList<PartnerCompanyId> following;

    private PartnerCompanyDecisions(IReadOnlyList<PartnerCompanyDecision> decisions, IReadOnlyList<PartnerCompanyId> following)
    {
        this.decisions = decisions;
        this.following = following;
    }

    /// <summary>Before the first decision.</summary>
    public static PartnerCompanyDecisions None { get; } = new([], []);

    /// <summary>These decisions, then this one.</summary>
    public PartnerCompanyDecisions Then(PartnerCompanyDecision decision) =>
        new([.. decisions, decision], decision.Change.Withdraws ? Following(decision.Change.Id, decision.By.Id.Value) : following);

    /// <summary>These decisions, the partnership of this slug ended by what no decision tells: this identifies its end.</summary>
    public PartnerCompanyDecisions Closing(PartnerCompanyId company, Guid end) => new(decisions, Following(company, end));

    /// <summary>Whether a decision of this identifier is kept.</summary>
    public bool Keeps(PartnerDeclarationId id) => decisions.Any(decision => decision.By.Id == id);

    /// <summary>The last decision about this company, in this very partnership; none for a company the settings seed.</summary>
    public PartnerCompanyDecision? LastAbout(PartnerCompanyId company) => decisions.LastOrDefault(decision => decision.Change.Id == company);

    /// <summary>The openings this company was imported with, in this very partnership; none when it was declared without a file.</summary>
    public ProposedOpenings ProposedTo(PartnerCompanyId company) =>
        ProposedOpenings.Of(Imports().Where(import => import.Change.Id == company).SelectMany(import => import.Proposed));

    /// <summary>The openings the import of this identifier proposed, each to the company it declared; none for any other decision.</summary>
    public IReadOnlyList<PartnerOpening> ProposedBy(PartnerDeclarationId id) =>
        [.. Imports().Where(import => import.By.Id == id).SelectMany(import => import.Proposed.Select(proposed => new PartnerOpening(proposed.Api, import.Change.Id)))];

    /// <summary>The last withdrawal of a company of this slug; none when none ever left.</summary>
    public PartnerCompanyDecision? LastWithdrawalOf(PartnerCompanyId company) =>
        decisions.LastOrDefault(decision => decision.Change.Withdraws && decision.Change.Id.Value == company.Value);

    /// <summary>The last decision that gave this company its issuer, since when it federates its people; none for the first declaration under its slug.</summary>
    public PartnerCompanyDecision? LastFederationOf(PartnerCompanyId company) =>
        decisions.LastOrDefault(decision => decision.Change.Id == company && decision.Change.Federates && !IsTheFirstDeclaration(decision.Change));

    /// <summary>The company of this slug, in the partnership that begins now: it follows the last one that ended, if any.</summary>
    public PartnerCompanyId Beginning(PartnerCompanyId company) =>
        following.LastOrDefault(next => next.Value == company.Value) ?? new PartnerCompanyId(company.Value);

    /// <summary>The journal as it is read, the most recent decision first.</summary>
    public IReadOnlyList<PartnerCompanyDecision> MostRecentFirst() => [.. decisions.Reverse()];

    public IEnumerator<PartnerCompanyDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<PartnerCompanyImport> Imports() => decisions.OfType<PartnerCompanyImport>();

    private static bool IsTheFirstDeclaration(PartnerCompanyChange change) => change.Declares && change.Id.After is null;

    private PartnerCompanyId[] Following(PartnerCompanyId ended, Guid end) => [.. following, new PartnerCompanyId(ended.Value, end)];
}
