namespace Foundry.Domain.Proposal;

/// <summary>
/// The report of the checks of E1.10 on one <see cref="DeliveryCandidate"/>: one result per check, in catalogue
/// order. Only a candidate makes one (<see cref="DeliveryCandidatereport"/>), always with the domain's own checks,
/// and an approval accepts only the report of the candidate it freezes (P-I5).
/// </summary>
public sealed class CheckReport
{
    private readonly DeliveryCandidate candidate;
    private readonly CheckResults results;

    internal CheckReport(DeliveryCandidate candidate, CheckResults results)
    {
        if (!results.CoverTheCatalogue())
        {
            throw new ArgumentException("A check report names every check once, in catalogue order: " + results);
        }

        this.candidate = candidate;
        this.results = results;
    }

    public IReadOnlyList<CheckResult> Results()
    {
        return results.AsList();
    }

    public IReadOnlyList<CheckResult> Failed()
    {
        return results.Failed().AsList();
    }

    public CheckReport ReadingItsContract()
    {
        IReadOnlyList<CheckFinding> found = candidate.Contract is { } contract ? ContentChecks.SecretsIn(contract) : [];
        return new CheckReport(candidate, new CheckResults(results.AsList()
            .Select(result => result.Check == DeliveryCheck.NoSecret ? result.Adding(found) : result).ToList()));
    }

    public bool Deliverable()
    {
        return results.Failed().IsEmpty();
    }

    internal void RequireDeliverable(DeliveryCandidate verified)
    {
        if (!ReferenceEquals(candidate, verified))
        {
            throw new ArgumentException("A check report answers for the candidate it was made from");
        }

        if (!Deliverable())
        {
            throw new DeliveryBlockedException(results.Failed());
        }
    }

    public override string ToString()
    {
        return results.ToString();
    }
}
