using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// How many days a team space keeps the traffic it receives, as its Settings screen proposes it (§11 Données, H3): a
/// whole number of days from 1 to 30, 7 when the team sets none. Anything else is refused with
/// <see cref="RetentionDaysInvalidException"/>, naming the bound it breaks.
/// </summary>
public sealed record RetentionDays(long Days)
{
    private const long MinimumDays = 1;
    private const long MaximumDays = 30;
    private const long StandardDays = 7;
    private const int Longest = 9;

    /// <summary>The number of days kept.</summary>
    public long Days { get; } = Checked(Days);

    /// <summary>The retention of a team space that sets none: 7 days.</summary>
    public static RetentionDays Standard() => new(StandardDays);

    /// <summary>The retention as written or typed (<c>14</c>); a text that is not a whole number of days names the whole range.</summary>
    public static RetentionDays Written(string text)
    {
        var typed = PlainText.Strip(text);
        return typed.Length == 0 || !IsWholeNumber(typed)
            ? throw new RetentionDaysInvalidException(typed, RetentionBound.Range)
            : new RetentionDays(Read(typed));
    }

    /// <summary>The fewest days a team space may keep its traffic.</summary>
    public static long Minimum() => MinimumDays;

    /// <summary>The most days a team space may keep its traffic.</summary>
    public static long Maximum() => MaximumDays;

    /// <summary>As <c>config.yaml</c> writes it: <c>14</c>.</summary>
    public string Text() => Days.ToString(CultureInfo.InvariantCulture);

    private static long Checked(long days) => days switch
    {
        < MinimumDays => throw new RetentionDaysInvalidException(days.ToString(CultureInfo.InvariantCulture), RetentionBound.Minimum),
        > MaximumDays => throw new RetentionDaysInvalidException(days.ToString(CultureInfo.InvariantCulture), RetentionBound.Maximum),
        _ => days,
    };

    /// <summary>Java <c>-?\d+</c> with <c>\d</c> ASCII.</summary>
    private static bool IsWholeNumber(string typed)
    {
        var digits = typed.StartsWith('-') ? typed[1..] : typed;
        return digits.Length > 0 && digits.All(char.IsAsciiDigit);
    }

    private static long Read(string typed) =>
        typed.Replace("-", "", StringComparison.Ordinal).Length > Longest
            ? throw new RetentionDaysInvalidException(typed, typed.StartsWith('-') ? RetentionBound.Minimum : RetentionBound.Maximum)
            : long.Parse(typed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
}
