namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the changes of a GraphQL API, chosen as the page chooses them (webui <c>shared/kernel/graphQlChanges.ts</c>): the field or
/// the argument, then what changes of it, « champ rating retiré », « argument first de similar devient obligatoire »; whether the client
/// sends or reads a value where both may be.
/// </summary>
internal static class GraphQlChangeWords
{
    private const string Arguments = "()";
    private const string Marker = "[oneOf]";
    private const string Sent = "input";
    private const string Read = "output";

    /// <summary>What the page of a GraphQL API says beside its comparisons: what Foundry compares, and whom it knows to call it.</summary>
    public static Phrase Scope { get; } = Label("scope");

    /// <summary>Whether this change is one of a GraphQL schema; the operation itself, removed or added, is written as that of a REST API.</summary>
    public static bool IsOfASchema(ApiChangeViewModel change) => change is { Kind: "deprecated" } or { Part: Sent or Read };

    /// <summary>The words of a change, by its verdict when they have one of that verdict, else by whether the client sends or reads it.</summary>
    public static Phrase Change(ApiChangeViewModel change)
    {
        var key = $"{change.Kind}.{change.Sign}";
        Phrase value = change.Kind == "nature" ? Label("nature." + change.Value) : change.Value;
        IReadOnlyList<Phrase> parameters = [What(change), value];
        return Any($"{key}.{change.Verdict}", parameters, Any($"{key}.{Side(change)}", parameters, Label(key, [.. parameters])));
    }

    /// <summary>« requête », « modification », « abonnement », « type ».</summary>
    public static Phrase Kind(GraphQlElementViewModel element) => Label("kind." + element.Kind);

    /// <summary>« utilisé par QUERY film, QUERY search », then how many others; none for an operation.</summary>
    public static Phrase? UsedBy(GraphQlElementViewModel element)
    {
        if (element.Calls.Count == 0)
        {
            return null;
        }

        IEnumerable<Phrase> others = element.OtherCalls > 0 ? [ChangesContextWords.Counted("ui.changes.graphql.others", element.OtherCalls)] : [];
        return Label("usedBy", Phrase.Separated(", ", [.. element.Calls.Select(Phrase.Text), .. others]));
    }

    private static string Side(ApiChangeViewModel change) => change.Part == Sent || change.Location.Contains(Arguments) ? Sent : Read;

    /// <summary>« champ similar[] », « argument first de similar », « valeur DRAMA », « résultat », « opération ».</summary>
    private static Phrase What(ApiChangeViewModel change)
    {
        string[] location = [.. change.Location];
        return location switch
        {
            _ when change is { Kind: "deprecated", Value.Length: > 0 } => Label("value", change.Value),
            _ when change.Part.Length == 0 => Label("operation"),
            [Arguments, .. var argument] => Label("argument", string.Concat(argument)),
            [var field, Arguments, .. var argument] => Label("argumentOf", string.Concat(argument), field),
            ["[]", ..] => Label("items"),
            [not Marker, ..] => Label("field", string.Concat(location)),
            _ => Label("result"),
        };
    }

    private static Phrase Any(string key, IReadOnlyList<Phrase> parameters, Phrase otherwise) => Phrase.LabelIfAny("ui.changes.graphql." + key, parameters, otherwise);

    private static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label("ui.changes.graphql." + key, parameters);
}
