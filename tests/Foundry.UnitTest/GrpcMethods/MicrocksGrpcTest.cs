using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.GrpcMethods;

/// <summary>What Foundry reads of a gRPC service in the answers of Microcks, taken from a real one (1.16.0).</summary>
public sealed class MicrocksGrpcTest
{
    private const string Service = """
        {"id":"66 a","name":"acme.v1.Things","version":"v1","type":"GRPC","xmlNS":"acme.v1","operations":[
          {"name":"Get","inputName":".acme.v1.Asked","outputName":".acme.v1.Given"},{"name":""},{"name":"Watch"}]}
        """;

    private static readonly ApiIdentity Things = ApiIdentity.Of("acme.v1.Things", "v1");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_file_of_the_service_is_the_one_without_path_and_the_others_are_those_it_imports()
    {
        using var microcks = new Answers(Service, """
            [{"type":"PROTOBUF_SCHEMA","path":"../common/money.proto","content":"money","mainArtifact":true},{"type":"PROTOBUF_SCHEMA","path":null,"content":"things","mainArtifact":true},
             {"type":"PROTOBUF_SCHEMA","path":"../common/empty.proto","content":""},{"type":"PROTOBUF_DESCRIPTOR","path":null,"content":"CgA="},{"type":"OPEN_API_SPEC","content":"no"}]
            """);

        var service = await microcks.Reader.GrpcServiceOfAsync(Things, Stop);

        Assert.Equal(["Get", "Watch"], service!.Methods);
        Assert.Equal(("things", "CgA="), (service.Proto, service.Descriptor));
        Assert.Equal(["money"], service.Imported);
    }

    [Fact]
    public async Task A_service_without_contract_keeps_its_methods()
    {
        using var microcks = new Answers(Service, "[]");

        var service = await microcks.Reader.GrpcServiceOfAsync(Things, Stop);

        Assert.Equal((2, null, null, 0), (service!.Methods.Count, service.Proto, service.Descriptor, service.Imported.Count));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{"id":"66 a","type":"REST","operations":[{"name":"GET /films"}]}""")]
    public async Task An_API_Microcks_does_not_serve_as_gRPC_is_none(string? service)
    {
        using var microcks = new Answers(service, """[{"type":"PROTOBUF_SCHEMA","content":"things"}]""");

        Assert.Null(await microcks.Reader.GrpcServiceOfAsync(Things, Stop));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("""{"service":{"type":"REST","operations":[{"name":"Get"}]}}""", null)]
    [InlineData("""{"service":{"type":"GRPC","operations":[{"name":"Get"}]},"messagesMap":{}}""", "Get")]
    public async Task The_examples_are_read_of_a_gRPC_service_Microcks_holds_alone(string? held, string? methods)
    {
        using var microcks = new Answers(null, "[]", held);

        var mocks = await microcks.Reader.GrpcMocksOfAsync(Things, null, Stop);

        Assert.Equal(methods, mocks is null ? null : string.Join(',', mocks.Select(mock => mock.Method)));
    }

    [Fact]
    public async Task Without_Microcks_nothing_is_read()
    {
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await new NoMicrocks().GrpcServiceOfAsync(Things, Stop));
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await new NoMicrocks().GrpcMocksOfAsync(Things, null, Stop));
    }

    /// <summary>A Microcks that gives this service, <c>404 Not Found</c> when it is none, and these resources.</summary>
    private sealed class Answers : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Func<string, string?> given;

        public Answers(string? service, string resources, string? withMessages = null)
        {
            given = path => path switch
            {
                "/api/services/acme.v1.Things%3Av1?messages=false" => service,
                "/api/services/acme.v1.Things%3Av1?messages=true" => withMessages,
                "/api/resources/service/66%20a" => resources,
                _ => null,
            };
            Reader = new MicrocksRestGrpc(new MicrocksReads(Listen(), TimeSpan.FromSeconds(30), MicrocksServiceAccount.Anonymous()));
            _ = AnswerAsync();
        }

        public MicrocksRestGrpc Reader { get; }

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
