using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.GitHub;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// The asynchronous exchanges of the GitHub and Azure DevOps adapters, against a loopback listener that answers one request
/// and records what it received.
/// </summary>
public sealed class ForgeAsyncExchangesTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly string work = Directory.CreateTempSubdirectory("forge-async-").FullName;

    public void Dispose() => Directory.Delete(work, true);

    [Fact]
    public async Task The_async_GitHub_read_sends_the_bearer_and_answers_the_status_and_the_JSON_body()
    {
        using var server = new OneAnswer(200, "application/json", "{\"login\":\"octo\"}");
        var api = new GitHubApi(server.Uri, Timeout);

        var answer = await api.GetAsync("/user", "tok", CancellationToken.None);

        Assert.Equal(200, answer.Status);
        Assert.Equal("octo", answer.Body.Path("login").AsText());
        var seen = await server.Received;
        Assert.Equal("/user", seen.RawUrl);
        Assert.Equal("Bearer tok", seen.Authorization);
    }

    [Fact]
    public async Task The_async_Azure_DevOps_read_carries_the_api_version_and_answers_the_JSON_body()
    {
        var file = Path.Combine(work, "token");
        File.WriteAllText(file, "secret-token");
        using var server = new OneAnswer(200, "application/json", "{\"count\":2}");
        var api = new AzureDevOpsApi(server.Uri, Timeout, AzureDevOpsToken.FromFile(file, "pat"));

        var answer = await api.GetAsync("/_apis/projects", CancellationToken.None);

        Assert.Equal(200, answer.Status);
        Assert.Equal(2, answer.Body.Path("count").AsLong(0));
        var seen = await server.Received;
        Assert.Equal("/_apis/projects?api-version=7.1", seen.RawUrl);
        Assert.NotNull(seen.Authorization);
    }

    [Fact]
    public async Task A_caller_cancellation_is_not_taken_for_an_unreachable_forge()
    {
        using var server = new OneAnswer(200, "application/json", "{}");
        var api = new GitHubApi(server.Uri, Timeout);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.GetAsync("/user", "tok", cancelled.Token));
    }

    /// <summary>A loopback listener that answers its first request with a fixed answer and records the request's target and authorization.</summary>
    private sealed class OneAnswer : IDisposable
    {
        private readonly HttpListener listener = new();

        public OneAnswer(int status, string contentType, string body)
        {
            Uri = new Uri("http://127.0.0.1:" + FreePort().ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");
            listener.Prefixes.Add(Uri.AbsoluteUri);
            listener.Start();
            Received = Serve(status, contentType, body);
        }

        public Uri Uri { get; }

        /// <summary>The target and the authorization of the request, once it has been answered.</summary>
        public Task<Received> Received { get; }

        public void Dispose() => listener.Close();

        private async Task<Received> Serve(int status, string contentType, string body)
        {
            var context = await listener.GetContextAsync();
            var seen = new Received(context.Request.RawUrl ?? string.Empty, context.Request.Headers["Authorization"]);
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Response.StatusCode = status;
            context.Response.ContentType = contentType;
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
            return seen;
        }

        private static int FreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }
    }

    private sealed record Received(string RawUrl, string? Authorization);
}
