using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>A number an observed call carries, read only when it is safe to compare (E2.16, §11 Données). Port of ObservedNumberTest.java.</summary>
public sealed class ObservedNumberTests
{
    private static readonly string Longest = "1" + new string('0', ObservedNumber.LongestNumber - 1);

    public static TheoryData<string, string?> Numbers() => new()
    {
        { "4.5", "4.5" },
        { Longest, Longest },
        { Longest + "0", null },
        { "1e1000", "1e1000" },
        { "1e-1000", "1e-1000" },
        { "1e1001", null },
        { "1e-1001", null },
        { "1e9999999999", null },
        { "1e2147483648", null },
        { "1e-9999999999", null },
        { "\"4.5\"", null },
    };

    [Theory]
    [MemberData(nameof(Numbers))]
    public void ANumberIsReadOnlyWhenItIsSafeToCompare(string json, string? expected) =>
        Assert.Equal(expected is null ? null : new BigDecimal(expected), ObservedNumber.Of(new ExampleValue(json)));
}
