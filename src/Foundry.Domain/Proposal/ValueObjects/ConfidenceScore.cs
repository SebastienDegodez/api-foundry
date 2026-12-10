using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The confidence score of a review item (E4.3, E4.6, PRD §9, H2): the mean weight of the origins of its values and
/// the share of each kind of origin, in the order of <see cref="OriginKind"/>. One contract value, three generated
/// values and one AI value score (1.00 + 3 × 0.60 + 0.40) / 5 = 0.64. An item that traces no value has no score. The
/// same values always give the same score: no draw, decimal arithmetic only.
/// </summary>
public sealed record ConfidenceScore(ValueList<OriginShare> Shares)
{
    public static AlgorithmReference Weights => new("confidence.origins", 1);

    private const int Decimals = 2;
    private const int Exact = 12;

    public static ConfidenceScore Of(ItemValues traced)
    {
        return new ConfidenceScore(Enum.GetValues<OriginKind>().Select(kind => Share(kind, traced))
            .Where(share => share.Values > 0).ToValueList());
    }

    /// <summary>The text of a decimal, scale kept, without exponent (<c>0.80</c>).</summary>
    internal static string Plain(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static OriginShare Share(OriginKind kind, ItemValues traced)
    {
        return new OriginShare(kind, traced.Values.Count(value => OriginKinds.Of(value.Origin()) == kind));
    }

    public decimal? Score()
    {
        return TotalValues() > 0
            ? decimal.Round(Weighed() / TotalValues(), Decimals, MidpointRounding.ToZero) + 0.00m
            : null;
    }

    /// <summary>The kinds of origin of the values, each once, in the order of <see cref="OriginKind"/>.</summary>
    internal ValueList<OriginKind> Kinds()
    {
        return Shares.Select(share => share.Kind).ToValueList();
    }

    public bool NeedsAPerson()
    {
        return Shares.Any(share => share.Kind.NeedsAPerson());
    }

    public IReadOnlyList<decimal> Contributions()
    {
        List<decimal> exact = [.. Shares.Select(Hundredths)];
        int missing = (int)((Score() ?? 0m) * 100m) - exact.Sum(hundredths => (int)hundredths);
        HashSet<int> raised = Enumerable.Range(0, exact.Count)
            .OrderByDescending(index => Remainder(exact[index])).ThenBy(index => index)
            .Take(Math.Max(missing, 0)).ToHashSet();
        return [.. Enumerable.Range(0, exact.Count)
            .Select(index => new decimal((int)exact[index] + (raised.Contains(index) ? 1 : 0), 0, 0, false, Decimals))];
    }

    public decimal Contribution(OriginShare share)
    {
        return Contributions()[Shares.ToList().IndexOf(share)];
    }

    public bool IsBelow(decimal threshold)
    {
        return TotalValues() > 0 && Weighed() < threshold * TotalValues();
    }

    private decimal Hundredths(OriginShare share)
    {
        return decimal.Round(share.Weighed() * 100m / TotalValues(), Exact, MidpointRounding.ToZero);
    }

    private static decimal Remainder(decimal hundredths)
    {
        return hundredths - decimal.Truncate(hundredths);
    }

    private int TotalValues()
    {
        return Shares.Sum(share => share.Values);
    }

    private decimal Weighed()
    {
        return Shares.Select(share => share.Weighed()).Aggregate(0m, (sum, weighed) => sum + weighed);
    }
}
