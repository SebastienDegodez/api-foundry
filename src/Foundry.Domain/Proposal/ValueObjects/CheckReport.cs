namespace Foundry.Domain.Proposal;

/// <summary>
/// The report of the checks of E1.10 on one <see cref="DeliveryCandidate"/>: one result per check, in catalogue
/// order. Only a candidate makes one (<see cref="DeliveryCandidate.Report"/>), always with the domain's own checks,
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
            // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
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
            // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
            throw new ArgumentException("A check report answers for the candidate it was made from");
        }

        if (!Deliverable())
        {
            throw new DeliveryBlockedException(results.Failed());
        }
    }

    // Stryker disable once Block : ToString text, read by no behaviour (Sebastien, 2026-12-06)
    public override string ToString()
    {
        return results.ToString();
    }
}
