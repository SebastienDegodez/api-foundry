namespace Foundry.Domain.Design;

/// <summary>
/// Whether a text parses with Java's <c>LocalDate.parse</c> (<c>ISO_LOCAL_DATE</c>) or <c>OffsetDateTime.parse</c>
/// (<c>ISO_OFFSET_DATE_TIME</c>), read by the JDK 21 grammar rather than .NET's, which accepts other forms: ASCII digits
/// only, a four-digit year (a year of more digits needs a sign and a longer text than the callers read), months and
/// days resolved strictly (no 30 February), <c>HH:mm[:ss[.f{0,9}]]</c> with hours 0-23, a case-insensitive <c>T</c> and
/// <c>Z</c>, and an offset read leniently (<c>+HH</c>, <c>+HHmm</c>, <c>+HH:mm</c>, <c>+HHmmss</c>, <c>+HH:mm:ss</c>)
/// within ±18:00. The whole text must be read.
/// </summary>
internal static class IsoDateTimes
{
    private const int MostOffsetSeconds = 18 * 3600;

    /// <summary>Whether the whole text is an ISO local date: <c>2024-02-29</c>.</summary>
    internal static bool IsLocalDate(string text) => Date(text, 0) == text.Length;

    /// <summary>Whether the whole text is an ISO date and time with an offset: <c>2024-02-29T10:15:30+01:00</c>.</summary>
    internal static bool IsOffsetDateTime(string text)
    {
        int position = Date(text, 0);
        position = position < 0 || position >= text.Length || char.ToUpperInvariant(text[position]) != 'T' ? -1 : Time(text, position + 1);
        return position >= 0 && Offset(text, position) == text.Length;
    }

    /// <summary>The position after <c>yyyy-MM-dd</c> at that position, -1 when there is none or it is no date.</summary>
    private static int Date(string text, int at)
    {
        int year = Digits(text, at, 4);
        int month = Literal(text, at + 4, '-') ? Digits(text, at + 5, 2) : -1;
        int day = Literal(text, at + 7, '-') ? Digits(text, at + 8, 2) : -1;
        bool valid = year >= 0 && month is >= 1 and <= 12 && day >= 1 && day <= DaysIn(year, month);
        return valid ? at + 10 : -1;
    }

    private static int DaysIn(int year, int month) =>
        month == 2 ? (year % 4 == 0 && (year % 100 != 0 || year % 400 == 0) ? 29 : 28) : month is 4 or 6 or 9 or 11 ? 30 : 31;

    /// <summary>The position after <c>HH:mm[:ss[.fraction]]</c>, -1 when there is none.</summary>
    private static int Time(string text, int at)
    {
        int hour = Digits(text, at, 2);
        int minute = Literal(text, at + 2, ':') ? Digits(text, at + 3, 2) : -1;
        if (hour is < 0 or > 23 || minute is < 0 or > 59)
        {
            return -1;
        }

        return Seconds(text, at + 5);
    }

    /// <summary>The optional <c>:ss[.fraction]</c>; a <c>:</c> not followed by two digits stops the time there.</summary>
    private static int Seconds(string text, int at)
    {
        int second = Literal(text, at, ':') ? Digits(text, at + 1, 2) : -1;
        if (second < 0)
        {
            return at;
        }

        return second > 59 ? -1 : Fraction(text, at + 3);
    }

    /// <summary>The optional <c>.</c> and zero to nine digits.</summary>
    private static int Fraction(string text, int at)
    {
        if (!Literal(text, at, '.'))
        {
            return at;
        }

        int end = at + 1;
        while (end < text.Length && end - at - 1 < 9 && char.IsAsciiDigit(text[end]))
        {
            end++;
        }

        return end;
    }

    /// <summary>The position after the offset, -1 when there is none or it is out of range.</summary>
    private static int Offset(string text, int at)
    {
        if (at < 0 || at >= text.Length)
        {
            return -1;
        }

        if (char.ToUpperInvariant(text[at]) == 'Z')
        {
            return at + 1;
        }

        return text[at] is '+' or '-' ? SignedOffset(text, at + 1) : -1;
    }

    /// <summary>Hours, then minutes and seconds each optional, with colons when the fourth character is one.</summary>
    private static int SignedOffset(string text, int at)
    {
        bool colon = at + 2 < text.Length && text[at + 2] == ':';
        int hours = Digits(text, at, 2);
        if (hours is < 0 or > 59)
        {
            return -1;
        }

        (int minutes, int afterMinutes) = OffsetPart(text, at + 2, colon);
        (int seconds, int end) = minutes < 0 ? (0, afterMinutes) : OffsetPart(text, afterMinutes, colon);
        int total = (hours * 3600) + (Math.Max(minutes, 0) * 60) + seconds;
        return hours > 23 || total > MostOffsetSeconds ? -1 : end;
    }

    /// <summary>Two digits up to 59, after a colon when colons are read; (-1, at) when absent.</summary>
    private static (int Value, int End) OffsetPart(string text, int at, bool colon)
    {
        int start = colon ? at + 1 : at;
        int value = !colon || Literal(text, at, ':') ? Digits(text, start, 2) : -1;
        return value is >= 0 and <= 59 ? (value, start + 2) : (-1, at);
    }

    private static bool Literal(string text, int at, char literal) => at < text.Length && text[at] == literal;

    /// <summary>The value of that many ASCII digits at that position, -1 when one is missing.</summary>
    private static int Digits(string text, int at, int count) =>
        at + count <= text.Length && Enumerable.Range(at, count).All(index => char.IsAsciiDigit(text[index]))
            ? int.Parse(text.AsSpan(at, count), System.Globalization.CultureInfo.InvariantCulture)
            : -1;
}
