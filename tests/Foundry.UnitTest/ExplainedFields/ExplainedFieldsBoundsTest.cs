using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ExplainedFields;

/// <summary>What bounds the texts Foundry keeps of a contract: an example it cannot write whole is left out, and texts repeated without end are refused.</summary>
public sealed class ExplainedFieldsBoundsTest
{
    [Theory]
    [InlineData("&loop [*loop]")]
    [InlineData("[LONG]")]
    public void An_example_without_end_or_too_long_is_left_out_and_the_field_stays(string example)
    {
        var field = Assert.Single(Read("a: {type: array, default: [1], example: " + example.Replace("LONG", new string('x', 10_001), StringComparison.Ordinal) + "}"));

        Assert.Equal(("a", "[1]", null), (field.Name, field.Meaning?.Default, field.Meaning?.Example));
    }

    [Fact]
    public void A_long_text_a_contract_repeats_weighs_on_the_bound_of_its_description()
    {
        var shared = "{type: string, description: &said '" + new string('x', 200_000) + "'}";
        string Contract(int fields) => "a: " + shared + string.Concat(Enumerable.Range(0, fields).Select(index => $", f{index}: {{type: string, description: *said}}"));

        Assert.Equal(101, Read(Contract(100)).Count);
        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => Read(Contract(2_000))).Reason);
    }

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
