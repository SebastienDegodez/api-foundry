using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The trial of an example on the mock of its API (EP-001-S08, FR-104, FR-105) at the edge of Microcks: the requests of the
/// examples Microcks imported for acme-payments 2.3.0, read from its messages by Test design, and the relay of a request to
/// its mock in the shared Microcks of the run, the answer of the mock as it is (201 rf_1042 « pending », 422
/// « unsupported_currency »). A mock where nothing listens is out of reach. What Microcks cannot show (a redirect, an answer
/// that never ends, tried once and never again, a body beyond the bound, the headers the mock received) is checked against
/// a local server. The adapter sends to the call the domain decided only: a request that would leave the mock is no call
/// (<c>MockCallTest</c>), and the use case refuses it before anything is sent (<c>TryExampleOnMockTest</c>).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksMocksTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task The_requests_of_the_examples_Microcks_imported_are_read_with_their_verb_path_headers_and_body()
    {
        var token = TestContext.Current.CancellationToken;
        Import();

        var requests = await new ImportedExampleRequestsOfDesign(
            new MicrocksRestExampleRequests(infrastructure.Microcks.GetHttpEndpoint(), Patience, MicrocksServiceAccount.Anonymous())).RequestsOfAsync(AcmePayments, token);

        Assert.Equal(["devise-inconnue", "remboursement-nominal", "remboursement-partiel"], requests.Select(request => request.Example).Order(StringComparer.Ordinal));
        var nominal = Assert.Single(requests, request => request.Example == "remboursement-nominal");
        Assert.Equal(("POST /refunds", "POST", "/refunds", string.Empty), (nominal.Operation, nominal.Method, nominal.Path, nominal.Query));
        Assert.Equal("application/json", nominal.Headers["Content-Type"]);
        var body = JsonNode.Parse(nominal.Body)!;
        Assert.Equal(("pay_31Fz9c", 4990, "EUR"), ((string?)body["paymentId"], (int)body["amount"]!, (string?)body["currency"]));
        Assert.Equal("201", nominal.ResponseStatus);
        Assert.Equal("rf_1042", (string?)JsonNode.Parse(nominal.ResponseBody)!["id"]);
        Assert.Empty(await new MicrocksRestExampleRequests(infrastructure.Microcks.GetHttpEndpoint(), Patience, MicrocksServiceAccount.Anonymous())
            .RequestsOfAsync(ApiIdentity.Of("acme-payments", "9.9.9"), token));
    }

    [Theory]
    [InlineData("EUR", 201, "id", "rf_1042")]
    [InlineData("XYZ", 422, "error", "unsupported_currency")]
    public async Task The_mock_of_the_API_answers_the_request_of_an_example_and_its_answer_comes_back_as_it_is(string currency, int status, string field, string value)
    {
        Import();
        var refund = Refund(currency);

        var answer = await new MicrocksMocks(Patience).SendAsync(Call(infrastructure.Microcks.GetHttpEndpoint(), refund), refund.Sent(), TestContext.Current.CancellationToken);

        Assert.Equal((status, "application/json"), (answer.Status, answer.MediaType));
        Assert.Equal(value, (string?)JsonNode.Parse(answer.Body)![field]);
    }

    /// <summary>
    /// Microcks finds no mock where a sign a segment of a path may hold is escaped, and finds it where a <c>#</c> is. It answers
    /// no address of a name that holds <c>? / ; % +</c>, escaped or not: no address of Foundry can reach those.
    /// </summary>
    [Theory]
    [InlineData("Orders & Payments")]
    [InlineData("API (beta)")]
    [InlineData("l'API")]
    [InlineData("a!$&'()*,:=@b")]
    [InlineData("API #1")]
    public async Task The_mock_of_an_API_whose_name_holds_punctuation_answers(string name)
    {
        var token = TestContext.Current.CancellationToken;
        await ImportNamedAsync(name, token);
        var ping = new ImportedExampleRequest("GET /ping", "pong", "GET", "/ping", string.Empty, new Dictionary<string, string>(), string.Empty);
        var call = MockCall.Of(MockAddress.Of(infrastructure.Microcks.GetHttpEndpoint(), ApiIdentity.Of(name, "1.0.0")), ping.Path, ping.Query);

        var answer = await new MicrocksMocks(Patience).SendAsync(call!, ping.Sent(), token);

        Assert.Equal((200, "pong"), (answer.Status, answer.Body));
    }

    [Fact]
    public async Task A_mock_where_nothing_listens_is_out_of_reach()
    {
        var refund = Refund("EUR");

        await Assert.ThrowsAsync<MockUnreachableException>(() => new MicrocksMocks(Patience).SendAsync(Call(NothingListening(), refund), refund.Sent(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_redirect_of_the_mock_is_its_answer_and_is_not_followed()
    {
        using var server = LocalMock.Answering("HTTP/1.1 302 Found\r\nLocation: /elsewhere\r\nContent-Length: 0\r\n\r\n");

        var refund = Refund("EUR");

        var answer = await new MicrocksMocks(Patience).SendAsync(Call(server.Microcks, refund), refund.Sent(), TestContext.Current.CancellationToken);

        Assert.Equal((302, string.Empty), (answer.Status, answer.Body));
        Assert.Equal(["POST /rest/acme-payments/2.3.0/refunds"], server.RequestLines);
    }

    [Fact]
    public async Task A_mock_that_does_not_answer_within_the_timeout_is_out_of_reach_after_one_attempt()
    {
        using var server = LocalMock.Silent();
        var refund = Refund("EUR");

        await Assert.ThrowsAsync<MockUnreachableException>(() =>
            new MicrocksMocks(TimeSpan.FromMilliseconds(500)).SendAsync(Call(server.Microcks, refund), refund.Sent(), TestContext.Current.CancellationToken));
        Assert.Single(server.RequestLines);
    }

    [Fact]
    public async Task An_answer_beyond_the_bound_is_out_of_reach_and_never_cut()
    {
        var beyond = MicrocksMocks.BodyBound + 1;
        using var server = LocalMock.Answering($"HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nConnection: close\r\n\r\n{new string('a', beyond)}");
        var refund = Refund("EUR");

        await Assert.ThrowsAsync<MockUnreachableException>(() => new MicrocksMocks(Patience).SendAsync(Call(server.Microcks, refund), refund.Sent(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Only_the_headers_the_example_declares_are_sent_never_a_credential_nor_the_host()
    {
        using var server = LocalMock.Answering("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 2\r\n\r\n{}");
        var declared = Refund("EUR") with
        {
            Headers = new Dictionary<string, string>
            {
                ["Content-Type"] = "application/json",
                ["X-Trace"] = "t-1",
                ["Authorization"] = "Bearer karim",
                ["Cookie"] = "session=karim",
                ["Host"] = "elsewhere.example",
                ["Connection"] = "upgrade",
            },
        };

        var answer = await new MicrocksMocks(Patience).SendAsync(Call(server.Microcks, declared), declared.Sent(), TestContext.Current.CancellationToken);

        Assert.Equal((200, "{}"), (answer.Status, answer.Body));
        var received = server.Headers;
        Assert.Equal("t-1", received.GetValueOrDefault("x-trace"));
        Assert.Equal("application/json", received.GetValueOrDefault("content-type"));
        Assert.DoesNotContain("authorization", received.Keys);
        Assert.DoesNotContain("cookie", received.Keys);
        Assert.Equal(server.Microcks.Authority, received["host"]);
        Assert.NotEqual("upgrade", received.GetValueOrDefault("connection"));
    }

    private void Import() =>
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");

    /// <summary>Imports an API of this name, whose one operation answers « pong »: it stays in the shared Microcks, so it holds nothing another test looks for.</summary>
    private async Task ImportNamedAsync(string name, CancellationToken token)
    {
        var contract = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(contract, $$"""
                openapi: 3.0.3
                info:
                  title: {{JsonValue.Create(name).ToJsonString()}}
                  version: "1.0.0"
                paths:
                  /ping:
                    get:
                      responses:
                        '200':
                          description: The answer
                          content:
                            text/plain:
                              schema:
                                type: string
                              examples:
                                pong:
                                  value: pong
                """, token);
            infrastructure.ImportAsMainArtifact(contract, "punctuated-" + Convert.ToHexString(Encoding.UTF8.GetBytes(name)) + ".yaml");
        }
        finally
        {
            File.Delete(contract);
        }
    }

    /// <summary>The request of a refund of 4990 centimes of the payment pay_31Fz9c in this currency, as Microcks imported it.</summary>
    private static ImportedExampleRequest Refund(string currency) => new(
        "POST /refunds", "remboursement-nominal", "POST", "/refunds", string.Empty,
        new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        $$"""{"paymentId":"pay_31Fz9c","amount":4990,"currency":"{{currency}}"}""");

    /// <summary>The call of this request on the mock of acme-payments 2.3.0 in the Microcks at <paramref name="microcks"/>, as the domain decides it.</summary>
    private static MockCall Call(Uri microcks, ImportedExampleRequest request) =>
        MockCall.Of(MockAddress.Of(microcks, AcmePayments), request.Path, request.Query)
            ?? throw new ArgumentException("the request of the example leaves the mock", nameof(request));

    private static Uri NothingListening()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return new Uri("http://127.0.0.1:" + port);
    }

    /// <summary>
    /// A mock on a local port that answers every request the bytes it was given, or never answers, and keeps the request
    /// line and the headers of each request it received.
    /// </summary>
    private sealed class LocalMock : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource stopping = new();
        private readonly List<string> lines = [];
        private readonly Dictionary<string, string> headers = new(StringComparer.OrdinalIgnoreCase);
        private readonly string? answer;

        private LocalMock(string? answer)
        {
            this.answer = answer;
            listener.Start();
            _ = Task.Run(ServeAsync);
        }

        /// <summary>The address of this server, standing for a Microcks: the mock of acme-payments 2.3.0 is under it.</summary>
        public Uri Microcks => new($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}");

        public IReadOnlyList<string> RequestLines
        {
            get
            {
                lock (lines)
                {
                    return [.. lines];
                }
            }
        }

        public IReadOnlyDictionary<string, string> Headers
        {
            get
            {
                lock (lines)
                {
                    return new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);
                }
            }
        }

        public static LocalMock Answering(string answer) => new(answer);

        public static LocalMock Silent() => new(null);

        public void Dispose()
        {
            stopping.Cancel();
            listener.Stop();
            stopping.Dispose();
        }

        private async Task ServeAsync()
        {
            try
            {
                while (!stopping.IsCancellationRequested)
                {
                    var client = await listener.AcceptTcpClientAsync(stopping.Token);
                    _ = Task.Run(() => AnswerOrStopAsync(client));
                }
            }
            catch (Exception stopped) when (stopped is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                // The mock is stopped.
            }
        }

        private async Task AnswerOrStopAsync(TcpClient client)
        {
            try
            {
                await AnswerAsync(client);
            }
            catch (Exception stopped) when (stopped is OperationCanceledException or IOException or ObjectDisposedException)
            {
                // The mock is stopped, or the client left.
            }
        }

        private async Task AnswerAsync(TcpClient client)
        {
            using (client)
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.ASCII);
                var requestLine = await reader.ReadLineAsync(stopping.Token);
                var received = new List<(string, string)>();
                for (var line = await reader.ReadLineAsync(stopping.Token); !string.IsNullOrEmpty(line); line = await reader.ReadLineAsync(stopping.Token))
                {
                    var colon = line.IndexOf(':', StringComparison.Ordinal);
                    received.Add((line[..colon].Trim(), line[(colon + 1)..].Trim()));
                }

                lock (lines)
                {
                    lines.Add(string.Join(' ', (requestLine ?? string.Empty).Split(' ').Take(2)));
                    foreach (var (name, value) in received)
                    {
                        headers[name] = value;
                    }
                }

                if (answer is null)
                {
                    await Task.Delay(Timeout.Infinite, stopping.Token);
                }

                await stream.WriteAsync(Encoding.ASCII.GetBytes(answer!), stopping.Token);
                await stream.FlushAsync(stopping.Token);
            }
        }
    }
}
