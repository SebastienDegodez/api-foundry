using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The walk from the types asked to those their lines name without opening them, which remembers the types already opened.</summary>
internal sealed class GraphQlTypeWalk(GraphQlTypes types, HashSet<string> opened)
{
    /// <summary>The readings of these types, then of those they name, at most that many.</summary>
    internal GraphQlTypeReadings From(IEnumerable<string> asked, int most)
    {
        var readings = new Dictionary<string, GraphQlTypeReading>(StringComparer.Ordinal);
        var waiting = new Queue<string>(asked);
        while (readings.Count < most && waiting.TryDequeue(out var name))
        {
            Read(name, readings).ToList().ForEach(waiting.Enqueue);
        }

        return new([.. readings.Values], waiting.Distinct().Count(name => !readings.ContainsKey(name)));
    }

    /// <summary>The types these lines name without opening them, those already opened elsewhere left out: each, or the types it is one of.</summary>
    internal IEnumerable<string> StillToRead(GraphQlRows rows) =>
        rows.Shown.Select(row => row.Field.Type().Named()).Distinct()
            .Select(types.Named).OfType<GraphQlType>()
            .Where(type => !type.IsLeaf() && !opened.Contains(type.Name()))
            .SelectMany(type => type.Readable());

    /// <summary>Reads the type of that name, unless it was, and gives those still to read after it.</summary>
    private IEnumerable<string> Read(string name, Dictionary<string, GraphQlTypeReading> readings)
    {
        if (readings.ContainsKey(name) || types.Named(name) is not { } type)
        {
            return [];
        }

        var reading = GraphQlTypeReading.Of(types, type);
        readings.Add(name, reading);
        opened.UnionWith(reading.Rows.Opened().Append(name));
        return StillToRead(reading.Rows);
    }
}
