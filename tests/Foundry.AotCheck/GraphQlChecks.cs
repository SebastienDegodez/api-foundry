using System.Security.Claims;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Security;

namespace Foundry.AotCheck;

/// <summary>GraphQL-Parser, read natively up to the call a person copies and the examples generated: the schema of the sample, kept in files as a pass keeps it, then one nested too deep, refused.</summary>
internal static class GraphQlChecks
{
    private const int Hostile = 1_000_000;
    private const string Sample = "samples/docker-compose/contracts/claims-graph-1.0.0.graphql";
    private const string Operation = "QUERY claim";
    private static readonly ApiIdentity Claims = ApiIdentity.Of("claims-graph", "1.0.0");

    public static async Task ReadAndCall(string root)
    {
        var reader = new GraphQlSchemaDescriptions();
        var schema = PublishedGraphQl.Of(reader.Schema(Repository.Read(root, Sample)));
        var call = (await PageAsync(schema)).Detail?.Call ?? throw new InvalidOperationException("no call");
        Assert.That(call.Query.StartsWith("query claim($number: String) {\n  claim(number: $number) {\n    number\n    status\n", StringComparison.Ordinal), "unexpected query: " + call.Query);
        Assert.That(call.Variables == "{\n  \"number\": \"CLM-2026-0001\"\n}", "unexpected variables: " + call.Variables);
        CopyAnExample();
        await GenerateAsync(new ContractDocument("claims-graph-1.0.0.graphql", Repository.Read(root, Sample)));
        Assert.That(IsRefused(reader, "type Query { film(ids: " + new string('[', Hostile)), "a schema nested too deep is read");
    }

    /// <summary>The examples of the schema: read, designed, written, then judged against it, as delivered and once the mock would answer another call.</summary>
    private static async Task GenerateAsync(ContractDocument schema)
    {
        var contract = await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(schema, CheckToken.Token);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource());
        var written = await new YamlApiExamplesWriter().WriteAsync(contract.Api, ExampleDesigner.Standard().Design(contract, resolution).Examples, CheckToken.Token);
        Assert.That(written.Contains("\n  claim:\n    nominal:", StringComparison.Ordinal) && written.Contains("number: CLM-2026-0001", StringComparison.Ordinal), "the examples of the schema are not written: " + written);
        Assert.That(Deliverable(written), "the examples of the schema failed the checks");
        Assert.That(!Deliverable(written.Replace("number: CLM-2026-0001", "number: \"{{ now() }}\"", StringComparison.Ordinal)), "an example the mock evaluates passed the checks");

        bool Deliverable(string examples) => new ParsedDeliveryChecks().Check(new DeliveryCandidate(
            new DeliveryContent(
                new ProposedContent(new ProposalSubject(contract.Api, new FileStem("claims-graph-1.0.0")), new ProposedFiles([new ProposedFile("examples/claims-graph-1.0.0.examples.yaml", examples)]), new CoverageReport([])),
                new PullRequestText("title", "")),
            new SourceContract(schema.Name, schema.Content))).Deliverable();
    }

    /// <summary>The page of the operation, read by the use case of the portal from the files a pass writes.</summary>
    private static async Task<GraphQlOperationViewModel> PageAsync(CatalogueGraphQl schema)
    {
        var directory = Directory.CreateTempSubdirectory("foundry-graphql-aot-").FullName;
        try
        {
            var pass = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
            var (catalogue, operations) = (new FileCatalogueStore(directory), new FileApiOperationsStore(directory));
            var served = new CatalogueEntry(new ServedApi(Claims, new ApiProtocol("GRAPHQL")), new ApiImport(ApiOwner.Of([new TeamSpaceId("claims-team")]), new ImportDate(pass)));
            await catalogue.WriteAsync(InternalCatalogue.Of([served], pass), CheckToken.Token);
            await operations.WriteAsync(
                Claims, new CatalogueOperationDescription([new CatalogueOperation(Operation, null, null, [])]) { GraphQl = schema }, new OperationsTraffic(pass, []), [], CheckToken.Token);
            var person = new ClaimsUserAuthorization(() => new ClaimsPrincipal(new ClaimsIdentity("aot-check")), "foundry-admins", () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of([]), []));
            return await new ReadGraphQlOperationUseCase(catalogue, operations, operations, null, person).HandleAsync(new ReadGraphQlOperationQuery(Claims.Name, Operation), CheckToken.Token);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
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
