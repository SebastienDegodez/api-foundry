using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary><c>Integer.parseInt(text, radix)</c> of Java: values read from its documentation and implementation.</summary>
public sealed class JavaIntegersTests
{
    [Theory]
    [InlineData("+04A", 16, 74)]
    [InlineData("-04A", 16, -74)]
    [InlineData("ff", 16, 255)]
    [InlineData("FF", 16, 255)]
    [InlineData("١٢٣٤", 16, 0x1234)]
    [InlineData("００４Ａ", 16, 0x4A)]
    [InlineData("００４ａ", 16, 0x4A)]
    [InlineData("٣", 10, 3)]
    [InlineData("+7", 10, 7)]
    [InlineData("-2147483648", 10, int.MinValue)]
    [InlineData("2147483647", 10, int.MaxValue)]
    [InlineData("0000000000000000000012", 10, 12)]
    public void ReadsASignAndUnicodeDigitsLikeJava(string text, int radix, int expected) =>
        Assert.Equal(expected, JavaIntegers.ParseInt(text, radix));

    [Theory]
    [InlineData("", 10)]
    [InlineData("+", 10)]
    [InlineData("-", 16)]
    [InlineData("--1", 10)]
    [InlineData("+-1", 10)]
    [InlineData("1 ", 10)]
    [InlineData(" 1", 10)]
    [InlineData("12G4", 16)]
    [InlineData("a", 10)]
    [InlineData("2147483648", 10)]
    [InlineData("-2147483649", 10)]
    [InlineData("99999999999999999999", 10)]
    public void RefusesWhatJavaRefusesWithANumberFormatException(string text, int radix) =>
        Assert.Throws<FormatException>(() => JavaIntegers.ParseInt(text, radix));
}
