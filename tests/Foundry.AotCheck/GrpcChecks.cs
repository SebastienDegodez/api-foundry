using System.Security.Claims;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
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
using Foundry.Toolkit.JsonTrees;

namespace Foundry.AotCheck;

/// <summary>Google.Protobuf, read natively from the descriptor a real Microcks keeps up to the commands a person copies, those of its examples included, kept in files as a pass keeps it, then two descriptors refused, two versions of a service compared, and the examples of one generated from its file.</summary>
internal static class GrpcChecks
{
    private const string Contract = "tests/Resources/reference/api-catalogue/refund-service-v1";

    /// <summary>What Microcks holds of its examples: one a client sends and the mock answers with, one no client sends.</summary>
    private const string Held = """
        {"service":{"operations":[{"name":"CreateRefund"}]},"messagesMap":{"CreateRefund":[
          {"name":"done","request":{"content":"{\"payment_id\":\"l'un\",\"amount\":{\"units\":\"5\"}}"},"response":{"content":"{\"refund_id\":\"REF-1\"}"}},
          {"name":"lost","request":{"content":"{\"payment\":1}"},"response":{"content":"{}"}}]}}
        """;

    private static readonly ApiIdentity Refunds = ApiIdentity.Of("acme.payments.v1.RefundService", "v1");

    public static async Task ReadAndCall(string root)
    {
        var reader = new GrpcDescriptions();
        var descriptor = Repository.Read(root, Contract + ".descriptor.txt").Trim();
        var source = new GrpcContractSource(Refunds.Name.Value, descriptor, [Repository.Read(root, Contract + ".proto")]);
        var page = await PageAsync(PublishedGrpc.Of(reader.Service(source)) with { Mocks = PublishedGrpcMocks.Of(MicrocksGrpcMocks.Of(JsonTree.Read(Held), Refunds.Name.Value, descriptor)) });
        var detail = page.Detail ?? throw new InvalidOperationException("the method is not read");
        Assert.That(detail.Description == "Refunds a payment", "unexpected description: " + detail.Description);
        Assert.That(detail.Enumerations.Count == 1, "the enumeration of the answer is not described");
        var command = detail.Call?.Command ?? throw new InvalidOperationException("no command");
        Assert.That(
            command.StartsWith("grpcurl ", StringComparison.Ordinal) && !command.Contains("-plaintext", StringComparison.Ordinal) && command.EndsWith("'mocks.acme.test:9090' 'acme.payments.v1.RefundService/CreateRefund'", StringComparison.Ordinal),
            "unexpected command: " + command);
        var examples = page.Mock?.Examples ?? throw new InvalidOperationException("no example");
        Assert.That(examples is [{ Answered: GrpcAnswered.Itself }, { Answered: GrpcAnswered.Unsent, Command: null }], "unexpected answers of the mock");
        Assert.That(examples[0].Command?.Contains("-d '{\"payment_id\":\"l'\\''un\",\"amount\":{\"units\":\"5\"}}'", StringComparison.Ordinal) == true, "unexpected command of an example: " + examples[0].Command);
        Assert.That(IsRefused(reader, source with { Descriptor = "bm90IGEgZGVzY3JpcHRvcg==" }), "a text that is no descriptor is read");
        Assert.That(IsRefused(reader, source with { Descriptor = NestedTooDeep(source.Descriptor) }), "messages nested too deep are read");
        await CompareAsync(root);
        await GenerateAsync();
    }

    /// <summary>The same files with a field under another number, compared through the readers of the host.</summary>
    private static async Task CompareAsync(string root)
    {
        var proto = Repository.Read(root, "tests/Resources/reference/grpc-changes/refund.proto");
        var imported = Repository.Read(root, "tests/Resources/reference/grpc-changes/money.proto");
        string Of(string text) => new GrpcContractText(Refunds.Name.Value, [text, imported]).Text();
        var compared = await new ContractCompatibilities(new GrpcContractShapes())
            .ClassifyAsync(Of(proto), Of(proto.Replace("Money amount = 2;", "Money amount = 6;", StringComparison.Ordinal)), CheckToken.Token);
        Assert.That(compared.Changes.Single() is { Kind: "renumbered", Value: "2 → 6", Verdict: "breaking" }, "the number of a field that changes is not told as breaking");
    }

    /// <summary>The examples of a service: read, designed, written, then judged against it, as delivered and once the mock would refuse one.</summary>
    private static async Task GenerateAsync()
    {
        var service = new ContractDocument("refunds.proto", """
            syntax = "proto3"; package acme.v1;
            enum Reason { UNKNOWN = 0; LOST = 1; }
            message Refund { Reason reason = 1; int64 cents = 2; oneof by { bool card = 3; bool cash = 4; } }
            service Refunds { rpc Create (Refund) returns (Refund); rpc Watch (Refund) returns (stream Refund); }
            """);
        var contract = await new GeneratedContractReader(new OpenApiContractReader()).ExampleContractAsync(service, CheckToken.Token);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource());
        var written = await new YamlApiExamplesWriter().WriteAsync(contract.Api, ExampleDesigner.Standard().Design(contract, resolution).Examples, CheckToken.Token);
        Assert.That(written.Contains("\n  Create:\n    nominal:", StringComparison.Ordinal) && written.Contains("reason: UNKNOWN", StringComparison.Ordinal), "the examples of the service are not written: " + written);
        Assert.That(Flagged(written) == 0, "the examples of the service failed the checks");
        Assert.That(Flagged(written.Replace("reason: UNKNOWN", "reason: STOLEN", StringComparison.Ordinal)) > 0, "a value the enumeration does not hold passed the checks");

        int Flagged(string examples) => new ParsedDeliveryChecks().Check(new DeliveryCandidate(
            new DeliveryContent(
                new ProposedContent(new ProposalSubject(contract.Api, new FileStem("refunds-v1")), new ProposedFiles([new ProposedFile("examples/refunds-v1.examples.yaml", examples)]), new CoverageReport([])),
                new PullRequestText("title", "")),
            new SourceContract(service.Name, service.Content))).Results().Sum(result => result.Findings.Count);
    }

    /// <summary>The page of the method, read by the use case of the portal from the files a pass writes.</summary>
    private static async Task<GrpcMethodViewModel> PageAsync(CatalogueGrpc contract)
    {
        var directory = Directory.CreateTempSubdirectory("foundry-grpc-aot-").FullName;
        try
        {
            var pass = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
            var (catalogue, operations) = (new FileCatalogueStore(directory), new FileApiOperationsStore(directory));
            var served = new CatalogueEntry(new ServedApi(Refunds, new ApiProtocol("GRPC")), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(pass)));
            await catalogue.WriteAsync(InternalCatalogue.Of([served], pass), CheckToken.Token);
            await operations.WriteAsync(
                Refunds, new CatalogueOperationDescription([new CatalogueOperation("CreateRefund", null, null, [])]) { Grpc = contract }, new OperationsTraffic(pass, []), [], CheckToken.Token);
            var person = new ClaimsUserAuthorization(() => new ClaimsPrincipal(new ClaimsIdentity("aot-check")), "foundry-admins", () => PartnerCompanies.None, () => InstanceRights.Of(InstanceRoles.Of([]), []));
            return await new ReadGrpcMethodUseCase(catalogue, operations, operations, new MicrocksAddresses(null, GrpcMockAddress.Given("https://mocks.acme.test:9090")), person).HandleAsync(new ReadGrpcMethodQuery(Refunds.Name, "CreateRefund"), CheckToken.Token);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>This descriptor and one more file, whose messages are declared one inside the other, a thousand deep: the bytes protobuf gives them.</summary>
    private static string NestedTooDeep(string descriptor)
    {
        byte[] bytes = [];
        for (var depth = 0; depth < 1_000; depth++)
        {
            bytes = Holding(depth == 999 ? (byte)0x22 : (byte)0x1A, bytes);
        }

        return Convert.ToBase64String([.. Convert.FromBase64String(descriptor), .. Holding(0x0A, bytes)]);
    }

    /// <summary>These bytes, as the field of this tag: its length on seven bits at a time.</summary>
    private static byte[] Holding(byte tag, byte[] held)
    {
        List<byte> length = [];
        for (var rest = held.Length; rest > 0 || length.Count == 0; rest >>= 7)
        {
            length.Add((byte)((rest & 0x7F) | (rest > 0x7F ? 0x80 : 0)));
        }

        return [tag, .. length, .. held];
    }

    private static bool IsRefused(GrpcDescriptions reader, GrpcContractSource source)
    {
        try
        {
            reader.Service(source);
            return false;
        }
        catch (ContractNotReadableException)
        {
            return true;
        }
    }
}
