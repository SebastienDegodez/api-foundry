using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// What a contract says of a field beside its type and its rules: its description, its default value, its example, and whether it is
/// deprecated. Each is read where the field is declared, the closest first: beside the reference to the parameter, on the parameter, then beside
/// the reference to its schema, then in the schema and in the members it combines.
/// </summary>
internal sealed class FieldMeanings(ShapeNodes nodes, Func<YamlNode?, string, YamlNode?> ofSchema, Func<YamlNode, YamlNode?> sharedExample)
{
    /// <summary>The most characters kept of these texts for the fields of a walk: beyond, a field keeps its type and its rules, and its texts are left out.</summary>
    private const int MostCharacters = 1_000_000;

    /// <summary>The values already written: a schema many fields share has its example written once.</summary>
    private readonly Dictionary<YamlNode, string?> values = new(ReferenceEqualityComparer.Instance);

    /// <summary>The descriptions already read: a long one many fields share is trimmed once.</summary>
    private readonly Dictionary<YamlNode, string?> descriptions = new(ReferenceEqualityComparer.Instance);
    private int characters;

    /// <summary>What is said of a field by the nodes that declare it, the closest first, then by <paramref name="schema"/> they lead to; none when nothing is.</summary>
    internal DescribedMeaning? Of(IReadOnlyList<YamlNode?> declaredBy, YamlNode? schema)
    {
        IEnumerable<YamlNode?> Said(string key) => [.. declaredBy.Select(node => nodes.Child(node, key)), ofSchema(schema, key)];
        var meaning = new DescribedMeaning
        {
            Description = Said("description").Select(Trimmed).FirstOrDefault(text => !string.IsNullOrEmpty(text)),
            Default = Said("default").Select(Value).FirstOrDefault(value => value is not null),
            Example = Said("example").Zip(Said("examples"), (one, several) => one ?? First(several)).Select(Value).FirstOrDefault(value => value is not null),
            Deprecated = ShapeNodes.IsTrue(Said("deprecated").FirstOrDefault(said => said is not null)),
        };
        var kept = IsKept(meaning) ? meaning : new DescribedMeaning { Deprecated = meaning.Deprecated };
        return kept == DescribedMeaning.None ? null : kept;
    }

    /// <summary>Whether there is still room for these texts; one that repeats a text counts it again.</summary>
    private bool IsKept(DescribedMeaning meaning)
    {
        var length = (meaning.Description?.Length ?? 0) + (meaning.Default?.Length ?? 0) + (meaning.Example?.Length ?? 0);
        var kept = length <= MostCharacters - characters;
        characters += kept ? length : 0;
        return kept;
    }

    private string? Trimmed(YamlNode? node)
    {
        if (node is null)
        {
            return null;
        }

        return descriptions.TryGetValue(node, out var read) ? read : descriptions[node] = ShapeNodes.Text(node)?.Trim();
    }

    private string? Value(YamlNode? node)
    {
        if (node is null)
        {
            return null;
        }

        return values.TryGetValue(node, out var written) ? written : values[node] = ContractValues.Text(node);
    }

    /// <summary>The first of several examples: a schema lists their values, a parameter names each with its value.</summary>
    private YamlNode? First(YamlNode? several) => several is YamlSequence listed
        ? listed.Items.FirstOrDefault()
        : nodes.Entries(several).Select(example => nodes.Child(sharedExample(example.Value), "value")).FirstOrDefault(value => value is not null);
}
