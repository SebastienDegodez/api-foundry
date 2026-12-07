using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The values the generators of PRD §9 and the documentation ranges reserve for examples are synthetic, never enriching
/// a dictionary (E4.7).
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
    [InlineData("https://user@api.example.com:8443/x?y#z")]
    [InlineData("a@192.0.2.1")]
    public void HoldsTheReservedValues(string value) => Assert.True(SyntheticValues.Holds(value));
}
