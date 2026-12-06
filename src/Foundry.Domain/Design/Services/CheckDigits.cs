using System.Globalization;
using System.Numerics;

namespace Foundry.Domain.Design;

/// <summary>
/// Identifiers whose check digits are valid: a French IBAN (mod 97, RIB key included), a SIREN and a SIRET (Luhn key),
/// written as PRD §9 shows them.
/// </summary>
internal static class CheckDigits
{
    private const string Bank = "30006";
    private const string Branch = "00001";
    private const int NinetySeven = 97;

    /// <summary><c>FR76 3000 6000 0112 3456 7890 189</c>: valid RIB key and mod-97 key.</summary>
    internal static string FrenchIban(IDraws draws)
    {
        var account = Digits(draws, 11);
        var ribKey = NinetySeven - (((89L * Parsed(Bank)) + (15L * Parsed(Branch)) + (3L * Parsed(account))) % NinetySeven);
        var bban = Bank + Branch + account + Padded(ribKey);
        // FR00 moved to the end, letters as numbers: F = 15, R = 27.
        var key = 98 - (int)(BigInteger.Parse(bban + "152700", CultureInfo.InvariantCulture) % NinetySeven);
        return Grouped("FR" + Padded(key) + bban, 4);
    }

    /// <summary><c>123 456 782</c>: eight digits and their Luhn key.</summary>
    internal static string Siren(IDraws draws) => Grouped(WithLuhnKey(Digits(draws, 8)), 3);

    /// <summary><c>123 456 782 00002</c>: a SIREN, four digits and the Luhn key of all.</summary>
    internal static string Siret(IDraws draws)
    {
        var siren = WithLuhnKey(Digits(draws, 8));
        return Grouped(siren, 3) + " " + WithLuhnKey(siren + Digits(draws, 4))[9..];
    }

    internal static string WithLuhnKey(string digits) =>
        digits + ((10 - (LuhnSum(digits + "0") % 10)) % 10).ToString(CultureInfo.InvariantCulture);

    internal static int LuhnSum(string digits) =>
        Enumerable.Range(0, digits.Length).Sum(index => Folded(index % 2 == 1 ? (digits[digits.Length - 1 - index] - '0') * 2 : digits[digits.Length - 1 - index] - '0'));

    private static int Folded(int weighted) => weighted > 9 ? weighted - 9 : weighted;

    private static long Parsed(string digits) => long.Parse(digits, CultureInfo.InvariantCulture);

    private static string Padded(long number) => number.ToString("D2", CultureInfo.InvariantCulture);

    private static string Digits(IDraws draws, int count) =>
        string.Concat(Enumerable.Range(0, count).Select(_ => draws.Below(10).ToString(CultureInfo.InvariantCulture)));

    private static string Grouped(string text, int size) =>
        string.Join(' ', Enumerable.Range(0, (text.Length + size - 1) / size).Select(group => text.Substring(group * size, Math.Min(size, text.Length - (group * size)))));
}
