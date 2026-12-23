using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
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

        var answer = await api.GetAsync("/user", "tok", TestContext.Current.CancellationToken);

        Assert.Equal(200, answer.Status);
        Assert.Equal("octo", answer.Body.Path("login").AsText());
        var seen = await server.Received;
        Assert.Equal("GET", seen.Method);
        Assert.Equal("/user", seen.RawUrl);
        Assert.Equal("Bearer tok", seen.Authorization);
    }

    [Theory]
    [InlineData("POST", "/repos/o/r/pulls", "{\"title\":\"t\"}")]
    [InlineData("PUT", "/repos/o/r/pulls/1", "{\"title\":\"t\"}")]
    [InlineData("PATCH", "/repos/o/r/pulls/1", "{\"title\":\"t\"}")]
    [InlineData("DELETE", "/repos/o/r/pulls/1", "")]
    public async Task The_async_GitHub_write_sends_its_method_the_bearer_and_its_JSON_body(string method, string path, string body)
    {
        using var server = new OneAnswer(200, "application/json", "{}");
        var api = new GitHubApi(server.Uri, Timeout);
        var cancellation = TestContext.Current.CancellationToken;
        var json = JsonNode.Parse("{\"title\":\"t\"}")!;

        var answer = method switch
        {
            "POST" => await api.PostAsync(path, "tok", json, cancellation),
            "PUT" => await api.PutAsync(path, "tok", json, cancellation),
            "PATCH" => await api.PatchAsync(path, "tok", json, cancellation),
            _ => await api.DeleteAsync(path, "tok", cancellation),
        };

        Assert.Equal(200, answer.Status);
        var seen = await server.Received;
        Assert.Equal(method, seen.Method);
        Assert.Equal(path, seen.RawUrl);
        Assert.Equal("Bearer tok", seen.Authorization);
        Assert.Equal(body, seen.Body);
    }

    [Fact]
    public async Task The_async_Azure_DevOps_read_carries_the_api_version_and_answers_the_JSON_body()
    {
        var file = Path.Combine(work, "token");
        File.WriteAllText(file, "secret-token");
        using var server = new OneAnswer(200, "application/json", "{\"count\":2}");
        var api = new AzureDevOpsApi(server.Uri, Timeout, AzureDevOpsToken.FromFile(file, "pat"));

        var answer = await api.GetAsync("/_apis/projects", TestContext.Current.CancellationToken);

        Assert.Equal(200, answer.Status);
        Assert.Equal(2, answer.Body.Path("count").AsLong(0));
        var seen = await server.Received;
        Assert.Equal("GET", seen.Method);
        Assert.Equal("/_apis/projects?api-version=7.1", seen.RawUrl);
        Assert.NotNull(seen.Authorization);
    }

    [Theory]
    [InlineData("POST", "/_apis/wit/workitems?api-version=7.1", "{\"op\":\"add\"}")]
    [InlineData("PATCH", "/_apis/wit/workitems/1?api-version=7.1", "[{\"op\":\"add\"}]")]
    public async Task The_async_Azure_DevOps_write_sends_its_method_the_api_version_and_its_JSON_body(string method, string target, string body)
    {
        var file = Path.Combine(work, "token");
        File.WriteAllText(file, "secret-token");
        using var server = new OneAnswer(200, "application/json", "{}");
        var api = new AzureDevOpsApi(server.Uri, Timeout, AzureDevOpsToken.FromFile(file, "pat"));
        var cancellation = TestContext.Current.CancellationToken;
        var json = JsonNode.Parse(body)!;

        var answer = method == "POST"
            ? await api.PostAsync("/_apis/wit/workitems", json, cancellation)
            : await api.PatchAsync("/_apis/wit/workitems/1", json, cancellation);

        Assert.Equal(200, answer.Status);
        var seen = await server.Received;
        Assert.Equal(method, seen.Method);
        Assert.Equal(target, seen.RawUrl);
        Assert.NotNull(seen.Authorization);
        Assert.Equal(body, seen.Body);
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

    [Fact]
    public async Task A_cancelled_async_Azure_DevOps_exchange_is_a_cancellation_and_not_an_unreachable_forge()
    {
        using var server = new OneAnswer(200, "application/json", "{}");
        var file = Path.Combine(work, "token");
        File.WriteAllText(file, "secret-token");
        var api = new AzureDevOpsApi(server.Uri, Timeout, AzureDevOpsToken.FromFile(file, "pat"));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.GetAsync("/_apis/projects", cancelled.Token));
    }

    [Fact]
    public async Task An_async_exchange_with_no_answer_is_an_unreachable_GitHub()
    {
        var api = new GitHubApi(Unanswering(), Timeout);

        await Assert.ThrowsAsync<GitHubUnreachableException>(() => api.PostAsync("/repos/o/r/pulls", "tok", JsonNode.Parse("{}")!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_async_exchange_with_no_answer_is_an_unreachable_Azure_DevOps()
    {
        var file = Path.Combine(work, "token");
        File.WriteAllText(file, "secret-token");
        var api = new AzureDevOpsApi(Unanswering(), Timeout, AzureDevOpsToken.FromFile(file, "pat"));

        await Assert.ThrowsAsync<AzureDevOpsUnreachableException>(() => api.PatchAsync("/_apis/wit/workitems/1", JsonNode.Parse("[]")!, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(403, "x-ratelimit-remaining", "0", "{}")]
    [InlineData(403, "Retry-After", "60", "{}")]
    [InlineData(403, null, null, "{\"message\":\"You have exceeded a secondary rate limit\"}")]
    [InlineData(408, null, null, "{}")]
    [InlineData(429, null, null, "{}")]
    [InlineData(500, null, null, "{}")]
    [InlineData(503, "Retry-After", "1", "{}")]
    public async Task An_answer_that_says_to_ask_again_later_is_an_unreachable_forge(int status, string? header, string? value, string body)
    {
        using var gitHub = new OneAnswer(status, "application/json", body, header, value);
        using var azureDevOps = new OneAnswer(status, "application/json", body, header, value);

        await Assert.ThrowsAsync<GitHubUnreachableException>(() => new GitHubApi(gitHub.Uri, Timeout).PutAsync("/repos/o/r/pulls/1/merge", "tok", JsonNode.Parse("{}")!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<AzureDevOpsUnreachableException>(() => AzureDevOps(azureDevOps.Uri, Timeout).PatchAsync("/_apis/git/pullrequests/1", JsonNode.Parse("{}")!, TestContext.Current.CancellationToken));
    }

    // A write may have been carried out before its answer failed: only a read is asked again.
    [Fact]
    public async Task A_read_survives_one_passing_failure_of_the_forge_a_write_does_not()
    {
        using var gitHub = new OneAnswer(200, "application/json", "{\"login\":\"nadia\"}", failures: 1);
        using var azureDevOps = new OneAnswer(200, "application/json", "{\"count\":1}", failures: 1);
        using var written = new OneAnswer(200, "application/json", "{}", failures: 1);

        var user = await new GitHubApi(gitHub.Uri, Timeout).GetAsync("/user", "tok", TestContext.Current.CancellationToken);
        var projects = await AzureDevOps(azureDevOps.Uri, Timeout).GetAsync("/_apis/projects", TestContext.Current.CancellationToken);

        Assert.Equal((200, "nadia"), (user.Status, user.Body.Path("login").AsText()));
        Assert.Equal(200, projects.Status);
        await Assert.ThrowsAsync<GitHubUnreachableException>(() => new GitHubApi(written.Uri, Timeout).PutAsync("/repos/o/r/pulls/1/merge", "tok", JsonNode.Parse("{}")!, TestContext.Current.CancellationToken));
        Assert.False(written.Received.IsCompleted);
    }

    [Fact]
    public async Task A_permission_missing_stays_the_answer_of_the_forge()
    {
        using var server = new OneAnswer(403, "application/json", "{\"message\":\"Resource not accessible by integration\"}", "x-ratelimit-remaining", "4999");

        var answer = await new GitHubApi(server.Uri, Timeout).PutAsync("/repos/o/r/pulls/1/merge", "tok", JsonNode.Parse("{}")!, TestContext.Current.CancellationToken);

        Assert.Equal((403, "Resource not accessible by integration"), (answer.Status, answer.Body.Path("message").AsText()));
    }

    [Fact]
    public async Task A_forge_that_takes_the_call_and_never_answers_is_unreachable_once_the_timeout_passes()
    {
        using var silent = new SilentServer();
        var started = Stopwatch.StartNew();

        await Assert.ThrowsAsync<GitHubUnreachableException>(() => new GitHubApi(silent.Uri, SilentServer.Timeout).GetAsync("/user", "tok", TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<AzureDevOpsUnreachableException>(() => AzureDevOps(silent.Uri, SilentServer.Timeout).GetAsync("/_apis/projects", TestContext.Current.CancellationToken));

        Assert.InRange(started.Elapsed, SilentServer.Timeout / 2, SilentServer.Patience);
    }

    private AzureDevOpsApi AzureDevOps(Uri address, TimeSpan timeout)
    {
        var file = Path.Combine(work, "token");
        File.WriteAllText(file, "secret-token");
        return new AzureDevOpsApi(address, timeout, AzureDevOpsToken.FromFile(file, "pat"));
    }

    /// <summary>The address of a loopback port with nothing listening on it.</summary>
    private static Uri Unanswering()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return new Uri("http://127.0.0.1:" + ((IPEndPoint)probe.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");
    }

    /// <summary>A loopback listener that answers a request, after so many failures, with a fixed answer and records the request's method, target, authorization and body.</summary>
    private sealed class OneAnswer : IDisposable
    {
        private readonly HttpListener listener = new();

        public OneAnswer(int status, string contentType, string body, string? header = null, string? value = null, int failures = 0)
        {
            Uri = new Uri("http://127.0.0.1:" + FreePort().ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");
            listener.Prefixes.Add(Uri.AbsoluteUri);
            listener.Start();
            Received = Serve(status, contentType, body, header, value, failures);
        }

        public Uri Uri { get; }

        /// <summary>The method, target, authorization and body of the request, once it has been answered.</summary>
        public Task<Received> Received { get; }

        public void Dispose() => listener.Close();

        private async Task<Received> Serve(int status, string contentType, string body, string? header, string? value, int failures)
        {
            for (var failure = 0; failure < failures; failure++)
            {
                var failed = await listener.GetContextAsync();
                failed.Response.StatusCode = 503;
                failed.Response.Close();
            }

            var context = await listener.GetContextAsync();
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var seen = new Received(context.Request.HttpMethod, context.Request.RawUrl ?? string.Empty, context.Request.Headers["Authorization"], await reader.ReadToEndAsync());
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Response.StatusCode = status;
            context.Response.ContentType = contentType;
            if (header is not null)
            {
                context.Response.Headers[header] = value;
            }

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

    private sealed record Received(string Method, string RawUrl, string? Authorization, string Body);
}
