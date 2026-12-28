using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.RepeatableCalls;

/// <summary>What an idempotency key may be, and what names the call it is given for.</summary>
public sealed class IdempotencyKeyTest
{
    [Theory]
    [InlineData("a")]
    [InlineData(" ~")]
    [InlineData("8e03978e-40d5-43e8-bc93-6894a57f9324")]
    public void A_key_is_kept_as_written(string text) => Assert.Equal(text, IdempotencyKey.Read(text)?.Value);

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("clé")]
    [InlineData("a\tb")]
    [InlineData("a\u007f")]
    public void A_text_nobody_can_type_back_is_no_key(string text) => Assert.Null(IdempotencyKey.Read(text));

    [Fact]
    public void A_key_has_255_characters_at_most()
    {
        Assert.NotNull(IdempotencyKey.Read(new string('k', 255)));
        Assert.Null(IdempotencyKey.Read(new string('k', 256)));
    }

    [Fact]
    public void The_name_of_a_call_tells_neither_the_person_nor_the_key_and_never_mixes_the_space_with_the_key()
    {
        PersonId karim = new("https://id.acme.example", "karim");

        var inSpace = RepeatableCallId.Of(new KeyHolder(karim, new TeamSpaceId("ab")), IdempotencyKey.Read("c")!);
        var other = RepeatableCallId.Of(new KeyHolder(karim, new TeamSpaceId("a")), IdempotencyKey.Read("bc")!);

        Assert.Matches("^[0-9a-f]{64}$", inSpace.Value);
        Assert.NotEqual(inSpace, other);
        Assert.Equal(inSpace, RepeatableCallId.Of(new KeyHolder(karim, new TeamSpaceId("ab")), IdempotencyKey.Read("c")!));
    }
}
