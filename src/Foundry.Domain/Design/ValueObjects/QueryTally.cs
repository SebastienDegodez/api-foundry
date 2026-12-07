using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The query parameters the calls of an operation carried, by name in the order they first appeared, each with the number
/// of calls that carried it; at most <see cref="Names"/> names of at most <see cref="LongestName"/> characters, never a
/// hidden one. Only names are kept, never a value; a name that reads as a value (<see cref="ValueLikeName"/>:
/// <c>?sk_live_abc</c>) or past the limits is left out and counted.
/// </summary>
internal sealed class QueryTally
{
    internal const int Names = 50;
    internal const int LongestName = 128;
    private const string Query = "query";

    private readonly OrderedDictionary<string, int> counts = new(StringComparer.Ordinal);
    private readonly HiddenParameters hidden;

    internal QueryTally(HiddenParameters hidden)
    {
        this.hidden = hidden;
    }

    internal void Add(ObservedCall call, InferenceBudget budget)
    {
        foreach (string name in call.Request.Input.QueryParameters().Keys.Where(name => !string.IsNullOrWhiteSpace(name) && !hidden.Hides(name)))
        {
            Count(name, budget);
        }
    }

    /// <summary>Its parameters, a parameter required when every call carried it.</summary>
    internal IEnumerable<IDocumentNode> Parameters(int calls) =>
        counts.Select(entry => (IDocumentNode)OperationCalls.Parameter(entry.Key, Query, entry.Value == calls));

    internal IEnumerable<InferredField> Fields(int calls) =>
        counts.Select(entry => new InferredField(
            new SchemaPath(Query, entry.Key),
            new FieldObservation(new Presence(entry.Value, calls), new KindShares([new KindShare(ObservedKind.String, entry.Value)]))));

    private void Count(string name, InferenceBudget budget)
    {
        bool kept = counts.ContainsKey(name)
            || (counts.Count < Names && name.Length <= LongestName && !ValueLikeName.Reads(name));
        if (kept)
        {
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        budget.Omit(Omission.QueryName, kept ? 0 : 1);
    }
}
