using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105) against the shared Microcks of the run, the
/// test contract of tests/Resources/reference/mock-trial imported: the requests of the examples Microcks imported, read
/// with reads only through Test design's published query; the mock of the API called by the relay of the server
/// (<c>MicrocksMocks</c>), its answer brought back as it is, and a mock that does not answer refused. The bounds of the relay
/// (no redirect followed, the delay, the size of the body, the headers withheld) are checked against a local server.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationTrialMicrocksTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Contract = "acme-payments-2.3.0.yaml";

    [Fact]
    public async Task The_request_of_each_example_Microcks_imported_is_read_with_its_verb_path_headers_and_body()
    {
        var token = TestContext.Current.CancellationToken;
        try
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/" + Contract), Contract);
            var design = new ImportedExampleRequestsOfDesign(
                new MicrocksExampleRequests(infrastructure.Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous()));

            var requests = await design.RequestsOfAsync(ApiIdentity.Of("acme-payments", "2.3.0"), token);

            Assert.Equal(["devise-inconnue", "remboursement-nominal", "remboursement-partiel"], requests.Select(request => request.Example).Order(StringComparer.Ordinal));
            var nominal = Assert.Single(requests, request => request.Example == "remboursement-nominal");
            Assert.Equal(("POST /refunds", "POST", "/refunds", string.Empty), (nominal.Operation, nominal.Method, nominal.Path, nominal.Query));
            Assert.Equal("application/json", nominal.Headers["Content-Type"]);
            var body = JsonNode.Parse(nominal.Body)!.AsObject();
            Assert.Equal(("pay_31Fz9c", 4990L, "EUR"), ((string?)body["paymentId"], (long?)body["amount"], (string?)body["currency"]));
            Assert.Empty(await design.RequestsOfAsync(ApiIdentity.Of("acme-payments", "9.9.9"), token));
        }
        finally
        {
            // The other tests of the run read acme-payments from its reference contract, without the examples of the trial.
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/" + Contract), Contract);
        }
    }

    [Theory]
    [InlineData("EUR", 201, "rf_1042")]
    [InlineData("XYZ", 422, "unsupported_currency")]
    public async Task The_mock_of_the_API_answers_the_request_of_an_example_and_its_answer_comes_back_as_it_is(string currency, int status, string told)
    {
        var token = TestContext.Current.CancellationToken;
        try
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/" + Contract), Contract);
            var mock = new Uri(infrastructure.Microcks.GetHttpEndpoint(), "rest/acme-payments/2.3.0");

            var answer = await new MicrocksMocks(TimeSpan.FromSeconds(10)).SendAsync(mock, Refund(currency), token);

            Assert.Equal(status, answer.Status);
            Assert.StartsWith("application/json", answer.MediaType, StringComparison.Ordinal);
            Assert.Contains(told, answer.Body, StringComparison.Ordinal);
        }
        finally
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/" + Contract), Contract);
        }
    }

    [Fact]
    public async Task A_mock_where_nothing_listens_is_out_of_reach_after_one_attempt()
    {
        var mock = new Uri($"http://127.0.0.1:{FreePort()}/rest/acme-payments/2.3.0");

        await Assert.ThrowsAsync<MockUnreachableException>(() => new MicrocksMocks(TimeSpan.FromSeconds(5)).SendAsync(mock, Refund("EUR"), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task A_redirect_comes_back_as_the_answer_of_the_mock_never_followed()
    {
        using var server = new LocalMock();

        var answer = await new MicrocksMocks(TimeSpan.FromSeconds(5)).SendAsync(server.Mock, Refund("EUR") with { Path = "/redirect" }, TestContext.Current.CancellationToken);

        Assert.Equal(302, answer.Status);
        Assert.Equal(["/rest/stub/1/redirect"], server.Paths);
    }

    [Theory]
    [InlineData("/slow")]
    [InlineData("/big")]
    public async Task A_mock_beyond_the_delay_or_an_answer_beyond_the_bound_is_out_of_reach(string path)
    {
        using var server = new LocalMock();

        await Assert.ThrowsAsync<MockUnreachableException>(() =>
            new MicrocksMocks(TimeSpan.FromMilliseconds(800)).SendAsync(server.Mock, Refund("EUR") with { Path = path }, TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task Only_the_headers_of_the_example_go_to_the_mock_never_a_credential_nor_a_hop_by_hop_one()
    {
        using var server = new LocalMock();
        var headers = new Dictionary<string, string>
        {
            ["Content-Type"] = "application/json",
            ["Accept"] = "application/json",
            ["X-Request-Id"] = "req-1",
            ["Authorization"] = "Bearer secret",
            ["Cookie"] = "session=secret",
            ["Host"] = "production.acme.internal",
            ["Connection"] = "close",
            ["Transfer-Encoding"] = "chunked",
        };

        var answer = await new MicrocksMocks(TimeSpan.FromSeconds(5)).SendAsync(server.Mock, Refund("EUR") with { Path = "/echo", Headers = headers }, TestContext.Current.CancellationToken);

        var received = JsonNode.Parse(answer.Body)!.AsObject();
        Assert.Equal((418, "text/plain; charset=utf-8"), (answer.Status, answer.MediaType));
        Assert.Equal(("application/json", "application/json", "req-1"), ((string?)received["content-type"], (string?)received["accept"], (string?)received["x-request-id"]));
        Assert.All(["authorization", "cookie", "transfer-encoding"], name => Assert.False(received.ContainsKey(name), name + " went to the mock"));
        Assert.Equal("127.0.0.1:" + server.Mock.Port, (string?)received["host"]);
        Assert.Contains("\"currency\":\"EUR\"", (string?)received["body"], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_route_that_would_leave_the_mock_is_never_sent()
    {
        using var server = new LocalMock();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new MicrocksMocks(TimeSpan.FromSeconds(5)).SendAsync(server.Mock, Refund("EUR") with { Path = "/../../other/1/echo" }, TestContext.Current.CancellationToken).AsTask());
        Assert.Empty(server.Paths);
    }

    private static ImportedExampleRequest Refund(string currency) => new(
        "POST /refunds", "remboursement", "POST", "/refunds", string.Empty, new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        "{\"paymentId\":\"pay_31Fz9c\",\"amount\":4990,\"currency\":\"" + currency + "\"}");

    private static int FreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }

    /// <summary>
    /// A local mock under <c>/rest/stub/1</c>: <c>/redirect</c> answers 302 elsewhere, <c>/slow</c> answers after three seconds,
    /// <c>/big</c> answers a body one byte beyond 1 MiB, <c>/echo</c> answers 418 with the headers and the body it received.
    /// </summary>
    private sealed class LocalMock : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly List<string> paths = [];
        private readonly CancellationTokenSource stop = new();

        public LocalMock()
        {
            var port = FreePort();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/rest/stub/1/");
            listener.Start();
            Mock = new Uri($"http://127.0.0.1:{port}/rest/stub/1");
            _ = Task.Run(ServeAsync);
        }

        public Uri Mock { get; }

        public IReadOnlyList<string> Paths
        {
            get
            {
                lock (paths)
                {
                    return [.. paths];
                }
            }
        }

        public void Dispose()
        {
            stop.Cancel();
            listener.Close();
            stop.Dispose();
        }

        private async Task ServeAsync()
        {
            while (!stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception closed) when (closed is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                _ = Task.Run(() => AnswerAsync(context));
            }
        }

        private async Task AnswerAsync(HttpListenerContext context)
        {
            var path = context.Request.Url!.AbsolutePath;
            lock (paths)
            {
                paths.Add(path);
            }

            var response = context.Response;
            try
            {
                switch (path)
                {
                    case "/rest/stub/1/redirect":
                        response.StatusCode = 302;
                        response.RedirectLocation = Mock.AbsoluteUri + "/elsewhere";
                        break;
                    case "/rest/stub/1/slow":
                        await Task.Delay(TimeSpan.FromSeconds(3), stop.Token);
                        break;
                    case "/rest/stub/1/big":
                        await response.OutputStream.WriteAsync(new byte[(1024 * 1024) + 1], stop.Token);
                        break;
                    default:
                        await EchoAsync(context);
                        break;
                }
            }
            catch (Exception gone) when (gone is OperationCanceledException or HttpListenerException or IOException)
            {
                // The relay gave up first: nothing to answer.
            }
            finally
            {
                response.Close();
            }
        }

        private static async Task EchoAsync(HttpListenerContext context)
        {
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var echoed = new JsonObject { ["body"] = await reader.ReadToEndAsync() };
            foreach (var name in context.Request.Headers.AllKeys.OfType<string>())
            {
                echoed[name.ToLowerInvariant()] = context.Request.Headers[name];
            }

            context.Response.StatusCode = 418;
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(echoed.ToJsonString()));
        }
    }
}
