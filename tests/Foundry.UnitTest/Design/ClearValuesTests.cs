using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Whether a call of the traffic shows a value in clear that never leaves Test design in a traffic sample (§11 Données,
/// NFR-02), beyond the scenarios of the replay: a value given to a credential field, in a body or a parameter; a body Foundry
/// cannot read whole, in the request or the response; a secret only the whole text of a body shows.
/// </summary>
public sealed class ClearValuesTests
{
    private const string Empty = "{}";

    [Fact]
    public void A_value_given_to_a_credential_field_is_shown_in_clear_whatever_its_shape()
    {
        Assert.True(ClearValues.ShownIn(Call("""{"card":{"cvv":"123"}}""", Empty)));
        Assert.False(ClearValues.ShownIn(Call("""{"card":{"label":"123"}}""", Empty)));
    }

    [Fact]
    public void A_parameter_given_to_a_credential_field_is_shown_in_clear()
    {
        Assert.True(ClearValues.ShownIn(Call(Empty, Empty, ("password", "hunter2"))));
        Assert.False(ClearValues.ShownIn(Call(Empty, Empty, ("reason", "hunter2"))));
    }

    [Fact]
    public void A_body_longer_than_Foundry_reads_whole_is_shown_in_clear_in_the_request_or_the_response()
    {
        var longest = new string(' ', BodyReader.Longest);

        Assert.True(ClearValues.ShownIn(Call(longest + " ", Empty)));
        Assert.True(ClearValues.ShownIn(Call(Empty, longest + " ")));
        Assert.False(ClearValues.ShownIn(Call(longest, Empty)));
    }

    [Fact]
    public void A_secret_only_the_whole_text_of_a_body_shows_is_shown_in_clear()
    {
        var note = new string('a', TrafficValue.Longest) + " ghp_abcdefghijklmnopqrstuvwxyz0123456789AB";

        Assert.True(ClearValues.ShownIn(Call(Empty, """{"note":"NOTE"}""".Replace("NOTE", note, StringComparison.Ordinal))));
    }

    private static Example Call(string requestBody, string responseBody, params (string Name, string Value)[] parameters) =>
        new(
            new ExampleKey(new OperationKey("POST /refunds"), new ExampleName("call")),
            ExampleLabel.Of(Technique.Traffic),
            new ExampleExchange(
                new ExampleRequest(new ExampleParameters(parameters.ToDictionary(parameter => parameter.Name, parameter => ExampleValue.OfText(parameter.Value))), new ExampleValue(requestBody)),
                new ExampleResponse("201", new Payload(new MediaType("application/json"), new ExampleValue(responseBody)))));
}
