using System.Text.Json;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.UnitTest.OpenApi;

namespace Foundry.UnitTest.ApiExamples;

/// <summary>
/// The examples file is the very one the Java writer (Jackson YAML) writes, byte for byte: 904 cases (887 over one example: every kind of JSON value,
/// the strings Jackson quotes and the ones it does not, nesting, numbers, the keys and the media types; 17 over the structure:
/// an empty request, no payload, a payload without body, several examples and operations, names that YAML quotes), frozen from the Java
/// writer by <c>scripts/migration/YamlWriterGolden.java</c> in <c>docs/migration/golden/yaml-writer/cases.json</c>.
/// </summary>
public sealed class YamlApiExamplesWriterTests
{
    [Fact]
    public void WritesEveryCaseAsTheJavaWriterDoes()
    {
        var cases = JsonDocument.Parse(RepositoryFiles.Read("docs/migration/golden/yaml-writer/cases.json")).RootElement;
        var failures = new List<string>();
        var index = 0;
        foreach (var golden in cases.EnumerateArray())
        {
            var actual = golden.TryGetProperty("examples", out var several) ? Several(golden, several) : new YamlApiExamplesWriter().Write(ApiIdentity.Of("Order API", "1.0"), new ExampleSet([Example(golden)]));
            var expected = golden.GetProperty("yaml").GetString()!;
            if (actual != expected)
            {
                failures.Add($"#{index}\n--- expected\n{expected}--- actual\n{actual}");
            }

            index++;
        }

        Assert.True(failures.Count == 0, failures.Count + " of " + index + " differ:\n" + string.Join("\n=====\n", failures.Take(3)));
        Assert.Equal(904, index);
    }

    private static string Several(JsonElement golden, JsonElement examples)
    {
        var api = golden.GetProperty("api");
        var written = examples.EnumerateArray().Select(item =>
        {
            var parameters = new OrderedDictionary<string, ExampleValue>();
            foreach (var parameter in item.GetProperty("params").EnumerateObject())
            {
                parameters[parameter.Name] = new ExampleValue(parameter.Value.GetString()!);
            }

            var body = Value(item, "body");
            var payload = item.GetProperty("media").GetString() is { } media ? new Payload(new MediaType(media), Value(item, "payloadBody")) : null;
            return new Example(
                new ExampleKey(new OperationKey(item.GetProperty("operation").GetString()!), new ExampleName(item.GetProperty("name").GetString()!)),
                ExampleLabel.Of(Technique.Nominal),
                new ExampleExchange(new ExampleRequest(new ExampleParameters(parameters), body), new ExampleResponse(item.GetProperty("status").GetString()!, payload)));
        });
        return new YamlApiExamplesWriter().Write(ApiIdentity.Of(api[0].GetString()!, api[1].GetString()!), new ExampleSet([.. written]));
    }

    private static ExampleValue? Value(JsonElement item, string name) =>
        item.GetProperty(name).GetString() is { } text ? new ExampleValue(text) : null;

    private static Example Example(JsonElement golden)
    {
        var parameters = new OrderedDictionary<string, ExampleValue>();
        foreach (var parameter in golden.GetProperty("params").EnumerateObject())
        {
            parameters[parameter.Name] = new ExampleValue(parameter.Value.GetString()!);
        }

        var body = new ExampleValue(golden.GetProperty("body").GetString()!);
        return new Example(
            new ExampleKey(new OperationKey("GET /x"), new ExampleName("nominal")),
            ExampleLabel.Of(Technique.Nominal),
            new ExampleExchange(
                new ExampleRequest(new ExampleParameters(parameters), body),
                new ExampleResponse(golden.GetProperty("status").GetString()!, new Payload(new MediaType(golden.GetProperty("media").GetString()!), body))));
    }
}
