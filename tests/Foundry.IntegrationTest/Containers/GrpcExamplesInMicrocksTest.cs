using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Microcks.Testcontainers;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The examples of a gRPC service (E1.11), from their generation to the mock, against a real Microcks 1.16.0: Inès uploads the <c>.proto</c>
/// file, corrects the examples, rejects one, accepts the others and downloads the archive; Microcks imports its two files beside the contract and,
/// asked with <c>grpcurl</c>, answers with every one of the examples, whatever the fields of its message. The command line, from the file or from
/// Microcks, writes the same two files.
/// </summary>
public sealed class GrpcExamplesInMicrocksTest(FoundryHost host) : IClassFixture<FoundryHost>, IAsyncLifetime
{
    private const string Service = "acme.lab.v1.RefundService";
    private const string FileName = "refund-service.proto";
    private const string GrpcurlImage = "fullstorydev/grpcurl:v1.9.3-alpine";
    private const string Nominal = "nominal";
    private const string Rejected = "equivalence.partitions reason REASON_LOST";

    private const string Proto = """
        syntax = "proto3";
        package acme.lab.v1;
        import "google/protobuf/duration.proto";
        import "google/protobuf/empty.proto";
        import "google/protobuf/struct.proto";
        import "google/protobuf/timestamp.proto";
        import "google/protobuf/wrappers.proto";
        service RefundService {
          rpc CreateRefund (RefundRequest) returns (Refund);
          rpc ChargeBack (ChargeBackRequest) returns (Refund);
          rpc Convert (Forms) returns (Forms);
          rpc Ping (google.protobuf.Empty) returns (google.protobuf.Empty);
          rpc WatchRefunds (RefundRequest) returns (stream Refund);
          rpc Snake (SnakeRequest) returns (Refund);
          rpc Nested (NestedRequest) returns (Refund);
          rpc TwoEnums (TwoEnumsRequest) returns (Refund);
          rpc EnumAndBoolean (EnumAndBooleanRequest) returns (Refund);
          rpc Tell (RefundRequest) returns (google.protobuf.StringValue);
        }
        message SnakeRequest { string payment_id = 1; Reason refund_reason = 2; Channel other = 3 [json_name = "ref"]; }
        message NestedRequest { Line line = 1; message Line { Reason line_reason = 1; int32 rank = 2; } }
        message TwoEnumsRequest { Reason reason = 1; Channel channel = 2; }
        message EnumAndBooleanRequest { Reason reason = 1; bool partial = 2; int32 quantity = 3; }
        message RefundRequest { string payment_id = 1; Reason reason = 2; }
        message Refund { string refund_id = 1; Reason reason = 2; Channel channel = 3; int32 quantity = 4; }
        message ChargeBackRequest { Money amount = 1; Reason reason = 2; bool partial = 3; google.protobuf.Timestamp asked_at = 4; }
        message Money { int64 units = 1; Channel channel = 2; }
        enum Reason { REASON_UNSPECIFIED = 0; REASON_DAMAGED = 1; REASON_LOST = 2; }
        enum Channel { CHANNEL_UNSPECIFIED = 0; CHANNEL_DESK = 1; }
        message Forms {
          double d = 1; float f = 2; int32 i = 3; int64 l = 4; uint32 ui = 5; uint64 ul = 6; sint32 si = 7; sint64 sl = 8;
          fixed32 fi = 9; fixed64 fl = 10; sfixed32 sfi = 11; sfixed64 sfl = 12; bool b = 13;
          google.protobuf.Timestamp at = 14; google.protobuf.Duration delay = 15; google.protobuf.Struct details = 16;
          google.protobuf.Int64Value total = 17; google.protobuf.DoubleValue rate = 18; google.protobuf.BoolValue ok = 19;
          repeated Money amounts = 20; map<string, int32> labels = 21; Forms again = 22;
          oneof choice { int32 card = 23; string wallet = 24; }
          int32 renamed_one = 25 [json_name = "ref"]; google.protobuf.Empty nothing = 26; repeated Reason reasons = 27;
        }
        """;

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-grpc-examples-").FullName;
    private MicrocksContainer? microcks;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private MicrocksContainer Microcks => microcks ?? throw new InvalidOperationException("Microcks is not started.");

    public async ValueTask InitializeAsync()
    {
        microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .Build();
        await microcks.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await (microcks?.DisposeAsync() ?? ValueTask.CompletedTask);
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public async Task Microcks_imports_the_file_Ines_delivers_and_answers_each_of_its_examples()
    {
        var file = Path.Combine(directory, FileName);
        await File.WriteAllTextAsync(file, Proto, Token);

        var proposal = await GenerateAsync();
        Assert.Equal("GRPC", proposal.GetProperty("protocol").GetString());
        Assert.Empty(proposal.GetProperty("notices").EnumerateArray());
        Assert.Equal([("WatchRefunds", "stream-not-generated"), ("Tell", "message-without-fields")], proposal.GetProperty("uncovered").EnumerateArray()
            .Select(gap => (gap.GetProperty("operation").GetString(), gap.GetProperty("reason").GetString())).Where(gap => gap.Item2 != "no-constraint"));
        var written = await ByTheCommandLineAsync(file);
        Assert.Equal(
            [await File.ReadAllTextAsync(written.Examples, Token), await File.ReadAllTextAsync(written.Metadata, Token)],
            proposal.GetProperty("files").EnumerateArray().Select(held => held.GetProperty("content").GetString()));

        Microcks.ImportAsMainArtifact(file);
        await using var shell = new ContainerBuilder(GrpcurlImage).WithEntrypoint("/bin/sh", "-c", "sleep 600").Build();
        await shell.StartAsync(Token);

        // The files the screen delivers, alone: each example answers its own quantity, so that no other is taken for it.
        var delivered = await ReviewedAsync(proposal);
        Microcks.ImportAsSecondaryArtifact(delivered.Examples);
        Microcks.ImportAsSecondaryArtifact(delivered.Metadata);
        var examples = await ExamplesOfAsync(delivered.Examples);
        Assert.Equal(["CreateRefund", "ChargeBack", "Convert", "Ping", "Snake", "Nested", "TwoEnums", "EnumAndBoolean"], examples.Select(example => example.Operation).Distinct());
        Assert.Equal([Nominal, "equivalence.partitions reason REASON_UNSPECIFIED"], examples.Where(example => example.Operation == "CreateRefund").Select(example => example.Name));
        var refunds = examples.Where(example => example.Response["quantity"] is not null).ToList();
        Assert.Equal(refunds.Count, refunds.Select(example => example.Response["quantity"]!.GetValue<int>()).Distinct().Count());
        Assert.Contains(refunds, example => example.Operation == "EnumAndBoolean" && example.Name == Rejected && example.Request["quantity"]!.GetValue<int>() == 0);
        await AnswersEachAsync(shell, examples);

        // Read again from Microcks, the service gives the same files.
        var held = await ByTheCommandLineAsync("microcks:" + Service + ":v1");
        Assert.Equal(await File.ReadAllTextAsync(written.Examples, Token), await File.ReadAllTextAsync(held.Examples, Token));
        Assert.Equal(await File.ReadAllTextAsync(written.Metadata, Token), await File.ReadAllTextAsync(held.Metadata, Token));
    }

    private async Task AnswersEachAsync(IContainer shell, IReadOnlyList<DeliveredExample> examples)
    {
        List<string> wrong = [];
        foreach (var example in examples)
        {
            var ran = await shell.ExecAsync(["grpcurl", "-plaintext", "-d", example.Request.ToJsonString(), Microcks.IpAddress + ":9090", Service + "/" + example.Operation], Token);
            if (ran.ExitCode != 0 || !JsonNode.DeepEquals(OnTheWire(example.Response), OnTheWire(JsonNode.Parse(ran.Stdout)!)))
            {
                wrong.Add($"{example.Operation} {example.Name}: {example.Request.ToJsonString()} => {ran.Stdout} {ran.Stderr} instead of {example.Response.ToJsonString()}");
            }
        }

        Assert.True(wrong.Count == 0, string.Join('\n', wrong));
    }

    /// <summary>The message without the values protobuf does not send, those by default of their type.</summary>
    private static JsonNode? OnTheWire(JsonNode? message) => message switch
    {
        JsonObject members => new JsonObject(members.Select(member => KeyValuePair.Create(member.Key, OnTheWire(member.Value))).Where(member => !IsByDefault(member.Value))),
        JsonArray elements => new JsonArray([.. elements.Select(OnTheWire)]),
        _ => message?.DeepClone(),
    };

    private static bool IsByDefault(JsonNode? value) =>
        value is null or JsonArray { Count: 0 } or JsonObject { Count: 0 } || value.ToJsonString() is "false" or "0" || value.ToJsonString().EndsWith("_UNSPECIFIED\"", StringComparison.Ordinal);

    private async Task<JsonElement> GenerateAsync()
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(Proto)), "contract", FileName } };
        return await SendAsync(HttpMethod.Post, "/api/proposals", form, HttpStatusCode.Created);
    }

    /// <summary>The files of the ZIP archive, once each refund answers a quantity of its own, a request holds a value protobuf does not send, one example is rejected and the others are accepted.</summary>
    private async Task<(string Examples, string Metadata)> ReviewedAsync(JsonElement proposal)
    {
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        await SendAsync(HttpMethod.Post, route + "/items/reject", JsonContent.Create(new { operation = "CreateRefund", itemName = Rejected, reason = "unlikely" }));
        await SendAsync(HttpMethod.Post, route + "/items/correct", JsonContent.Create(new { operation = "EnumAndBoolean", itemName = Rejected, path = "request.body.quantity", value = "0" }));
        foreach (var (rank, item) in proposal.GetProperty("items").EnumerateArray().Index())
        {
            var (operation, itemName) = (item.GetProperty("operation").GetString(), item.GetProperty("itemName").GetString());
            if ((operation, itemName) == ("CreateRefund", Rejected))
            {
                continue;
            }

            if (operation is not ("Convert" or "Ping"))
            {
                await SendAsync(HttpMethod.Post, route + "/items/correct", JsonContent.Create(new { operation, itemName, path = "response.body.quantity", value = $"{rank + 1}" }));
            }

            await SendAsync(HttpMethod.Post, route + "/items/accept", JsonContent.Create(new { operation, itemName }));
        }

        await SendAsync(HttpMethod.Post, route + "/approval", null);
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, route + "/archive");
        using var answer = await client.SendAsync(request, Token);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        await using var archive = new ZipArchive(await answer.Content.ReadAsStreamAsync(Token));
        Assert.Equal(2, archive.Entries.Count);
        await archive.ExtractToDirectoryAsync(directory, Token);
        return FilesOf(Path.Combine(directory, "examples"));
    }

    private async Task<JsonElement> SendAsync(HttpMethod method, string route, HttpContent? content, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route);
        request.Content = content;
        using var answer = await client.SendAsync(request, Token);
        var text = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.StatusCode == expected, route + ": " + answer.StatusCode + " " + text);
        return JsonDocument.Parse(text).RootElement;
    }

    /// <summary>The examples and the dispatchers the command line writes for the team space of the host.</summary>
    private async Task<(string Examples, string Metadata)> ByTheCommandLineAsync(string contract)
    {
        var output = Path.Combine(directory, Guid.NewGuid().ToString("N"));
        var run = await CliRun.Of(["generate", "--contract", contract, "--microcks-url", Microcks.GetHttpEndpoint().ToString(),
            "--team-space", SharedInfrastructure.Simulation("team-spaces/payments-team"), "--output-directory", output]);
        Assert.True(run.ExitCode == 0, run.Described);
        return FilesOf(output);
    }

    private static (string Examples, string Metadata) FilesOf(string written)
    {
        var files = Directory.GetFiles(written, "*", SearchOption.AllDirectories);
        return (files.Single(path => path.EndsWith(".examples.yaml", StringComparison.Ordinal)), files.Single(path => path.EndsWith(".metadata.yaml", StringComparison.Ordinal)));
    }

    private sealed record DeliveredExample(string Operation, string Name, JsonNode Request, JsonNode Response);

    private static async Task<List<DeliveredExample>> ExamplesOfAsync(string file)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(await File.ReadAllTextAsync(file, Token)));
        return [.. ((YamlMappingNode)stream.Documents[0].RootNode["operations"]).Children.SelectMany(operation => ((YamlMappingNode)operation.Value).Children.Select(example =>
            new DeliveredExample(operation.Key.ToString(), example.Key.ToString(), Json(example.Value["request"]["body"]), Json(example.Value["response"]["body"]))))];
    }

    private static JsonNode Json(YamlNode node) => node switch
    {
        YamlMappingNode members => new JsonObject(members.Children.Select(member => KeyValuePair.Create(member.Key.ToString(), Value(member.Value)))),
        YamlSequenceNode elements => new JsonArray([.. elements.Children.Select(Value)]),
        _ => Value(node)!,
    };

    private static JsonNode? Value(YamlNode node) => node switch
    {
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain, Value: "null" or "true" or "false" } literal => JsonNode.Parse(literal.Value),
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain } plain when double.TryParse(plain.Value, System.Globalization.CultureInfo.InvariantCulture, out _) => JsonNode.Parse(plain.Value!),
        YamlScalarNode text => JsonValue.Create(text.Value),
        _ => Json(node),
    };
}
