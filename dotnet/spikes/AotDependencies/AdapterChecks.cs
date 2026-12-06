using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;

namespace AotDependencies;

/// <summary>The production Design adapters of Foundry.Infrastructure, run by the Native AOT binary: the contract reader (hand-walked YAML tree, no reflection), the draws and the examples writer.</summary>
internal static class AdapterChecks
{
    public static Task Reader(string root, string file)
    {
        var contract = new SwaggerContractReader().Read(new ContractDocument("api.yaml", Repository.Read(root, file).Replace("${server}", "http://localhost:1", StringComparison.Ordinal)));
        Assert.That(contract.OperationKeys().Count > 0, "no operation read");
        return Task.CompletedTask;
    }

    public static Task ReaderRefuses()
    {
        const string contract = "openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths:\n  /x:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n              schema:\n                $ref: 'http://127.0.0.1:9/x.json'\n";
        try
        {
            new SwaggerContractReader().Read(new ContractDocument("api.yaml", contract));
        }
        catch (ContractNotSupportedException)
        {
            return Task.CompletedTask;
        }

        throw new InvalidOperationException("a reference that leaves the document was not refused");
    }

    public static Task DrawsAndWriter()
    {
        var key = new DrawKey(new Seed("4211"), "generators.format v1\nPOST /orders\niban");
        var first = new DigestDrawSource().DrawsFor(key).AnyLong();
        Assert.That(first == new DigestDrawSource().DrawsFor(key).AnyLong(), "the same key gave other draws");
        Assert.That(new DigestDrawSource().DrawsFor(key).Below(1) == 0, "a bound of one draws other than 0");

        var body = new ExampleValue("{\"id\": 1, \"name\": \"a: b\"}");
        var example = new Example(
            new ExampleKey(new OperationKey("GET /x"), new ExampleName("nominal")),
            ExampleLabel.Of(Technique.Nominal),
            new ExampleExchange(
                new ExampleRequest(new ExampleParameters(new OrderedDictionary<string, ExampleValue>()), body),
                new ExampleResponse("200", new Payload(new MediaType("application/json"), body))));
        var yaml = new YamlApiExamplesWriter().Write(ApiIdentity.Of("Order API", "1.0"), new ExampleSet([example]));
        Assert.That(yaml.StartsWith("apiVersion: mocks.microcks.io/v1alpha1\n", StringComparison.Ordinal) && yaml.Contains("name: \"a: b\"", StringComparison.Ordinal), "unexpected examples file: " + yaml);
        return Task.CompletedTask;
    }
}
