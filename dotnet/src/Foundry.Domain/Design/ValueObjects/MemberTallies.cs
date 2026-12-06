namespace Foundry.Domain.Design;

/// <summary>
/// The members of the objects observed at one place (§11 Données): the tally of each property by name, in the order
/// they first appeared, and one tally of every member whose name reads as a value (<see cref="ValueLikeName"/>), its
/// name never kept. A place of at least <see cref="MapNames"/> names, most of them seen in a single object or reading as
/// values, is a map keyed by values: its members are merged into one schema, <c>additionalProperties</c>, and none of
/// their names is written, but for the names present in at least half of its objects, which stay properties. A place of
/// variants (a union, a partial update) names the same members again from object to object: its names are all written.
/// </summary>
internal sealed class MemberTallies
{
    internal const int MapNames = 20;

    /// <summary>The fewest objects in which names seen once tell a map: in fewer, a large object seen once or twice keeps its names as properties.</summary>
    internal const int MapObjects = 3;

    private const string PropertiesKey = "properties";
    private const string RequiredKey = "required";
    private const string Additional = "additionalProperties";

    private readonly OrderedDictionary<string, SchemaTally> properties = [];
    private readonly List<SchemaTally> valued = [];

    internal void Add(string name, IBodyValue value, InferenceBudget budget)
    {
        if (ValueLikeName.Reads(name))
        {
            Valued().Add(value, budget);
            return;
        }

        Property(name, budget)?.Add(value, budget);
    }

    /// <summary>
    /// Its schema entries: the properties and the required ones, those present in every one of the objects observed,
    /// then the members named by values, all merged into one schema; in a map, the members not kept as properties too.
    /// </summary>
    internal OrderedDictionary<string, IDocumentNode> Schema(int objects)
    {
        var entries = new OrderedDictionary<string, IDocumentNode>();
        var named = Named(objects);
        var schemas = new OrderedDictionary<string, IDocumentNode>();
        foreach (var (name, tally) in named)
        {
            schemas[name] = tally.Schema();
        }

        List<IDocumentNode> required = [.. named.Where(property => property.Value.Present() == objects).Select(property => (IDocumentNode)Documents.Text(property.Key))];
        if (schemas.Count != 0)
        {
            entries[PropertiesKey] = new DocumentMapping(schemas);
        }

        if (required.Count != 0)
        {
            entries[RequiredKey] = new DocumentSequence([.. required]);
        }

        if (Unnamed(objects) is { } unnamed)
        {
            entries[Additional] = unnamed.Schema();
        }

        return entries;
    }

    /// <summary>Its fields: each property, then the members not named as <c>*</c>, each of them one entry of the map.</summary>
    internal void Fields(SchemaPath at, int objects, List<InferredField> into)
    {
        foreach (var (name, tally) in Named(objects))
        {
            tally.Listed(at.Property(name), objects, into);
        }

        if (Unnamed(objects) is { } unnamed)
        {
            unnamed.Listed(at.Entries(), unnamed.Present(), into);
        }
    }

    /// <summary>How many members it did not name, those under it included.</summary>
    internal int HiddenNames(int objects)
    {
        int nested = properties.Values.Sum(tally => tally.HiddenNames()) + valued.Sum(tally => tally.HiddenNames());
        return (Unnamed(objects)?.Present() ?? 0) + nested;
    }

    internal void MergeInto(MemberTallies target)
    {
        foreach (var (name, tally) in properties)
        {
            tally.MergeInto(target.PropertyOf(name));
        }

        foreach (SchemaTally tally in valued)
        {
            tally.MergeInto(target.Valued());
        }
    }

    private SchemaTally? Property(string name, InferenceBudget budget)
    {
        if (!properties.ContainsKey(name) && budget.Place())
        {
            properties[name] = new SchemaTally();
        }

        return properties.GetValueOrDefault(name);
    }

    private SchemaTally PropertyOf(string name)
    {
        if (!properties.TryGetValue(name, out var tally))
        {
            tally = new SchemaTally();
            properties[name] = tally;
        }

        return tally;
    }

    /// <summary>The properties written by name: all of them, or in a map the frequent ones.</summary>
    private OrderedDictionary<string, SchemaTally> Named(int objects)
    {
        bool map = Map(objects);
        return new OrderedDictionary<string, SchemaTally>(properties.Where(property => !map || Frequent(property.Value, objects)));
    }

    /// <summary>The members not named, merged: those named by values, in a map the rare ones.</summary>
    private SchemaTally? Unnamed(int objects)
    {
        List<SchemaTally> merged = [.. valued];
        if (Map(objects))
        {
            merged.AddRange(properties.Values.Where(tally => !Frequent(tally, objects)));
        }

        if (merged.Count == 0)
        {
            return null;
        }

        var unnamed = new SchemaTally();
        merged.ForEach(tally => tally.MergeInto(unnamed));
        return unnamed;
    }

    private static bool Frequent(SchemaTally tally, int objects) => tally.Present() * 2 >= objects;

    /// <summary>At least <see cref="MapNames"/> names, most of them reading as values, or seen in one object only among at least <see cref="MapObjects"/> objects.</summary>
    private bool Map(int objects)
    {
        int values = valued.Sum(tally => tally.Present());
        int names = properties.Count + values;
        long once = properties.Values.Count(tally => tally.Present() == 1);
        return names >= MapNames && ((objects >= MapObjects && once * 2 > properties.Count) || values * 2 > names);
    }

    /// <summary>The one tally of the members named by values, made when the first comes.</summary>
    private SchemaTally Valued()
    {
        if (valued.Count == 0)
        {
            valued.Add(new SchemaTally());
        }

        return valued[0];
    }
}
