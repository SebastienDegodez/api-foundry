using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Microcks.Testcontainers;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The examples of the messages of an AsyncAPI contract (E1.11, EP-001-S24), from their generation to the mock, against a real Microcks 1.16.0 and
/// the component that sends its messages, over WebSocket and over NATS (Microcks sends no header over WebSocket): Inès uploads the contract, corrects an example, rejects one, accepts the others, and
/// downloads the APIExamples file; Microcks imports it beside the contract, attaches each example to its operation and sends the messages, and
/// them alone, on the channel. The command line gives, from the file or from Microcks, the file of the screen byte for byte. Each contract is
/// played in the second and in the third version of AsyncAPI, whose operations Microcks names apart.
/// </summary>
public sealed class EventExamplesInMicrocksTest(FoundryHost host) : IClassFixture<FoundryHost>, IAsyncLifetime
{
    private const string MinionImage = "microcks/microcks-uber-async-minion:1.16.0";
    private const int MinionPort = 8081;
    private const string NatsImage = "nats:2.11-alpine";
    private const int NatsPort = 4222;
    private const string Nominal = "OrderCreated nominal";
    private const string Largest = "OrderCreated boundary.values amount 1000";

    private const string Message = """
              OrderCreated:
                headers:
                  type: object
                  required: [correlationId, Content-Type]
                  properties: {correlationId: {type: string, format: uuid}, Content-Type: {type: string, enum: [application/json]}}
                payload:
                  type: object
                  required: [orderId, amount, channel]
                  properties:
                    orderId: {type: string, pattern: '^ORD-[0-9]{6}$'}
                    amount: {type: integer, minimum: 1, maximum: 1000}
                    channel: {type: string, example: web}
        """;

    private const string Second = """
        asyncapi: 2.6.0
        info: {title: orders-events, version: 2.0.0}
        defaultContentType: application/json
        channels:
          orders/created:
            bindings: {ws: {method: GET}}
            subscribe: {bindings: {nats: {queue: orders}}, message: {$ref: '#/components/messages/OrderCreated'}}
        components:
          messages:

        """ + Message;

    private const string Third = """
        asyncapi: 3.0.0
        info: {title: orders-events, version: 3.0.0}
        defaultContentType: application/json
        channels:
          created:
            address: orders/created
            messages: {OrderCreated: {$ref: '#/components/messages/OrderCreated'}}
            bindings: {ws: {method: GET}}
        operations:
          sendOrderCreated: {action: send, channel: {$ref: '#/channels/created'}, bindings: {nats: {queue: orders}}}
        components:
          messages:

        """ + Message;

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-event-examples-").FullName;
    private readonly INetwork network = new NetworkBuilder().Build();
    private MicrocksContainer? microcks;
    private IContainer? nats;
    private IContainer? minion;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private MicrocksContainer Microcks => microcks ?? throw new InvalidOperationException("Microcks is not started.");

    private IContainer Nats => nats ?? throw new InvalidOperationException("NATS is not started.");

    private IContainer Minion => minion ?? throw new InvalidOperationException("The component that sends the messages is not started.");

    public async ValueTask InitializeAsync()
    {
        microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
            .WithNetwork(network)
            .WithNetworkAliases("microcks")
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .WithEnvironment("ASYNC_MINION_URL", "http://minion:8081")
            .Build();
        await microcks.StartAsync(Token);
        nats = new ContainerBuilder(NatsImage)
            .WithNetwork(network)
            .WithNetworkAliases("nats")
            .WithPortBinding(NatsPort, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server is ready"))
            .Build();
        await nats.StartAsync(Token);
        minion = new ContainerBuilder(MinionImage)
            .WithNetwork(network)
            .WithNetworkAliases("minion")
            .WithEnvironment("MICROCKS_HOST_PORT", "microcks:8080")
            .WithEnvironment("ASYNC_PROTOCOLS", ",NATS")
            .WithEnvironment("NATS_SERVER", $"nats:{NatsPort}")
            .WithPortBinding(MinionPort, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("started in"))
            .Build();
        await minion.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await (minion?.DisposeAsync() ?? ValueTask.CompletedTask);
        await (nats?.DisposeAsync() ?? ValueTask.CompletedTask);
        await (microcks?.DisposeAsync() ?? ValueTask.CompletedTask);
        await network.DisposeAsync();
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData(Second, "2.0.0", "SUBSCRIBE orders/created", "orders/created")]
    [InlineData(Third, "3.0.0", "SEND sendOrderCreated", "sendOrderCreated")]
    public async Task Microcks_imports_the_file_Ines_delivers_and_sends_its_messages_on_the_channel(string contract, string version, string operation, string channel)
    {
        var file = Path.Combine(directory, $"orders-events-{version}.yaml");
        await File.WriteAllTextAsync(file, contract, Token);

        var proposal = await GenerateAsync(contract);
        Assert.Equal(await ByTheCommandLineAsync(file, "file"), Assert.Single(proposal.GetProperty("files").EnumerateArray()).GetProperty("content").GetString());
        var delivered = await ReviewedAsync(proposal, operation);

        Microcks.ImportAsMainArtifact(file);
        Assert.Equal(await ByTheCommandLineAsync("microcks:orders-events:" + version, "microcks"), await ByTheCommandLineAsync(file, "again"));
        Microcks.ImportAsSecondaryArtifact(delivered);

        var held = await new MicrocksRestExamples(Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous())
            .ExamplesOfAsync(ApiIdentity.Of("orders-events", version), Token);
        Assert.Equal([true, true, false], new[] { Nominal, "OrderCreated boundary.values amount 1", Largest }
            .Select(name => held.Holds(new ReviewItemKey(new OperationKey(operation), new ItemName(name)))));

        // Two rounds of the interval: what is heard is all that is sent, the example corrected and the one accepted, never the one rejected.
        var heard = await ListenAsync(version, channel, messages: 4);
        Assert.Equal([1, 250], heard.Select(message => message.GetProperty("amount").GetInt32()).Distinct().Order());
        Assert.All(heard, message => Assert.Matches("^ORD-[0-9]{6}$", message.GetProperty("orderId").GetString()));
        Assert.All(heard, message => Assert.Equal("web", message.GetProperty("channel").GetString()));

        // The headers are heard as the file delivers them, the one HTTP would keep for itself included.
        var headers = await HeadersHeardAsync();
        var correlation = Regex.Match(await File.ReadAllTextAsync(delivered, Token), "correlationId: \"?([^\"\\s]+)").Groups[1].Value;
        Assert.True(Guid.TryParse(correlation, out _), correlation);
        Assert.Contains("correlationId: " + correlation, headers);
        Assert.Contains("Content-Type: application/json", headers);
    }

    /// <summary>The proposal of the examples of an uploaded contract, as the screen asks it.</summary>
    private async Task<JsonElement> GenerateAsync(string contract)
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(contract)), "contract", "orders-events.yaml" } };
        return await SendAsync(HttpMethod.Post, "/api/proposals", form, HttpStatusCode.Created);
    }

    /// <summary>The APIExamples file of the ZIP archive, once the amount of the nominal is corrected, the largest one rejected and the others accepted.</summary>
    private async Task<string> ReviewedAsync(JsonElement proposal, string operation)
    {
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        await SendAsync(HttpMethod.Post, route + "/items/correct", JsonContent.Create(new { operation, itemName = Nominal, path = "eventMessage.payload.amount", value = "250" }));
        await SendAsync(HttpMethod.Post, route + "/items/reject", JsonContent.Create(new { operation, itemName = Largest, reason = "unlikely" }));
        foreach (var name in proposal.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("itemName").GetString()).Where(name => name != Largest))
        {
            await SendAsync(HttpMethod.Post, route + "/items/accept", JsonContent.Create(new { operation, itemName = name }));
        }

        await SendAsync(HttpMethod.Post, route + "/approval", null);
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, route + "/archive");
        using var answer = await client.SendAsync(request, Token);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        await using var archive = new ZipArchive(await answer.Content.ReadAsStreamAsync(Token));
        var entry = Assert.Single(archive.Entries);
        var path = Path.Combine(directory, entry.Name);
        await entry.ExtractToFileAsync(path, overwrite: true, Token);
        return path;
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

    /// <summary>The examples file the command line writes for the team space of the host.</summary>
    private async Task<string> ByTheCommandLineAsync(string contract, string name)
    {
        var output = Path.Combine(directory, name + Guid.NewGuid().ToString("N"));
        var run = await CliRun.Of("generate", "--contract", contract, "--microcks-url", Microcks.GetHttpEndpoint().ToString(),
            "--team-space", SharedInfrastructure.Simulation("team-spaces/payments-team"), "--output-directory", output);
        Assert.True(run.ExitCode == 0, run.Described);
        return await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(output, "*", SearchOption.AllDirectories)), Token);
    }

    /// <summary>The first messages heard on the channel of the mock.</summary>
    private async Task<List<JsonElement>> ListenAsync(string version, string channel, int messages)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(new Uri($"ws://{Minion.Hostname}:{Minion.GetMappedPublicPort(MinionPort)}/api/ws/orders-events/{version}/{channel}"), limit.Token);
        var heard = new List<JsonElement>();
        var buffer = new byte[64 * 1024];
        while (heard.Count < messages)
        {
            var received = await socket.ReceiveAsync(buffer, limit.Token);
            Assert.True(received.EndOfMessage);
            heard.Add(JsonDocument.Parse(Encoding.UTF8.GetString(buffer, 0, received.Count)).RootElement);
        }

        return heard;
    }

    /// <summary>The headers of the first message heard on NATS, whatever its subject, one <c>name: value</c> each: its protocol is text lines, and Microcks writes each value in Base64.</summary>
    private async Task<string[]> HeadersHeardAsync()
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        using var client = new TcpClient();
        await client.ConnectAsync(Nats.Hostname, Nats.GetMappedPublicPort(NatsPort), limit.Token);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        await stream.WriteAsync("CONNECT {\"verbose\":false,\"headers\":true,\"no_responders\":false}\r\nSUB > 1\r\n"u8.ToArray(), limit.Token);
        while (await reader.ReadLineAsync(limit.Token) is { } line)
        {
            if (line.StartsWith("NATS/1.0", StringComparison.Ordinal))
            {
                return await HeaderLinesAsync(reader, limit.Token);
            }
        }

        throw new InvalidOperationException("NATS closed the connection before any message.");
    }

    private static async Task<string[]> HeaderLinesAsync(StreamReader reader, CancellationToken cancellation)
    {
        var lines = new List<string>();
        while (await reader.ReadLineAsync(cancellation) is { Length: > 0 } line)
        {
            var separator = line.IndexOf(':', StringComparison.Ordinal);
            lines.Add(line[..separator] + ": " + Encoding.UTF8.GetString(Convert.FromBase64String(line[(separator + 1)..].Trim())));
        }

        return [.. lines];
    }
}
