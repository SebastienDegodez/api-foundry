using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether an observed value would be read as a formula by a spreadsheet that opens a CSV dictionary (E4.7, §11
/// Données): it begins with <c>=</c>, <c>+</c>, <c>-</c> or <c>@</c> and is not a number (<c>-12.5</c> is one).
/// </summary>
internal static partial class FormulaValues
{
    internal static bool Holds(string value) => value.Length > 0 && value[0] is '=' or '+' or '-' or '@' && !Number().IsMatch(value);

    [GeneratedRegex("^[+-]?[0-9]+(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Number();
}
