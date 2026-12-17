using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads of the YAML tree of a contract that never throw for what is not there or not of the expected kind (it is empty),
/// but refuse a mapping that writes a key twice, as the audit's reader does (<see cref="ContractNotReadableReason.DuplicateKey"/>).
/// A mapping is indexed, and checked, the first time it is read.
/// </summary>
internal sealed class ShapeNodes
{
    private readonly Dictionary<YamlMapping, Dictionary<string, YamlNode>> indexed = new(ReferenceEqualityComparer.Instance);

    public YamlNode? Child(YamlNode? node, string key) =>
        node is YamlMapping map && Index(map).TryGetValue(key, out var child) ? child : null;

    public YamlNode? Path(YamlNode? node, params string[] keys) => keys.Aggregate(node, Child);

    public static string? Text(YamlNode? node) => (node as YamlScalar)?.Value;

    public string? Text(YamlNode? node, string key) => Text(Child(node, key));

    public static bool IsTrue(YamlNode? node) => string.Equals(Text(node), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>The entries with a scalar key, in document order.</summary>
    public IEnumerable<KeyValuePair<string, YamlNode>> Entries(YamlNode? node) =>
        node is YamlMapping map ? EntriesOf(map) : [];

    public static IEnumerable<YamlNode> Items(YamlNode? node) => node is YamlSequence sequence ? sequence.Items : [];

    private IEnumerable<KeyValuePair<string, YamlNode>> EntriesOf(YamlMapping map)
    {
        _ = Index(map); // Refuses a mapping with a duplicate key before any entry is read.
        return map.Entries.Where(entry => entry.Key is YamlScalar).Select(entry => KeyValuePair.Create(Text(entry.Key)!, entry.Value));
    }

    private Dictionary<string, YamlNode> Index(YamlMapping map)
    {
        if (indexed.TryGetValue(map, out var known))
        {
            return known;
        }
        var entries = new Dictionary<string, YamlNode>();
        foreach (var (key, value) in map.Entries.Where(entry => entry.Key is YamlScalar))
        {
            entries.TryAdd(Text(key)!, value);
        }
        indexed[map] = entries.Count == map.Entries.Count(entry => entry.Key is YamlScalar)
            ? entries
            : throw new ContractNotReadableException(ContractNotReadableReason.DuplicateKey);
        return entries;
    }
}
