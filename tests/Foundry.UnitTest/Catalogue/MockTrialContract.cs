using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The test contract of acme-payments 2.3.0 the trial scenarios hold (tests/Resources/reference/mock-trial, the one the
/// walking skeleton imports into the real Microcks): the request and the response of each named example of refunds.create,
/// as Microcks imports and mocks them, read from the contract so that the scenarios check its values and never write them
/// again.
/// </summary>
internal static class MockTrialContract
{
    public const string FileName = "acme-payments-2.3.0.yaml";

    public static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "mock-trial");

    private const string RefundsPath = "/refunds";
    private const string RefundsVerb = "post";

    private static readonly Lazy<YamlMappingNode> Refunds = new(() =>
    {
        var stream = new YamlStream();
        using var reader = new StreamReader(Path.Combine(Folder, FileName));
        stream.Load(reader);
        var root = (YamlMappingNode)stream.Documents[0].RootNode;
        return Child(Child(Child(root, "paths"), RefundsPath), RefundsVerb);
    });

    /// <summary>The text of the contract, as a team's pipeline imports it.</summary>
    public static string Text() => File.ReadAllText(Path.Combine(Folder, FileName));

    /// <summary>The request of this example of refunds.create, as Microcks imports it.</summary>
    public static ImportedExampleRequest Request(string example)
    {
        var (mediaType, content) = Child(Child(Refunds.Value, "requestBody"), "content").Children.Single();
        var value = Child(Child(Child((YamlMappingNode)content, "examples"), example), "value");
        var media = ((YamlScalarNode)mediaType).Value!;
        return new ImportedExampleRequest(
            RefundsVerb.ToUpperInvariant() + " " + RefundsPath, example, RefundsVerb.ToUpperInvariant(), RefundsPath, string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = media }, JsonOf(value)!.ToJsonString());
    }

    /// <summary>The answer the mock of refunds.create gives to the request of this example, as Microcks mocks it.</summary>
    public static MockAnswer Answer(string example)
    {
        foreach (var (status, response) in Child(Refunds.Value, "responses").Children)
        {
            foreach (var (mediaType, content) in Child((YamlMappingNode)response, "content").Children)
            {
                if (Child((YamlMappingNode)content, "examples").Children.TryGetValue(new YamlScalarNode(example), out var named))
                {
                    return new MockAnswer(
                        int.Parse(((YamlScalarNode)status).Value!, CultureInfo.InvariantCulture), ((YamlScalarNode)mediaType).Value,
                        JsonOf(Child((YamlMappingNode)named, "value"))!.ToJsonString());
                }
            }
        }
        throw new ArgumentException("no response of refunds.create is named " + example, nameof(example));
    }

    private static YamlMappingNode Child(YamlMappingNode node, string key) => (YamlMappingNode)node.Children[new YamlScalarNode(key)];

    /// <summary>A value of the contract in JSON: a whole number as a number, any other scalar as a string.</summary>
    private static JsonNode? JsonOf(YamlNode node) => node switch
    {
        YamlMappingNode mapping => new JsonObject(mapping.Children.Select(child =>
            KeyValuePair.Create(((YamlScalarNode)child.Key).Value!, JsonOf(child.Value)))),
        YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(JsonOf)]),
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain } scalar when long.TryParse(scalar.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) =>
            JsonValue.Create(number),
        YamlScalarNode scalar => JsonValue.Create(scalar.Value),
        _ => null,
    };
}
