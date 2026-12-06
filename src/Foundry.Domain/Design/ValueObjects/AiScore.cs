using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// The score of one AI call (§11 Audit): how many of the gaps asked got an answer the field's schema accepted, out of
/// the gaps asked. Built by <see cref="ValueGaps"/>.
/// </summary>
public sealed record AiScore(int Accepted, int Asked)
{
    private const int Decimals = 2;

    /// <summary>The score with two decimals, rounded half up: <c>0.64</c> for 16 of 25; <c>0.00</c> when nothing was asked.</summary>
    public string Text() => Ratio().ToString("F2", CultureInfo.InvariantCulture);

    private decimal Ratio() =>
        Asked <= 0 ? decimal.Zero : Math.Round((decimal)Accepted / Asked, Decimals, MidpointRounding.AwayFromZero);
}
