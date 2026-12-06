using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// The text of a declared format: <c>email</c>, <c>uuid</c>, <c>date</c>, <c>date-time</c>, <c>uri</c>, <c>ipv4</c>; dates
/// within 2026, addresses of the ranges reserved for examples (<c>example.com</c>, <c>192.0.2.0/24</c>).
/// </summary>
internal sealed class FormattedValues
{
    private static readonly DateOnly DateWindowStart = new(2026, 1, 1);
    private const int DateWindowDays = 365;

    private readonly PersonNames names;

    internal FormattedValues(PersonNames names)
    {
        this.names = names;
    }

    /// <summary>The text of that format; null for a missing or unknown format.</summary>
    internal string? ValueOf(string? format, string fieldName, IDraws draws) => format switch
    {
        "email" => names.Email(draws),
        "uuid" => Uuid(draws),
        "date" => Date(draws).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        "date-time" => DateTime(draws),
        "uri" => "https://example.com/" + fieldName + "/" + (1000 + draws.Below(9000)).ToString(CultureInfo.InvariantCulture),
        "ipv4" => "192.0.2." + (1 + draws.Below(254)).ToString(CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>A version 4 UUID made of drawn bits.</summary>
    private static string Uuid(IDraws draws)
    {
        var high = (((ulong)draws.AnyLong()) & 0xFFFF_FFFF_FFFF_0FFFUL) | 0x0000_0000_0000_4000UL;
        var low = (((ulong)draws.AnyLong()) & 0x3FFF_FFFF_FFFF_FFFFUL) | 0x8000_0000_0000_0000UL;
        var upper = high.ToString("x16", CultureInfo.InvariantCulture);
        var lower = low.ToString("x16", CultureInfo.InvariantCulture);
        return upper[..8] + "-" + upper[8..12] + "-" + upper[12..] + "-" + lower[..4] + "-" + lower[4..];
    }

    private static DateOnly Date(IDraws draws) => DateWindowStart.AddDays(draws.Below(DateWindowDays));

    /// <summary>A working hour of a day of the window, on a quarter hour, in UTC.</summary>
    private static string DateTime(IDraws draws)
    {
        var day = Date(draws).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return day + "T" + (8 + draws.Below(10)).ToString("D2", CultureInfo.InvariantCulture) + ":"
            + (15 * draws.Below(4)).ToString("D2", CultureInfo.InvariantCulture) + ":00Z";
    }
}
