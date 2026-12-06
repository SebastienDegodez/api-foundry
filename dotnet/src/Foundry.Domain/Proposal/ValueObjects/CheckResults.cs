namespace Foundry.Domain.Proposal;

/// <summary>Results of checks of E1.10, in the order they ran.</summary>
public sealed class CheckResults
{
    private static readonly IReadOnlyList<DeliveryCheck> Catalogue = [.. Enum.GetValues<DeliveryCheck>()];

    private readonly IReadOnlyList<CheckResult> results;

    internal CheckResults(IReadOnlyList<CheckResult> results)
    {
        this.results = [.. results];
    }

    internal bool CoverTheCatalogue()
    {
        return results.Select(result => result.Check).SequenceEqual(Catalogue);
    }

    internal CheckResults Failed()
    {
        return new CheckResults(results.Where(result => result.Failed()).ToList());
    }

    internal bool IsEmpty()
    {
        return results.Count == 0;
    }

    internal IReadOnlyList<CheckResult> AsList()
    {
        return results;
    }

    // Stryker disable once all : ToString text, read by no behaviour (Sebastien, 2026-12-06)
    public override string ToString()
    {
        return "[" + string.Join(", ", results) + "]";
    }
}
