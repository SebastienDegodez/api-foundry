using Foundry.Domain.SharedKernel;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether an observed value is shaped as personal data (E4.7, §11 Données): raw traffic never reaches the team folder,
/// so such a value never enriches a dictionary. An e-mail address; a card number, 12 to 19 digits, spaces, dots, slashes
/// or dashes between them, that passes the Luhn check (<c>4111.1111.1111.1111</c>); an IBAN that passes its mod-97
/// check; a phone number, international (<c>+33 6 12 34 56 78</c>, <c>0033…</c>), national with a trunk <c>0</c>
/// (<c>06 12 34 56 78</c>, <c>030/1234567</c>) or North American with its separators (<c>(555) 123-4567</c>,
/// <c>555.123.4567</c>). Ten bare digits are not taken for a North American number: about two in three ten-digit codes
/// (an order or an account number) have its shape, so they stay proposable; a bare national number begins with its trunk
/// <c>0</c>. Only Foundry's own fixed expressions read the value (Java's, written with ASCII <c>\d</c> and <c>\s</c>).
/// </summary>
internal static partial class PersonalValues
{
    private const int Modulus = 97;

    internal static bool Holds(string value) => Email().IsMatch(value) || Phone().IsMatch(value) || IsCard(value) || IsIban(value);

    private static bool IsCard(string value) => Card().IsMatch(value) && PassesLuhn(CardSeparator().Replace(value, ""));

    private static bool PassesLuhn(string digits)
    {
        int length = digits.Length;
        return Enumerable.Range(0, length).Sum(position => LuhnDigit(digits[length - 1 - position] - '0', position)) % 10 == 0;
    }

    private static int LuhnDigit(int digit, int position)
    {
        int weighted = digit * (1 + (position % 2));
        return weighted - (9 * (weighted / 10));
    }

    private static bool IsIban(string value)
    {
        if (!Iban().IsMatch(value))
        {
            return false;
        }

        string compact = PlainText.UpperCaseRoot(value.Replace(" ", "", StringComparison.Ordinal));
        return (compact[4..] + compact[..4]).Select(Base36Digit)
            .Aggregate(0, (rest, digit) => ((rest * (digit < 10 ? 10 : 100)) + digit) % Modulus) == 1;
    }

    private static int Base36Digit(char character) => char.IsAsciiDigit(character) ? character - '0' : character - 'A' + 10;

    [GeneratedRegex("^[^@ \\t\\n\\x0B\\f\\r]+@[^@ \\t\\n\\x0B\\f\\r]+\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex("^[0-9](?:[ ./-]?[0-9]){11,18}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Card();

    [GeneratedRegex("[ ./-]", RegexOptions.CultureInvariant)]
    private static partial Regex CardSeparator();

    [GeneratedRegex("^[A-Za-z]{2}[0-9]{2}(?: ?[A-Za-z0-9]){11,30}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Iban();

    [GeneratedRegex("^(?:(?:\\+|00)[1-9](?:[ ./()-]{0,2}[0-9]){6,14}|0[1-9](?:[ ./-]?[0-9]){7,11}|\\([0-9]{3}\\) ?[0-9]{3}[ ./-]?[0-9]{4}|[0-9]{3}[ ./-][0-9]{3}[ ./-][0-9]{4})\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Phone();
}
