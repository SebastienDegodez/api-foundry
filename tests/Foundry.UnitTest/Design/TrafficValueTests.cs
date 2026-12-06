using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// A value observed in traffic is bounded and never a secret, a masked or a synthetic value (E4.7, §11 Données). Port
/// of TrafficValueTest.java.
/// </summary>
public sealed class TrafficValueTests
{
    [Fact]
    public void NamesAValueOfADottedFieldWithinBounds()
    {
        Assert.Equal(new TrafficValue("order.status", "SHIPPED"), TrafficValue.Named("order.status", "SHIPPED"));
        Assert.Equal("status", new TrafficValue("order.status", "SHIPPED").Name());
        Assert.Equal("status", new TrafficValue("status", "SHIPPED").Name());
        Assert.NotNull(TrafficValue.Named(new string('a', 128), new string('v', 128)));
    }

    [Theory]
    [InlineData("a.b;c", "v")]
    [InlineData("a..b", "v")]
    [InlineData(".a", "v")]
    [InlineData("order.status", "")]
    public void NamesNothingOutOfShape(string field, string value) => Assert.Null(TrafficValue.Named(field, value));

    [Fact]
    public void NamesNothingOutOfBoundsOrNull()
    {
        Assert.Null(TrafficValue.Named(new string('a', 129), "v"));
        Assert.Null(TrafficValue.Named("a", new string('v', 129)));
        Assert.Null(TrafficValue.Named(null, "v"));
        Assert.Null(TrafficValue.Named("a", null));
        Assert.Null(TrafficValue.Named("a", "line\nbreak"));
        Assert.Null(TrafficValue.Named("a", "para\u2029graph"));
        Assert.Null(TrafficValue.Named("a", "   "));
        Assert.Null(TrafficValue.Named("a", "\uFEFFSHIPPED"));
        Assert.Null(TrafficValue.Named("a", "SHIP\u202EDEP"));
        Assert.Null(TrafficValue.Named("a", "SHIP\u200BPED"));
        Assert.Throws<ArgumentException>(() => new TrafficValue("a b", "v"));
        Assert.Throws<ArgumentException>(() => new TrafficValue("a", ""));
    }

    [Theory]
    [InlineData("order.status", "SHIPPED")]
    [InlineData("order.total", "-12.5")]
    [InlineData("order.quantity", "+3")]
    [InlineData("order.reference", "C-1042")]
    [InlineData("order.number", "4970101234567891")]
    [InlineData("order.created", "20250101")]
    [InlineData("account.number", "5551234567")]
    [InlineData("account.iban", "FR7630006000011234567890188")]
    public void APlainValueOfAPlainFieldIsProposable(string field, string value) => Assert.True(new TrafficValue(field, value).IsProposable());

    [Theory]
    [InlineData("alice.martin@gmail.com")]
    [InlineData("claire.martin@payments.fr")]
    [InlineData("4970101234567893")]
    [InlineData("4970 1012 3456 7893")]
    [InlineData("4970-1012-3456-7893")]
    [InlineData("4111.1111.1111.1111")]
    [InlineData("4111/1111/1111/1111")]
    [InlineData("FR7630006000011234567890189")]
    [InlineData("FR76 3000 6000 0112 3456 7890 189")]
    [InlineData("+33 6 12 34 56 78")]
    [InlineData("+33612345678")]
    [InlineData("0033612345678")]
    [InlineData("06 12 34 56 78")]
    [InlineData("06.12.34.56.78")]
    [InlineData("0612345678")]
    [InlineData("(555) 123-4567")]
    [InlineData("555-123-4567")]
    [InlineData("555.123.4567")]
    [InlineData("555/123/4567")]
    [InlineData("030/1234567")]
    [InlineData("+49/30/1234567")]
    public void AValueShapedAsPersonalDataIsNeverProposable(string value) =>
        Assert.False(new TrafficValue("customer.contact", value).IsProposable());

    [Theory]
    [InlineData("=HYPERLINK(\"http://evil\")")]
    [InlineData("+cmd|' /C calc'!A0")]
    [InlineData("-2+3")]
    [InlineData("@SUM(A1:A2)")]
    [InlineData("=1")]
    public void AValueReadAsASpreadsheetFormulaIsNeverProposable(string value) =>
        Assert.False(new TrafficValue("order.note", value).IsProposable());

    [Theory]
    [InlineData("password")]
    [InlineData("user.password")]
    [InlineData("card.cvv")]
    [InlineData("accessToken")]
    [InlineData("client_secret")]
    [InlineData("userPwd")]
    public void ACredentialFieldIsNeverProposable(string field) => Assert.False(new TrafficValue(field, "Sup3r-Secret").IsProposable());

    [Theory]
    [InlineData("***")]
    [InlineData("xxxx")]
    [InlineData("REDACTED")]
    [InlineData("[masked]")]
    [InlineData("ghp_abcdefghijklmnopqrstuvwxyz0123456789AB")]
    [InlineData("AKIAABCDEFGHIJKLMNOP")]
    [InlineData("lea.durand@example.com")]
    [InlineData("192.0.2.10")]
    [InlineData("https://example.com/orders/C-1042")]
    public void AMaskedSecretOrSyntheticValueIsNeverProposable(string value) =>
        Assert.False(new TrafficValue("order.code", value).IsProposable());
}
