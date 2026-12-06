using System.Globalization;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// The confidence threshold a review holds its items' scores against (E4.3), and whether the team space writes it
/// validly: an invalid one counts as the default 0.80 and is shown to be fixed; nothing is decided automatically on it.
/// </summary>
public sealed record ReviewThreshold(BigDecimal Value, bool Valid)
{
    /// <summary>The threshold of a team space that names none: 0.80, valid.</summary>
    public static readonly ReviewThreshold Unset = new(ConfidenceThreshold.Unset().Value, true);

    /// <summary>The threshold as the domain's score arithmetic holds it: a valid one lies from 0 to 1 with two decimals, so no digit is lost.</summary>
    public decimal AsDecimal()
    {
        return decimal.Parse(Value.ToPlainString(), CultureInfo.InvariantCulture);
    }
}
