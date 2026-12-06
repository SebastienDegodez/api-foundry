namespace Foundry.Domain.Design;

/// <summary>
/// A number an observed call carries, read as a <see cref="decimal"/> only when it is safe to (E2.16, §11 Données): at
/// most <see cref="LongestNumber"/> characters, within the range a <see cref="decimal"/> holds (<c>1e9999999999</c> is
/// not), so that no comparison works on a sender's billion-digit number. Any other is no number Foundry compares, hence
/// outside any bound or enumeration.
/// </summary>
internal static class ObservedNumber
{
    internal const int LongestNumber = 64;

    /// <summary>The number the value holds; null when it is no number or no safe one.</summary>
    internal static decimal? Of(ExampleValue value) => value.Json.Length > LongestNumber ? null : value.Number();
}
