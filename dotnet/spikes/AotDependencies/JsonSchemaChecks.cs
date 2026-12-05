using System.Globalization;
using System.Text.Json.Nodes;
using Json.Schema;
using YamlDotNet.RepresentationModel;

namespace AotDependencies;

internal static class JsonSchemaChecks
{
    public static Task Validate(string root)
    {
        var stream = new YamlStream();
        using var reader = new StringReader(Repository.Read(root, "foundry-application/src/test/resources/reference/order-api-1.3-compatibility/openapi.yaml"));
        stream.Load(reader);
        var top = (YamlMappingNode)stream.Documents[0].RootNode;
        var schemas = (YamlMappingNode)((YamlMappingNode)top.Children[new YamlScalarNode("components")]).Children[new YamlScalarNode("schemas")];
        var orderNode = ToJson(schemas.Children[new YamlScalarNode("Order")])!.AsObject();
        orderNode["$schema"] = "https://json-schema.org/draft/2020-12/schema";
        var schema = JsonSchema.FromText(orderNode.ToJsonString());
        var options = new EvaluationOptions { OutputFormat = OutputFormat.List };

        using var good = System.Text.Json.JsonDocument.Parse("""{"orderId":"C-1042","status":"PAID"}""");
        Assert.That(schema.Evaluate(good.RootElement, options).IsValid, "valid example rejected");
        using var bad = System.Text.Json.JsonDocument.Parse("""{"orderId":"C-1042","status":"LOST"}""");
        Assert.That(!schema.Evaluate(bad.RootElement, options).IsValid, "invalid example accepted");
        return Task.CompletedTask;
    }

    private static JsonNode? ToJson(YamlNode node) => node switch
    {
        YamlMappingNode map => ToObject(map),
        YamlSequenceNode seq => ToArray(seq),
        YamlScalarNode scalar => ToScalar(scalar),
        _ => null,
    };

    private static JsonObject ToObject(YamlMappingNode map)
    {
        var result = new JsonObject();
        foreach (var entry in map.Children)
        {
            result[((YamlScalarNode)entry.Key).Value ?? ""] = ToJson(entry.Value);
        }

        return result;
    }

    private static JsonArray ToArray(YamlSequenceNode seq)
    {
        var result = new JsonArray();
        foreach (var item in seq.Children)
        {
            result.Add(ToJson(item));
        }

        return result;
    }

    private static JsonValue ToScalar(YamlScalarNode scalar)
    {
        var text = scalar.Value ?? "";
        if (scalar.Style != YamlDotNet.Core.ScalarStyle.Plain)
        {
            return JsonValue.Create(text);
        }

        if (bool.TryParse(text, out var b))
        {
            return JsonValue.Create(b);
        }

        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
        {
            return JsonValue.Create(l);
        }

        return JsonValue.Create(text);
    }
}
