using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>What a record carries of a partner company (FR-603): its slug alone, or the slug and the withdrawal it follows.</summary>
public sealed class PartnerCompanyIdTest
{
    private static readonly Guid Withdrawal = Guid.ParseExact("6f1c2c4c8d5a4b0c9e7f3a2b1c0d9e8f", "N");

    [Fact]
    public void The_first_partnership_is_written_as_its_slug_and_the_one_after_a_withdrawal_names_it()
    {
        var first = new PartnerCompanyId("lumen-bank");
        var again = new PartnerCompanyId("lumen-bank", Withdrawal);

        Assert.Equal(("lumen-bank", "lumen-bank~6f1c2c4c8d5a4b0c9e7f3a2b1c0d9e8f"), (first.Text, again.Text));
        Assert.Equal(("partner:lumen-bank", "partner:lumen-bank"), (first.Group, again.Group));
        Assert.Equal((first, again), (PartnerCompanyId.Read(first.Text), PartnerCompanyId.Read(again.Text)));
        Assert.NotEqual(first, again);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Lumen Bank")]
    [InlineData("lumen-bank~")]
    [InlineData("lumen-bank~6f1c2c4c")]
    [InlineData("Lumen Bank~6f1c2c4c8d5a4b0c9e7f3a2b1c0d9e8f")]
    [InlineData("lumen-bank~6f1c2c4c8d5a4b0c9e7f3a2b1c0d9e8f~6f1c2c4c8d5a4b0c9e7f3a2b1c0d9e8f")]
    public void Any_other_text_is_no_company(string? text) => Assert.Null(PartnerCompanyId.Read(text));
}
