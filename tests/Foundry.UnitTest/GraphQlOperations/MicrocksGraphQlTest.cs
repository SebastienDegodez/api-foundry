using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.GraphQlOperations;

/// <summary>What Foundry reads of a GraphQL API in the answers of Microcks, taken from a real one (1.16.0).</summary>
public sealed class MicrocksGraphQlTest
{
    private const string Service = """
        {"service":{"id":"66 a","name":"films graph","version":"1.0.0","type":"GRAPHQL","operations":[
          {"name":"film","method":"QUERY"},{"name":"film","method":"MUTATION"},{"name":"","method":"QUERY"},{"name":"nothing"}]},"messagesMap":{}}
        """;

    private static readonly ApiIdentity Films = ApiIdentity.Of("films graph", "1.0.0");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Each_operation_is_named_by_its_verb_then_its_name()
    {
        using var microcks = new Answers(Service, "[]");

        Assert.Equal(["QUERY film", "MUTATION film"], await microcks.Reader.GraphQlOperationsOfAsync(Films, Stop));
        Assert.Equal(["QUERY film", "MUTATION film"], (await microcks.Reader.GraphQlMocksOfAsync(Films, Stop))!.Select(mock => mock.Operation));
    }

    /// <summary>An answer of 20 MB with its messages is not asked again for the operations nor for the schema.</summary>
    [Fact]
    public async Task The_messages_are_asked_for_the_examples_alone()
    {
        using var microcks = new Answers(Service, "[]");

        await microcks.Reader.GraphQlOperationsOfAsync(Films, Stop);
        await microcks.Reader.GraphQlSchemaOfAsync(Films, Stop);
        Assert.Equal(0, microcks.MessagesAsked);
        await microcks.Reader.GraphQlMocksOfAsync(Films, Stop);
        Assert.Equal(1, microcks.MessagesAsked);
    }

    [Theory]
    [InlineData("""[{"type":"OPEN_API_SPEC","name":"a.yaml","content":"no"},{"type":"GRAPHQL_SCHEMA","name":"b","content":"second"},{"type":"GRAPHQL_SCHEMA","name":"c","content":"main","mainArtifact":true}]""", "main")]
    [InlineData("""[{"type":"GRAPHQL_SCHEMA","name":"b","content":"alone"}]""", "alone")]
    [InlineData("""[{"type":"OPEN_API_SPEC","name":"a.yaml","content":"no"}]""", null)]
    public async Task The_schema_is_the_main_one_Microcks_holds(string resources, string? content)
    {
        using var microcks = new Answers(Service, resources);

        Assert.Equal(content, (await microcks.Reader.GraphQlSchemaOfAsync(Films, Stop))?.Content);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{"service":{"id":"66 a","type":"REST","operations":[{"name":"GET /films","method":"GET"}]},"messagesMap":{}}""")]
    public async Task An_API_Microcks_does_not_serve_as_GraphQL_has_neither(string? service)
    {
        using var microcks = new Answers(service, """[{"type":"GRAPHQL_SCHEMA","name":"b","content":"alone"}]""");

        Assert.Empty(await microcks.Reader.GraphQlOperationsOfAsync(Films, Stop));
        Assert.Null(await microcks.Reader.GraphQlSchemaOfAsync(Films, Stop));
        Assert.Null(await microcks.Reader.GraphQlMocksOfAsync(Films, Stop));
    }

    [Fact]
    public async Task Without_Microcks_nothing_is_read()
    {
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await new NoMicrocks().GraphQlOperationsOfAsync(Films, Stop));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await new NoMicrocks().GraphQlSchemaOfAsync(Films, Stop));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await new NoMicrocks().GraphQlMocksOfAsync(Films, Stop));
    }

    /// <summary>A Microcks that gives this service, <c>404 Not Found</c> when it is none, and these resources.</summary>
    private sealed class Answers : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Func<string, string?> given;

        public Answers(string? service, string resources)
        {
            given = path => path switch
            {
                "/api/services/films%20graph%3A1.0.0?messages=true" => service,
                "/api/services/films%20graph%3A1.0.0?messages=false" => service is null ? null : JsonNode.Parse(service)!["service"]!.ToJsonString(),
                "/api/resources/service/66%20a" => resources,
                _ => null,
            };
            Reader = new MicrocksRestGraphQl(new MicrocksReads(Listen(), TimeSpan.FromSeconds(30), MicrocksServiceAccount.Anonymous()));
            _ = AnswerAsync();
        }

        public MicrocksRestGraphQl Reader { get; }

        /// <summary>How many times the messages were asked for.</summary>
        public int MessagesAsked { get; private set; }

        public void Dispose() => listener.Close();

        private Uri Listen()
        {
            for (var attempt = 1; ; attempt++)
            {
                using var probe = new TcpListener(IPAddress.Loopback, 0);
                probe.Start();
                var address = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/";
                probe.Stop();
                listener.Prefixes.Add(address);
                try
                {
                    listener.Start();
                    return new Uri(address);
                }
                catch (HttpListenerException) when (attempt < 5)
                {
                    listener.Prefixes.Remove(address);
                }
            }
        }

        private async Task AnswerAsync()
        {
            try
            {
                while (true)
                {
                    var context = await listener.GetContextAsync();
                    var body = given(context.Request.RawUrl!);
                    MessagesAsked += context.Request.RawUrl!.EndsWith("messages=true", StringComparison.Ordinal) ? 1 : 0;
                    context.Response.StatusCode = body is null ? 404 : 200;
                    context.Response.ContentType = "application/json";
                    context.Response.Close(Encoding.UTF8.GetBytes(body ?? string.Empty), willBlock: true);
                }
            }
            catch (Exception stopped) when (stopped is HttpListenerException or InvalidOperationException)
            {
                // The test is over.
            }
        }
    }
}
