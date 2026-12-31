namespace Foundry.Domain.Design;

/// <summary>A query or a mutation as it is sent: what it is called with, and what it asks of its answer.</summary>
public sealed record GraphQlQuery(GraphQlSignature Called, GraphQlAnswer Asked)
{
    private static readonly MediaType Json = new("application/json");

    /// <summary>
    /// The text of the query for these arguments: <c>query film($id: ID!) { film(id: $id) { id title } }</c>. It names the
    /// variables that are given, and those the query requires: one left to complete is sent as soon as a person gives it.
    /// </summary>
    internal string Text(IReadOnlySet<string> given) => string.Join(' ', new[]
    {
        Called.Verb(), Called.Name() + Called.Declared(given), "{", Called.Name() + Called.Passed(given), Asked.Selection.Fields, "}", Asked.Selection.Fragments,
    }.Where(part => part.Length > 0));

    /// <summary>The example of the call as GraphQL sends it: this query and its variables, and the answer under <c>data</c>.</summary>
    internal Example Told(Example example) => new(example.Key(), example.Label(),
        new ExampleExchange(Sent(example.Request()), example.Response() with { Payload = new Payload(Json, Data(example.Response().Payload!.Body!)) }),
        example.Values().OfGraphQl(this));

    private ExampleRequest Sent(ExampleRequest request)
    {
        var variables = request.Body is { } body ? JsonText.Members(body)! : [];
        var text = Text(variables.Keys.ToHashSet());
        var members = "\"query\":" + JsonText.Quoted(text) + (variables.Count == 0 ? string.Empty : ",\"variables\":" + request.Body!.Json);
        return request with { Body = new ExampleValue("{" + members + "}") };
    }

    /// <summary>The answer as GraphQL gives it: under <c>data</c>, by the name of the field.</summary>
    internal ExampleValue Data(ExampleValue answer) =>
        new("{\"data\":" + (Asked.Named ? answer.Json : "{" + JsonText.Quoted(Called.Name()) + ":" + answer.Json + "}") + "}");

    /// <summary>Where the answer sits under <c>response.body</c>.</summary>
    internal string DataPlace() => Asked.Named ? ".data" : ".data." + Called.Name();
}
