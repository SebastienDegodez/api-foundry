using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The call of a mock with the request of an example (FR-105, EP-001-S08): against the mock of acme-payments in the shared
/// Microcks of the run, the answer as it is, whatever its status; against a real HTTP listener of the loopback interface that
/// stands for a mock, what the call sends and what it refuses to read: one attempt, no redirect followed, only the headers of
/// the example, the timeout, a body bounded to 1 MiB, and never an address out of the mock.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksMocksTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string MockPath = "/rest/acme-payments/2.3.0";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData("remboursement-nominal", "EUR", 201, """{"id":"rf_1042","status":"pending"}""")]
    [InlineData("devise-inconnue", "XYZ", 422, """{"error":"unsupported_currency"}""")]
    public async Task The_mock_answers_the_request_of_an_example_and_its_answer_is_given_back_as_it_is(string example, string currency, int status, string body)
    {
        var cancellation = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        var mock = new Uri(infrastructure.Microcks.GetHttpEndpoint(), MockPath);

        var answer = await new MicrocksMocks(Timeout).SendAsync(mock, Refund(example, currency), cancellation);

        Assert.Equal((status, "application/json", body), (answer.Status, answer.MediaType, answer.Body));
    }

    [Fact]
    public async Task A_redirect_is_the_answer_never_followed()
    {
        using var stub = new StubMock(async context =>
        {
            context.Response.StatusCode = (int)HttpStatusCode.Found;
            context.Response.RedirectLocation = context.Request.Url!.GetLeftPart(UriPartial.Authority) + MockPath + "/elsewhere";
            context.Response.Close();
            await Task.CompletedTask;
        });

        var answer = await new MicrocksMocks(Timeout).SendAsync(stub.Mock, Refund("remboursement-nominal", "EUR"), TestContext.Current.CancellationToken);

        Assert.Equal(302, answer.Status);
        Assert.Equal([MockPath + "/refunds"], stub.Paths);
    }

    [Fact]
    public async Task Only_the_headers_of_the_example_are_sent_never_a_credential_nor_the_host_it_declares()
    {
        using var stub = new StubMock(async context =>
        {
            context.Response.StatusCode = (int)HttpStatusCode.Created;
            context.Response.Close();
            await Task.CompletedTask;
        });
        var refund = Refund("remboursement-nominal", "EUR") with
        {
            Headers = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Content-Type"] = "application/json",
                ["X-Trace"] = "trace-42",
                ["Authorization"] = "Bearer of-the-example",
                ["Cookie"] = "session=of-the-example",
                ["Host"] = "elsewhere.example.com",
            },
        };

        await new MicrocksMocks(Timeout).SendAsync(stub.Mock, refund, TestContext.Current.CancellationToken);

        var sent = Assert.Single(stub.Requests);
        Assert.Equal(("POST", "trace-42", "application/json", refund.Body), (sent.Method, sent.Headers["X-Trace"], sent.Headers["Content-Type"], sent.Body));
        Assert.Null(sent.Headers["Authorization"]);
        Assert.Null(sent.Headers["Cookie"]);
        Assert.Equal(stub.Mock.Authority, sent.Headers["Host"]);
    }

    [Fact]
    public async Task A_mock_that_does_not_answer_within_the_timeout_is_out_of_reach()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var stub = new StubMock(async context =>
        {
            await release.Task;
            context.Response.Close();
        });
        try
        {
            await Assert.ThrowsAsync<MockUnreachableException>(() =>
                new MicrocksMocks(TimeSpan.FromSeconds(1)).SendAsync(stub.Mock, Refund("remboursement-nominal", "EUR"), TestContext.Current.CancellationToken));
        }
        finally
        {
            release.SetResult();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_body_beyond_one_mebibyte_is_never_read_the_mock_is_out_of_reach(bool chunked)
    {
        using var stub = new StubMock(async context =>
        {
            var body = new byte[MicrocksMocks.LongestBody + 1];
            context.Response.SendChunked = chunked;
            if (!chunked)
            {
                context.Response.ContentLength64 = body.Length;
            }

            try
            {
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
            catch (HttpListenerException)
            {
                // The call stopped reading: the rest of the body has nowhere to go.
            }
        });

        await Assert.ThrowsAsync<MockUnreachableException>(() =>
            new MicrocksMocks(Timeout).SendAsync(stub.Mock, Refund("remboursement-nominal", "EUR"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_body_of_one_mebibyte_is_read_whole()
    {
        using var stub = new StubMock(async context =>
        {
            var body = Enumerable.Repeat((byte)'a', MicrocksMocks.LongestBody).ToArray();
            context.Response.ContentType = "text/plain";
            await context.Response.OutputStream.WriteAsync(body);
            context.Response.Close();
        });

        var answer = await new MicrocksMocks(Timeout).SendAsync(stub.Mock, Refund("remboursement-nominal", "EUR"), TestContext.Current.CancellationToken);

        Assert.Equal(MicrocksMocks.LongestBody, answer.Body.Length);
    }

    [Fact]
    public async Task A_mock_that_drops_the_call_is_out_of_reach_after_one_attempt()
    {
        // A raw socket that reads the call, then resets the connection without a word of HTTP.
        var cancellation = TestContext.Current.CancellationToken;
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var calls = 0;
        var dropping = Task.Run(
            async () =>
            {
                while (true)
                {
                    using var call = await socket.AcceptTcpClientAsync(cancellation);
                    Interlocked.Increment(ref calls);
                    await call.GetStream().ReadAtLeastAsync(new byte[4096], 1, throwOnEndOfStream: false, cancellation);
                    call.Client.LingerState = new LingerOption(true, 0);
                }
            },
            cancellation);
        var mock = new Uri("http://127.0.0.1:" + ((IPEndPoint)socket.LocalEndpoint).Port + MockPath);

        await Assert.ThrowsAsync<MockUnreachableException>(() =>
            new MicrocksMocks(Timeout).SendAsync(mock, Refund("remboursement-nominal", "EUR"), cancellation));

        await Task.Delay(TimeSpan.FromMilliseconds(500), cancellation);
        Assert.Equal(1, Volatile.Read(ref calls));
        socket.Stop();
        await Assert.ThrowsAnyAsync<Exception>(() => dropping);
    }

    [Fact]
    public async Task A_mock_where_nothing_listens_is_out_of_reach()
    {
        var mock = new Uri("http://127.0.0.1:" + ClosedPort() + MockPath);

        await Assert.ThrowsAsync<MockUnreachableException>(() =>
            new MicrocksMocks(Timeout).SendAsync(mock, Refund("remboursement-nominal", "EUR"), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("//elsewhere.example.com/refunds")]
    [InlineData("/../../admin")]
    public async Task A_request_whose_path_leaves_the_mock_is_never_sent(string path)
    {
        using var stub = new StubMock(async context =>
        {
            context.Response.Close();
            await Task.CompletedTask;
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new MicrocksMocks(Timeout).SendAsync(stub.Mock, Refund("remboursement-nominal", "EUR") with { Path = path }, TestContext.Current.CancellationToken));

        Assert.Empty(stub.Requests);
    }

    private static ImportedExampleRequest Refund(string example, string currency) =>
        new(new OperationKey("POST /refunds"), example, "POST", "/refunds", string.Empty, "{\"paymentId\":\"pay_31Fz9c\",\"amount\":4990,\"currency\":\"" + currency + "\"}")
        {
            Headers = new Dictionary<string, string>(StringComparer.Ordinal) { ["Content-Type"] = "application/json" },
        };

    private static int ClosedPort()
    {
        var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        return port;
    }

    /// <summary>A request the stub received: its verb, its path, its headers and its body.</summary>
    private sealed record Received(string Method, string Path, System.Collections.Specialized.NameValueCollection Headers, string Body);

    /// <summary>
    /// A real HTTP listener of the loopback interface standing for the mock of acme-payments: it records each request it
    /// receives, then answers it as <c>answer</c> says.
    /// </summary>
    private sealed class StubMock : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly ConcurrentQueue<Received> received = new();
        private readonly Task serving;

        public StubMock(Func<HttpListenerContext, Task> answer)
        {
            var port = ClosedPort();
            listener.Prefixes.Add($"http://127.0.0.1:{port}{MockPath}/");
            listener.Start();
            Mock = new Uri($"http://127.0.0.1:{port}{MockPath}");
            serving = Task.Run(async () =>
            {
                while (listener.IsListening)
                {
                    HttpListenerContext context;
                    try
                    {
                        context = await listener.GetContextAsync();
                    }
                    catch (Exception stopped) when (stopped is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                    {
                        return;
                    }

                    using var reader = new StreamReader(context.Request.InputStream);
                    received.Enqueue(new Received(context.Request.HttpMethod, context.Request.Url!.AbsolutePath, context.Request.Headers, await reader.ReadToEndAsync()));
                    _ = Task.Run(() => answer(context));
                }
            });
        }

        /// <summary>The address of this mock.</summary>
        public Uri Mock { get; }

        public IReadOnlyList<Received> Requests => [.. received];

        public IReadOnlyList<string> Paths => [.. received.Select(request => request.Path)];

        public void Dispose()
        {
            listener.Close();
            serving.Wait(TimeSpan.FromSeconds(5));
        }
    }
}
