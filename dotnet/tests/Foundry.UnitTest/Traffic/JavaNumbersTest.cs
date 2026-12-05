using System.Globalization;
using Foundry.Infrastructure.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The numbers of an OTLP attribute written and read as JDK 21 did, so that an attribute holds the text it held in Java.
/// No Java test: the expected texts were printed by JDK 21 (<c>Double.toString</c>, <c>Double.parseDouble</c>,
/// <c>Long.parseLong</c>), and 40 000 random doubles matched when this class was written.
/// </summary>
public sealed class JavaNumbersTest
{
    [Theory]
    [InlineData(0.5, "0.5")]
    [InlineData(200d, "200.0")]
    [InlineData(1e7, "1.0E7")]
    [InlineData(9999999d, "9999999.0")]
    [InlineData(0.00099, "9.9E-4")]
    [InlineData(1e-3, "0.001")]
    [InlineData(2e23, "2.0E23")]
    [InlineData(double.Epsilon, "4.9E-324")]
    [InlineData(-0d, "-0.0")]
    [InlineData(double.NegativeInfinity, "-Infinity")]
    [InlineData(double.NaN, "NaN")]
    public void Writes_a_double_as_java_does(double value, string text) => Assert.Equal(text, JavaNumbers.Text(value));

    [Theory]
    [InlineData("-NaN", "NaN")]
    [InlineData("nan", null)]
    [InlineData("\t2\n", "2.0")]
    [InlineData("1.5F", "1.5")]
    [InlineData("1.e5", "100000.0")]
    [InlineData(".", null)]
    [InlineData("0x1.8p1", "3.0")]
    [InlineData("0x1.0000000000001p-1075", "4.9E-324")]
    [InlineData("0x1.fffffffffffff8p1023", "Infinity")]
    [InlineData("0x1", null)]
    [InlineData("1e-400", "0.0")]
    [InlineData("١", null)]
    public void Reads_a_double_as_java_does(string text, string? read) =>
        Assert.Equal(read, JavaNumbers.ParseDouble(text) is { } value ? JavaNumbers.Text(value) : null);

    [Theory]
    [InlineData("+5", "5")]
    [InlineData("-9223372036854775808", "-9223372036854775808")]
    [InlineData("9223372036854775808", null)]
    [InlineData(" 1", null)]
    [InlineData("١٢", "12")]
    [InlineData("²", null)]
    public void Reads_a_long_as_java_does(string text, string? read) =>
        Assert.Equal(read, JavaNumbers.ParseLong(text)?.ToString(CultureInfo.InvariantCulture));
}
