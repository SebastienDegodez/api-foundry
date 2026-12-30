namespace Foundry.Domain.Design;

/// <summary>A query or a mutation as it is sent: what it is called with, and what it asks of its answer.</summary>
public sealed record GraphQlQuery(GraphQlSignature Called, GraphQlAnswer Asked)
{
    /// <summary>
    /// The text of the query for these arguments: <c>query film($id: ID!) { film(id: $id) { id title } }</c>. It names the
    /// variables that are given, and those the query requires: one left to complete is sent as soon as a person gives it.
    /// </summary>
    internal string Text(IReadOnlySet<string> given) => string.Join(' ', new[]
    {
        Called.Verb(), Called.Name() + Called.Declared(given), "{", Called.Name() + Called.Passed(given), Asked.Selection.Fields, "}", Asked.Selection.Fragments,
    }.Where(part => part.Length > 0));

    /// <summary>The answer as GraphQL gives it: under <c>data</c>, by the name of the field.</summary>
    internal ExampleValue Data(ExampleValue answer) =>
        new("{\"data\":" + (Asked.Named ? answer.Json : "{" + JsonText.Quoted(Called.Name()) + ":" + answer.Json + "}") + "}");

    /// <summary>Where the answer sits under <c>response.body</c>.</summary>
    internal string DataPlace() => Asked.Named ? ".data" : ".data." + Called.Name();
}
