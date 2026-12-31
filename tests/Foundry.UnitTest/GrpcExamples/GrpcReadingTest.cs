using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.GrpcExamples;

/// <summary>What the methods of a service are designed from when Microcks holds its files, and those they import.</summary>
public sealed class GrpcReadingTest
{
    private const string Timestamp = "syntax = \"proto3\"; package google.protobuf; message Timestamp { int64 seconds = 1; int32 nanos = 2; }";

    private const string Two = """
        syntax = "proto3"; package acme.v1;
        import "google/protobuf/timestamp.proto";
        service First { rpc A (Held) returns (Held); }
        service Second { rpc B (Held) returns (Held); rpc C (google.protobuf.Timestamp) returns (.google.protobuf.Any); }
        message Held { .google.protobuf.Timestamp at = 1; Inner inner = 2; message Inner { bool ok = 1; } }
        """;

    private static readonly GeneratedContractReader Reader = new(new OpenApiContractReader());

    [Fact]
    public async Task The_service_Microcks_names_is_read_among_those_of_its_file()
    {
        var contract = await ReadAsync("acme.v1.Second");

        Assert.Equal((ApiIdentity.Of("acme.v1.Second", "acme.v1"), 2), (contract.Api, contract.OperationKeys().Count));
        Assert.Equal(["B", "C"], contract.OperationKeys().Select(key => key.Value));
    }

    // Google writes a date as a text, whatever the fields its own file declares.
    [Fact]
    public async Task A_type_of_Google_is_no_message_even_when_its_file_is_held() =>
        Assert.Equal(["at", "inner", "ok"], (await ReadAsync("acme.v1.First")).FieldNames().Distinct());

    // Microcks imports the service in proto3 alone, whose files may import some of proto2. A member of a choice is given there as in proto3.
    [Fact]
    public async Task A_required_field_of_an_imported_file_of_proto2_is_required()
    {
        const string Old = "syntax = \"proto2\"; package acme.old.v1; message Held { required string motto = 1; optional string other = 2; oneof by { string desk = 3; } }";
        const string New = "syntax = \"proto3\"; package acme.v1; service S { rpc A (acme.old.v1.Held) returns (acme.old.v1.Held); }";

        var contract = await Reader.ExampleContractAsync(new ContractDocument("s", new GrpcContractText("acme.v1.S", [New, Old]).Text()), TestContext.Current.CancellationToken);
        var designed = contract.Design(operation => new ExampleDesign(new ExampleSet([operation.NominalExample(ValueResolution.Of(new Seed("5"), ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource()))!]), [], []));

        Assert.Equal(["request.body.motto", "request.body.desk", "response.body.motto", "response.body.desk"], designed.Examples.Stream().Single().Values().Notes.Select(note => note.Path.Text));
    }

    // A .proto file writes no status: the report of a merge says so.
    [Fact]
    public async Task A_method_declares_no_status() => Assert.Empty((await ReadAsync("acme.v1.First")).DeclaredStatuses(new OperationKey("A")));

    [Fact]
    public async Task A_service_its_files_do_not_declare_is_refused() =>
        await Assert.ThrowsAsync<ContractNotSupportedException>(() => ReadAsync("acme.v1.Third"));

    private static Task<IExampleContract> ReadAsync(string service) =>
        Reader.ExampleContractAsync(new ContractDocument(service, new GrpcContractText(service, [Two, Timestamp]).Text()), TestContext.Current.CancellationToken).AsTask();
}
