using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Microcks;

namespace Foundry.AotCheck;

/// <summary>GraphQL-Parser, read natively up to the call a person copies: the schema of the sample, then one nested too deep, refused.</summary>
internal static class GraphQlChecks
{
    private const int Hostile = 1_000_000;

    public static Task ReadAndCall(string root)
    {
        var reader = new GraphQlSchemaDescriptions();
        var schema = PublishedGraphQl.Of(reader.Schema(Repository.Read(root, "samples/docker-compose/contracts/claims-graph-1.0.0.graphql"))).ToSchema();
        var operation = schema.Named("QUERY claim") ?? throw new InvalidOperationException("no query named claim");
        var call = GraphQlCall.Of(schema.Types, operation) ?? throw new InvalidOperationException("no call");
        Assert.That(call.Query.StartsWith("query claim($number: String) {\n  claim(number: $number) {\n    number\n    status\n", StringComparison.Ordinal), "unexpected query: " + call.Query);
        Assert.That(call.Variables() == "{\n  \"number\": \"CLM-2026-0001\"\n}", "unexpected variables: " + call.Variables());
        CopyAnExample();
        Assert.That(IsRefused(reader, "type Query { film(ids: " + new string('[', Hostile)), "a schema nested too deep is read");
        return Task.CompletedTask;
    }

    /// <summary>The example of a mock, read from what Microcks holds up to the command a person copies, its text quoted.</summary>
    private static void CopyAnExample()
    {
        var read = MicrocksGraphQlRequest.Of("""{"query":"query claim($number: String) { claim(number: $number) { number } }","variables":{"number":"l'un"}}""");
        Assert.That(read.Call?.Asks("QUERY", "claim") == true, "the call of the example is not read");
        var command = new GraphQlExampleCall(new(read.Query, new(read.Variables, read.OperationName)), GraphQlAnswered.Itself)
            .CurlTo(MockAddress.OfGraphQl(new Uri("https://microcks.acme.test"), ApiIdentity.Of("Claims graph", "1.0.0")));
        Assert.That(command?.EndsWith("\"variables\":{\"number\":\"l'\\''un\"}}'", StringComparison.Ordinal) == true, "unexpected command: " + command);
    }

    private static bool IsRefused(GraphQlSchemaDescriptions reader, string text)
    {
        try
        {
            reader.Schema(text);
            return false;
        }
        catch (ContractNotReadableException)
        {
            return true;
        }
    }
}
