using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The text and the arithmetic of <see cref="BigDecimal"/> against what Java's <c>BigDecimal</c> gives (values read from the
/// JDK documentation of <c>toString</c>, <c>toPlainString</c>, <c>setScale</c>, <c>stripTrailingZeros</c>, <c>movePointLeft</c>).
/// </summary>
public sealed class BigDecimalTests
{
    [Theory]
    [InlineData("1e3", "1E+3", "1000")]
    [InlineData("0.000001", "0.000001", "0.000001")]
    [InlineData("0.0000001", "1E-7", "0.0000001")]
    [InlineData("-0.0", "0.0", "0.0")]
    [InlineData("100", "100", "100")]
    [InlineData("-12.50", "-12.50", "-12.50")]
    [InlineData("12.345e-2", "0.12345", "0.12345")]
    public void WritesItselfAsJavaDoes(string written, string text, string plain)
    {
        Assert.Equal(text, new BigDecimal(written).ToString());
        Assert.Equal(plain, new BigDecimal(written).ToPlainString());
    }

    [Fact]
    public void ComparesByValueButEqualsByScale()
    {
        Assert.Equal(0, new BigDecimal("4.50").CompareTo(new BigDecimal("4.5")));
        Assert.NotEqual(new BigDecimal("4.50"), new BigDecimal("4.5"));
        Assert.Equal(new BigDecimal("4.5"), new BigDecimal("4.5"));
    }

    [Fact]
    public void StripsTrailingZerosToAScaleThatMayBeNegative()
    {
        Assert.Equal("1.5", new BigDecimal("1.50").StripTrailingZeros().ToString());
        Assert.Equal("1E+2", new BigDecimal("100").StripTrailingZeros().ToString());
        Assert.Equal(-2, new BigDecimal("100").StripTrailingZeros().Scale);
        Assert.Equal("0", new BigDecimal("0.000").StripTrailingZeros().ToString());
    }

    [Theory]
    [InlineData("2.5", RoundingMode.HalfEven, "2")]
    [InlineData("2.5", RoundingMode.HalfUp, "3")]
    [InlineData("2.5", RoundingMode.HalfDown, "2")]
    [InlineData("-2.5", RoundingMode.HalfUp, "-3")]
    [InlineData("-2.5", RoundingMode.Ceiling, "-2")]
    [InlineData("-2.5", RoundingMode.Floor, "-3")]
    [InlineData("2.1", RoundingMode.Up, "3")]
    [InlineData("2.9", RoundingMode.Down, "2")]
    public void RoundsAsTheModeSays(string value, RoundingMode mode, string expected) =>
        Assert.Equal(expected, new BigDecimal(value).SetScale(0, mode).ToPlainString());

    [Fact]
    public void RefusesToLoseDigitsWhenNoRoundingIsAllowed()
    {
        Assert.Throws<ArithmeticException>(() => new BigDecimal("2.5").SetScale(0));
        Assert.Equal("2.50", new BigDecimal("2.5").SetScale(2).ToPlainString());
    }

    [Fact]
    public void DividesToTheScaleAsked()
    {
        Assert.Equal("0.67", BigDecimal.ValueOf(2).Divide(BigDecimal.ValueOf(3), 2, RoundingMode.HalfUp).ToPlainString());
        Assert.Equal("3", BigDecimal.One.Divide(new BigDecimal("0.3"), 0, RoundingMode.Down).ToPlainString());
        Assert.Equal("4", BigDecimal.One.Divide(new BigDecimal("0.3"), 0, RoundingMode.Ceiling).ToPlainString());
    }

    [Fact]
    public void AddsAtTheLargerScaleAndMovesThePointLeftWithoutNegativeScale()
    {
        Assert.Equal("1.25", new BigDecimal("1.2").Add(new BigDecimal("0.05")).ToPlainString());
        Assert.Equal("0.0012345", new BigDecimal("12345").MovePointLeft(7).ToPlainString());
        Assert.Equal("10", new BigDecimal("1e3").MovePointLeft(2).ToPlainString());
        Assert.Equal("-2", new BigDecimal("-2.9").ToBigInteger().ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("1e")]
    [InlineData("1.2.3")]
    [InlineData("1e99999999999")]
    [InlineData("--1")]
    public void RefusesWhatIsNoNumber(string text) => Assert.Throws<FormatException>(() => new BigDecimal(text));

    [Theory]
    [InlineData("1e0000000005", "1E+5")]
    [InlineData("1e00000000005", "1E+5")]
    [InlineData("1e+5", "1E+5")]
    [InlineData("\u0661\u0662", "12")]
    [InlineData("\uFF11\uFF12.\uFF15", "12.5")]
    [InlineData("1e\u0663", "1E+3")]
    [InlineData("1.5E-\u0662", "0.015")]
    public void ReadsUnicodeDecimalDigitsAndLongExponentsLikeJava(string written, string text) =>
        Assert.Equal(text, new BigDecimal(written).ToString());

    [Theory]
    [InlineData("1e2147483648", int.MinValue)]
    [InlineData("1e-2147483647", int.MaxValue)]
    [InlineData("1.5e2147483647", -2147483646)]
    [InlineData("1e9999999999", null)]
    [InlineData("1e-9999999999", null)]
    [InlineData("1e2147483649", null)]
    [InlineData("1.5e-2147483647", null)]
    [InlineData("1e12345678901", null)]
    [InlineData("1e+-5", null)]
    [InlineData("1e", null)]
    [InlineData("1e+", null)]
    public void TheScaleMustFitAnIntAsInJava(string written, int? scale)
    {
        if (scale is null)
        {
            Assert.Throws<FormatException>(() => new BigDecimal(written));
            return;
        }

        Assert.Equal(scale, new BigDecimal(written).Scale);
    }
}
