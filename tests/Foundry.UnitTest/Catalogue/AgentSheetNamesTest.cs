using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The names of the sheets for an agent (P5.4): a group of the contract never leads out of the folder, nor to the sheet of another.</summary>
public sealed class AgentSheetNamesTest
{
    [Theory]
    [InlineData("Moyens de paiement", "moyens-de-paiement")]
    [InlineData("Événements / Reçus", "evenements-recus")]
    [InlineData("../../etc/passwd", "etc-passwd")]
    [InlineData("-- a__b --", "a-b")]
    [InlineData("支払い", "operations")]
    [InlineData("..", "operations")]
    [InlineData("a23456789-b23456789-c23456789-d23456789-e23456789-f23456789-g", "a23456789-b23456789-c23456789-d23456789-e23456789-f23456789")]
    [InlineData("a23456789-b23456789-c23456789-d23456789-e23456789-f234567890-g", "a23456789-b23456789-c23456789-d23456789-e23456789-f234567890")]
    public void A_title_gives_a_name_of_file_and_nothing_else(string title, string name)
    {
        Assert.Equal(name, AgentSheetName.Of(title).Value);
        Assert.True(Slug.IsSlug(AgentSheetName.Of(title).Value));
    }

    [Fact]
    public void Two_groups_never_share_a_sheet() => Assert.Equal(
        ["refunds", "refunds-2", "refunds-3", "refunds-2-2", "other-operations", "other-operations-2"],
        Names("Refunds", "refunds", "REFUNDS!", "refunds-2", null, "Other operations"));

    [Fact]
    public void The_operations_in_no_group_take_the_name_of_the_API_only_alone()
    {
        Assert.Equal(["acme-payments"], Names([null]));
        Assert.Equal(["refunds"], Names("Refunds"));
        Assert.Equal(["other-operations", "refunds"], Names(null, "Refunds"));
    }

    private static IEnumerable<string> Names(params string?[] groups) => AgentSheetNames.Of(new ApiName("Acme Payments"), groups).Names.Select(name => name.Value);
}
