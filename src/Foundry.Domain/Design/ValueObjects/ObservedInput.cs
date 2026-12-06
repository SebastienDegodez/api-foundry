namespace Foundry.Domain.Design;

/// <summary>
/// What an observed request sends besides its path: its query (<c>size=S&amp;flavour=vanilla</c>, empty when none) and
/// its body, if any.
/// </summary>
public sealed record ObservedInput(string Query, ObservedBody? Body)
{
    /// <summary>
    /// Its query parameters by name, decoded leniently (<c>+</c> a space, a bad escape kept as written), each written as
    /// a JSON string.
    /// </summary>
    internal OrderedDictionary<string, ExampleValue> QueryParameters()
    {
        var parameters = new OrderedDictionary<string, ExampleValue>();
        QueryPairs.ForEach(Query, (name, value) => parameters.TryAdd(Decoded(name), ExampleValue.OfText(Decoded(value))));
        return parameters;
    }

    private static string Decoded(string text) => PercentDecoding.Query(text);
}
