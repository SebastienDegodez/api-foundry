using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The values the generators of PRD §9 and the documentation ranges reserve for examples are synthetic, never enriching
/// a dictionary (E4.7). Port of SyntheticValuesTest.java.
/// </summary>
public sealed class SyntheticValuesTests
{
    [Theory]
    [InlineData("lea.durand@example.com")]
    [InlineData("LEA@EXAMPLE.ORG")]
    [InlineData("a@shop.example.net")]
    [InlineData("a@b.example")]
    [InlineData("a@host.test")]
    [InlineData("a@x.invalid")]
    [InlineData("a@app.localhost")]
    [InlineData("https://example.com/orders/C-1042")]
    [InlineData("http://example.org")]
    [InlineData("https://user@api.example.com:8443/x?y#z")]
    [InlineData("ftp://files.test/a")]
    [InlineData("192.0.2.10")]
    [InlineData("198.51.100.7")]
    [InlineData("203.0.113.255")]
    [InlineData("http://192.0.2.10/orders")]
    [InlineData("a@192.0.2.1")]
    public void HoldsTheReservedValues(string value) => Assert.True(SyntheticValues.Holds(value));

    [Theory]
    [InlineData("claire.martin@payments.fr")]
    [InlineData("a@example.com.evil.fr")]
    [InlineData("a@myexample.com")]
    [InlineData("https://payments.fr/orders")]
    [InlineData("https://example.com.payments.fr/")]
    [InlineData("192.0.3.10")]
    [InlineData("10.0.0.1")]
    [InlineData("SHIPPED")]
    [InlineData("example.com")]
    [InlineData("a b@example.com")]
    [InlineData("https://example.company/x")]
    [InlineData("1192.0.2.10")]
    public void DoesNotHoldOtherValues(string value) => Assert.False(SyntheticValues.Holds(value));
}
