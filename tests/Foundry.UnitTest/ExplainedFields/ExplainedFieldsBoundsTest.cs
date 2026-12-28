using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ExplainedFields;

/// <summary>What bounds the texts Foundry keeps of a contract: an example it cannot write whole is left out, and texts repeated without end leave the fields described.</summary>
public sealed class ExplainedFieldsBoundsTest
{
    [Theory]
    [InlineData("&loop [*loop]")]
    [InlineData("[LONG]")]
    [InlineData("LONG")]
    public void An_example_without_end_or_too_long_is_left_out_and_the_field_stays(string example)
    {
        var field = Assert.Single(Read("a: {type: array, default: [1], example: " + example.Replace("LONG", new string('x', 10_001), StringComparison.Ordinal) + "}"));

        Assert.Equal(("a", "[1]", null), (field.Name, field.Meaning?.Default, field.Meaning?.Example));
    }

    [Fact]
    public void A_long_text_a_contract_repeats_is_no_longer_kept_and_every_field_stays()
    {
        var fields = Read("a: {type: string, description: &said '" + new string('x', 200_000) + "'}"
            + string.Concat(Enumerable.Range(1, 9).Select(index => $", f{index}: {{type: string, deprecated: true, description: *said}}")) + ", last: {type: string, description: Bref}");

        Assert.Equal([200_000, 200_000, 200_000, 200_000, 200_000, 0, 0, 0, 0, 0, 0], fields.Select(field => field.Meaning?.Description?.Length ?? 0));
        Assert.All(fields.Skip(1).SkipLast(1), field => Assert.True(field.Meaning?.Deprecated));
    }

    [Theory]
    [InlineData("example: ", null)]
    [InlineData("example: ~", "null")]
    [InlineData("example: [NULL, a]", "[null,\"a\"]")]
    public void A_value_left_blank_says_nothing(string written, string? read) => Assert.Equal(read, Read("a: {type: string, " + written + "}")[0].Meaning?.Example);

    private static IReadOnlyList<DescribedField> Read(string properties) => Assert.Single(new YamlContractDescriptions().Operations($$"""
        openapi: 3.0.3
        paths:
          /a:
            post:
              requestBody:
                content:
                  application/json:
                    schema:
                      properties: { {{properties}} }
              responses: {}
        """).Operations).Fields;
}
