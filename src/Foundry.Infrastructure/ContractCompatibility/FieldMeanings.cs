using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// What a contract says of a field beside its type and its rules: its description, its default value, its example, and whether it is
/// deprecated. Each is read where the field is declared, the closest first: on the parameter, then beside the reference to its
/// schema, then in the schema and in the members it combines.
/// </summary>
internal sealed class FieldMeanings(ShapeNodes nodes, Func<YamlNode?, string, YamlNode?> ofSchema, Func<YamlNode, YamlNode?> sharedExample)
{
    /// <summary>What is said of a field declared by <paramref name="declared"/>, which leads to <paramref name="schema"/>, and by its parameter if it is one; none when nothing is.</summary>
    internal DescribedMeaning? Of(YamlNode? parameter, YamlNode? declared, YamlNode? schema)
    {
        IEnumerable<YamlNode?> Said(string key) => [nodes.Child(parameter, key), nodes.Child(declared, key), ofSchema(schema, key)];
        var meaning = new DescribedMeaning
        {
            Description = Said("description").Select(ShapeNodes.Text).Select(text => text?.Trim()).FirstOrDefault(text => !string.IsNullOrEmpty(text)),
            Default = Said("default").Select(ContractValues.Text).FirstOrDefault(value => value is not null),
            Example = Said("example").Zip(Said("examples"), (one, several) => one ?? First(several)).Select(ContractValues.Text).FirstOrDefault(value => value is not null),
            Deprecated = ShapeNodes.IsTrue(Said("deprecated").FirstOrDefault(said => said is not null)),
        };
        return meaning == DescribedMeaning.None ? null : meaning;
    }

    /// <summary>The first of several examples: a schema lists their values, a parameter names each with its value.</summary>
    private YamlNode? First(YamlNode? several) => several is YamlSequence listed
        ? listed.Items.FirstOrDefault()
        : nodes.Entries(several).Select(example => nodes.Child(sharedExample(example.Value), "value")).FirstOrDefault(value => value is not null);
}
