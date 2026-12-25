using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Access;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>What a personal token is written as, what Foundry keeps of it, how long it lasts and its name (A6.1, A6.3).</summary>
public sealed class PersonalTokenTextTest
{
    private static readonly string Random = string.Concat(Enumerable.Repeat("0123456789abcdef", 4));

    [Fact]
    public void A_token_writes_its_256_random_bits_after_a_prefix_the_tools_that_look_for_secrets_recognise()
    {
        var token = PersonalTokenText.Of(Convert.FromHexString(Random));

        Assert.Equal("foundry_pat_" + Random, token.Reveal());
        Assert.Throws<ArgumentOutOfRangeException>(() => PersonalTokenText.Of(new byte[31]));
    }

    [Fact]
    public void Its_fingerprint_is_its_SHA_256_and_a_text_never_gives_the_token()
    {
        var token = PersonalTokenText.Read("foundry_pat_" + Random)!;

        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes("foundry_pat_" + Random))), token.Fingerprint().Value);
        Assert.Equal("foundry_pat_…", $"{token}");
    }

    public static TheoryData<string> NoTokens =>
    [
        "", "foundry_pat_", "foundry_pat_" + Random[1..], "foundry_pat_" + Random + "0", "foundry_pat_" + Random[1..] + "G", "foundry_pat_" + Random[1..].ToUpperInvariant() + "0",
        "FOUNDRY_PAT_" + Random, "xoundry_pat_" + Random,
    ];

    [Theory]
    [InlineData(null)]
    [MemberData(nameof(NoTokens))]
    public void What_has_not_the_shape_of_a_token_is_none(string? text) => Assert.Null(PersonalTokenText.Read(text));

    [Theory]
    [InlineData("foundry_pat_", true)]
    [InlineData("Foundry_PAT_x", true)]
    [InlineData("eyJhbGciOiJSUzI1NiJ9.e30.x", false)]
    [InlineData("", false)]
    public void Whatever_starts_as_a_token_claims_to_be_one(string text, bool claims) => Assert.Equal(claims, PersonalTokenText.IsClaimedBy(text));

    [Theory]
    [InlineData(1)]
    [InlineData(365)]
    public void A_token_lasts_from_a_day_to_a_year(int days) => Assert.Equal(days, TokenDuration.OfDays(days).Days);

    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(366)]
    public void It_never_lasts_without_an_end_nor_longer(int? days) => Assert.Throws<TokenDurationRefusedException>(() => TokenDuration.OfDays(days));

    [Theory]
    [InlineData("2027-02-10T22:30:00-02:00", "2027-02-12")]
    [InlineData("2027-02-10T23:59:59Z", "2027-02-11")]
    public void Its_last_day_is_a_day_of_UTC(string created, string last) => Assert.Equal(
        DateOnly.Parse(last, CultureInfo.InvariantCulture), TokenValidity.From(DateTimeOffset.Parse(created, CultureInfo.InvariantCulture), TokenDuration.OfDays(1)).LastDay);

    [Fact]
    public void A_name_is_kept_without_the_spaces_around_it() => Assert.Equal("poste de Karim (été)", TokenName.Named("  poste de Karim (été) ")?.Value);

    [Fact]
    public void A_name_has_a_hundred_characters_at_most() => Assert.NotNull(TokenName.Named(new string('a', 100)));

    public static TheoryData<string> NoNames => ["", "   ", "« - »", "poste\u200b", "poste\nde Karim", new string('a', 101)];

    [Theory]
    [InlineData(null)]
    [MemberData(nameof(NoNames))]
    public void A_name_nobody_can_read_is_none(string? text) => Assert.Null(TokenName.Named(text));

    [Fact]
    public void The_same_identifier_at_another_provider_is_another_person()
    {
        PersonId[] people = [new("https://api.github.com/", "7f3c"), new("https://id.acme.example", "7f3c"), new("https://id.acme.exampl", "e7f3c")];

        Assert.Equal(3, people.Select(person => person.Key).Distinct().Count());
        Assert.Equal(new PersonId("https://id.acme.example", "7f3c").Key, people[1].Key);
    }
}
