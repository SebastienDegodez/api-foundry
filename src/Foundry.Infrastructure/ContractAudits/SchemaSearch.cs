namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Whether a schema, or one it leads to, has what is looked for. Every schema and every link is read once for the whole
/// document, however many places share it: what a schema has is told to those that lead to it, those of a loop included.
/// </summary>
internal sealed class SchemaSearch(Func<YamlMapping, bool> has, Func<YamlMapping, IEnumerable<YamlNode?>> leadsTo)
{
    private readonly Dictionary<YamlMapping, List<YamlMapping>> holders = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<YamlMapping> found = new(ReferenceEqualityComparer.Instance);

    public bool Finds(YamlNode? node)
    {
        if (Nodes.Mapping(node) is not { } start)
        {
            return false;
        }
        var pending = new Stack<YamlMapping>();
        Discover(start, pending);
        while (pending.TryPop(out var schema))
        {
            Read(schema, pending);
        }
        return found.Contains(start);
    }

    private void Read(YamlMapping schema, Stack<YamlMapping> pending)
    {
        if (has(schema))
        {
            Tell(schema);
            return;
        }
        foreach (var held in leadsTo(schema).OfType<YamlMapping>())
        {
            Discover(held, pending);
            holders[held].Add(schema);
            if (found.Contains(held))
            {
                Tell(schema);
            }
        }
    }

    private void Discover(YamlMapping schema, Stack<YamlMapping> pending)
    {
        if (holders.TryAdd(schema, []))
        {
            pending.Push(schema);
        }
    }

    private void Tell(YamlMapping schema)
    {
        var told = new Stack<YamlMapping>([schema]);
        while (told.TryPop(out var next))
        {
            if (found.Add(next))
            {
                holders[next].ForEach(told.Push);
            }
        }
    }
}
