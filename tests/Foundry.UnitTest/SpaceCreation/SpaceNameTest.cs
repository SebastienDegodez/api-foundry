using Foundry.Domain.Access;

namespace Foundry.UnitTest.SpaceCreation;

/// <summary><see cref="SpaceName"/>: any language and any punctuation, kept as typed; none when nobody could read it, or not all of it (A2.2).</summary>
public sealed class SpaceNameTest
{
    [Theory]
    [InlineData("  Équipe Paiements ", "Équipe Paiements")]
    [InlineData("<b>Paiements</b> [x](javascript:1)", "<b>Paiements</b> [x](javascript:1)")]
    [InlineData("فريق المدفوعات", "فريق المدفوعات")]
    [InlineData("支付 💳", "支付 💳")]
    [InlineData("---", null)]
    [InlineData(" ", null)]
    [InlineData(null, null)]
    [InlineData("Équipe\nPaiements", null)]
    [InlineData("Équipe\u0007", null)]
    [InlineData("Équipe \u202Estnemeiap", null)]
    [InlineData("Équipe \u2066Paiements", null)]
    [InlineData("Pai\u200Bements", null)]
    [InlineData("Équipe\u2028Paiements", null)]
    [InlineData("\u3164\u3164", null)]
    [InlineData("Équipe \u115F\u1160Paiements", null)]
    [InlineData("Équipe\uFFA0", null)]
    [InlineData("Équipe\u2800Paiements", null)]
    [InlineData("한국 결제", "한국 결제")]
    public void A_name_is_kept_as_typed_unless_a_part_of_it_cannot_be_seen(string? text, string? named) => Assert.Equal(named, SpaceName.Named(text)?.Value);

    [Fact]
    public void A_name_has_at_most_100_characters()
    {
        Assert.NotNull(SpaceName.Named(new string('n', 100)));
        Assert.Null(SpaceName.Named(new string('n', 101)));
    }
}
