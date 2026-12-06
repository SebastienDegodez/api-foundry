using System.Text.Json;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.UnitTest.OpenApi;

namespace Foundry.UnitTest.ApiExamples;

/// <summary>
/// The examples file is the very one the Java writer (Jackson YAML) writes, byte for byte: 887 cases (every kind of JSON value,
/// the strings Jackson quotes and the ones it does not, nesting, numbers, the keys and the media types), frozen from the Java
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
            var actual = new YamlApiExamplesWriter().Write(ApiIdentity.Of("Order API", "1.0"), new ExampleSet([Example(golden)]));
            var expected = golden.GetProperty("yaml").GetString()!;
            if (actual != expected)
            {
                failures.Add($"#{index} body={golden.GetProperty("body").GetString()}\n--- expected\n{expected}--- actual\n{actual}");
            }

            index++;
        }

        Assert.True(failures.Count == 0, failures.Count + " of " + index + " differ:\n" + string.Join("\n=====\n", failures.Take(3)));
        Assert.Equal(887, index);
    }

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
