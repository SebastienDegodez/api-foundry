using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a text is an ISO-8601 local date or a date and time with an offset, read by .NET's exact parsing: real calendar
/// days, hours 0-23, optional seconds and up to seven fraction digits, then <c>Z</c> or <c>±HH:mm</c> (colon optional) within ±14:00.
/// </summary>
internal static class IsoDateTimes
{
    private static readonly string[] DateTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mm'Z'", "yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH:mmzzz", "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz",
    ];

    /// <summary>Whether the whole text is an ISO local date: <c>2024-02-29</c>.</summary>
    internal static bool IsLocalDate(string text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    /// <summary>Whether the whole text is an ISO date and time with an offset: <c>2024-02-29T10:15:30+01:00</c>.</summary>
    internal static bool IsOffsetDateTime(string text) =>
        DateTimeOffset.TryParseExact(text, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}
