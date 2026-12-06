using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>A number an observed call carries, read only when it is safe to compare (E2.16, §11 Données).</summary>
public sealed class ObservedNumberTests
{
    private static readonly string Longest = "1." + new string('0', ObservedNumber.LongestNumber - 2);

    public static TheoryData<string, decimal?> Numbers() => new()
    {
        { "4.5", 4.5m },
        { "-12.50", -12.50m },
        { "1e3", 1000m },
        { Longest, 1m },
        { Longest + "0", null },
        { "1e28", 10000000000000000000000000000m },
        { "1e29", null },
        { "1e9999999999", null },
        { "\"4.5\"", null },
        { "abc", null },
    };

    [Theory]
    [MemberData(nameof(Numbers))]
    public void ANumberIsReadOnlyWhenItIsSafeToCompare(string json, decimal? expected) =>
        Assert.Equal(expected, ObservedNumber.Of(new ExampleValue(json)));
}
