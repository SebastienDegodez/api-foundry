using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// How a pull request Foundry opened is closed on GitHub and Azure DevOps (#1207), against a loopback forge that answers what each test says and
/// keeps what it was asked: closed without being merged, its branch deleted only while it holds the commit Foundry pushed.
/// </summary>
public sealed class ClosingPullRequestsTests : IDisposable
{
    private const string Pushed = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678";
    private const string Another = "ffffffffffffffffffffffffffffffffffffffff";
    private const string GitHubPull = "/repos/payments/order-api/pulls/7";
    private const string GitHubBranch = "/repos/payments/order-api/git/refs/heads/foundry/change";
    private const string GitHubHead = "/repos/payments/order-api/git/ref/heads/foundry/change";
    private const string AzurePull = "/contoso/Payments/_apis/git/repositories/repo-id/pullrequests/7";
    private const string AzureRefs = "/contoso/Payments/_apis/git/repositories/repo-id/refs";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("closing-pull-requests-");
    private readonly LoopbackForge forge = new();
    private readonly CollectedForgeLog log = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        forge.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task An_open_pull_request_is_closed_on_GitHub_and_its_branch_deleted()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("open", false));
        forge.Answers("PATCH " + GitHubPull, 200, Pull("closed", false));
        forge.Answers("GET " + GitHubHead, 200, Head(Pushed));
        forge.Answers("DELETE " + GitHubBranch, 204, "");

        Assert.True(await GitHub().CloseAsync(OnGitHub, Token));

        Assert.Equal(["GET " + GitHubPull, "PATCH " + GitHubPull + " {\"state\":\"closed\"}", "GET " + GitHubHead, "DELETE " + GitHubBranch], forge.Asked("/pulls/", "/git/"));
        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task A_pull_request_closed_on_GitHub_already_is_not_closed_again()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("closed", false));

        Assert.True(await GitHub().CloseAsync(OnGitHub, Token));

        Assert.Equal(["GET " + GitHubPull, "GET " + GitHubHead], forge.Asked("/pulls/", "/git/"));
        Assert.Empty(log.Lines);
    }

    // Its branch deleted, the same change may be asked again: another pull request then lives on a branch of the same name.
    [Fact]
    public async Task The_branch_of_a_pull_request_closed_already_is_deleted_when_it_stayed_and_kept_when_it_holds_another_commit()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("closed", false));
        forge.Answers("DELETE " + GitHubBranch, 204, "");

        forge.Answers("GET " + GitHubHead, 200, Head(Another));
        Assert.True(await GitHub().CloseAsync(OnGitHub, Token));
        Assert.DoesNotContain("DELETE " + GitHubBranch, forge.Asked("/git/"));

        forge.Answers("GET " + GitHubHead, 200, Head(Pushed));
        Assert.True(await GitHub().CloseAsync(OnGitHub, Token));
        Assert.Contains("DELETE " + GitHubBranch, forge.Asked("/git/"));
    }

    // Asked again, the closing ends: the pull request is closed already, its branch is read again.
    [Fact]
    public async Task A_branch_GitHub_does_not_let_read_leaves_the_closing_to_be_asked_again()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("open", false));
        forge.Answers("PATCH " + GitHubPull, 200, Pull("closed", false));
        forge.Answers("GET " + GitHubHead, 503, "{}");

        await Assert.ThrowsAsync<ForgeUnavailableException>(() => GitHub().CloseAsync(OnGitHub, Token).AsTask());
    }

    [Fact]
    public async Task A_forge_Foundry_is_not_connected_to_closes_nothing()
    {
        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<ForgeUnavailableException>(() => new NoGitHub().CloseAsync(OnGitHub, Token).AsTask())).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(() => new NoAzureDevOps().CloseAsync(OnAzureDevOps, Token).AsTask())).Forge);
    }

    [Fact]
    public async Task A_pull_request_merged_on_GitHub_is_left_as_it_is()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("closed", true));

        Assert.False(await GitHub().CloseAsync(OnGitHub, Token));

        Assert.Equal(["GET " + GitHubPull], forge.Asked("/pulls/", "/git/"));
    }

    [Fact]
    public async Task A_pull_request_merged_on_GitHub_while_it_is_being_closed_is_said_merged()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("open", false));
        forge.Answers("PATCH " + GitHubPull, 200, Pull("closed", true));

        Assert.False(await GitHub().CloseAsync(OnGitHub, Token));

        Assert.DoesNotContain(forge.Asked("/git/"), asked => asked.StartsWith("DELETE", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_branch_a_person_pushed_to_on_GitHub_is_kept()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("open", false));
        forge.Answers("PATCH " + GitHubPull, 200, Pull("closed", false));
        forge.Answers("GET " + GitHubHead, 200, Head(Another));

        Assert.True(await GitHub().CloseAsync(OnGitHub, Token));

        Assert.Equal(["GET " + GitHubHead], forge.Asked("/git/"));
    }

    [Theory]
    [InlineData(403, "403")]
    [InlineData(503, "did not answer")]
    public async Task A_branch_GitHub_does_not_delete_is_told_and_the_pull_request_is_closed(int status, string told)
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("open", false));
        forge.Answers("PATCH " + GitHubPull, 200, Pull("closed", false));
        forge.Answers("GET " + GitHubHead, 200, Head(Pushed));
        forge.Answers("DELETE " + GitHubBranch, status, "{}");

        Assert.True(await GitHub().CloseAsync(OnGitHub, Token));

        var line = Assert.Single(log.Lines);
        Assert.Contains("foundry/change", line, StringComparison.Ordinal);
        Assert.Contains(told, line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_closing_GitHub_forbids_names_the_permission_it_lacks()
    {
        forge.Answers("GET " + GitHubPull, 200, Pull("open", false));
        forge.Answers("PATCH " + GitHubPull, 403, "{\"message\":\"Resource not accessible by integration\"}");

        var refused = await Assert.ThrowsAsync<ForgePermissionMissingException>(() => GitHub().CloseAsync(OnGitHub, Token).AsTask());

        Assert.Equal("pull_requests:write", refused.Permission);
    }

    [Fact]
    public async Task An_active_pull_request_is_abandoned_on_Azure_DevOps_and_its_branch_deleted_from_the_commit_Foundry_pushed()
    {
        forge.Answers("GET " + AzurePull, 200, "{\"status\":\"active\"}");
        forge.Answers("PATCH " + AzurePull, 200, "{\"status\":\"abandoned\"}");
        forge.Answers("POST " + AzureRefs, 200, "{\"value\":[{\"success\":true}]}");

        Assert.True(await AzureDevOps().CloseAsync(OnAzureDevOps, Token));

        Assert.Equal(
            ["GET " + AzurePull, "PATCH " + AzurePull + " {\"status\":\"abandoned\"}",
                "POST " + AzureRefs + " [{\"name\":\"refs/heads/foundry/change\",\"oldObjectId\":\"" + Pushed + "\",\"newObjectId\":\"" + new string('0', 40) + "\"}]"],
            forge.Asked("/pullrequests/", "/refs"));
        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task A_pull_request_abandoned_on_Azure_DevOps_already_is_not_abandoned_again()
    {
        forge.Answers("GET " + AzurePull, 200, "{\"status\":\"abandoned\"}");
        forge.Answers("POST " + AzureRefs, 200, "{\"value\":[{\"success\":true}]}");

        Assert.True(await AzureDevOps().CloseAsync(OnAzureDevOps, Token));

        Assert.DoesNotContain(forge.Asked("/pullrequests/"), asked => asked.StartsWith("PATCH", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("completed", null)]
    [InlineData("active", "completed")]
    public async Task A_pull_request_completed_on_Azure_DevOps_is_left_as_it_is(string read, string? written)
    {
        forge.Answers("GET " + AzurePull, 200, $$"""{"status":"{{read}}"}""");
        forge.Answers("PATCH " + AzurePull, 200, $$"""{"status":"{{written}}"}""");

        Assert.False(await AzureDevOps().CloseAsync(OnAzureDevOps, Token));

        Assert.Empty(forge.Asked("/refs"));
    }

    [Theory]
    [InlineData(200, "{\"value\":[{\"success\":false,\"updateStatus\":\"staleOldObjectId\"}]}", "staleOldObjectId")]
    [InlineData(403, "{}", "403")]
    [InlineData(503, "{}", "did not answer")]
    public async Task A_branch_Azure_DevOps_does_not_delete_is_told_and_the_pull_request_is_closed(int status, string body, string told)
    {
        forge.Answers("GET " + AzurePull, 200, "{\"status\":\"active\"}");
        forge.Answers("PATCH " + AzurePull, 200, "{\"status\":\"abandoned\"}");
        forge.Answers("POST " + AzureRefs, status, body);

        Assert.True(await AzureDevOps().CloseAsync(OnAzureDevOps, Token));

        var line = Assert.Single(log.Lines);
        Assert.Contains("foundry/change", line, StringComparison.Ordinal);
        Assert.Contains(told, line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_closing_Azure_DevOps_forbids_names_the_permission_it_lacks()
    {
        forge.Answers("GET " + AzurePull, 200, "{\"status\":\"active\"}");
        forge.Answers("PATCH " + AzurePull, 403, "{}");

        await Assert.ThrowsAsync<ForgePermissionMissingException>(() => AzureDevOps().CloseAsync(OnAzureDevOps, Token).AsTask());
    }

    private static PullRequestLocation OnGitHub => On(Forge.GitHub, "payments/order-api");

    private static PullRequestLocation OnAzureDevOps => On(Forge.AzureDevOps, "contoso/Payments/order-api");

    private static PullRequestLocation On(Forge forge, string repository) => new(
        new PullRequestBranches(RepositoryBranch.Of(forge, repository, "main"), new BranchName("foundry/change")),
        new Uri("https://forge.example/pull/7"), new PullRequestPin("7", new MergeCommit(Pushed)));

    private static string Pull(string state, bool merged) =>
        $$"""{"number":7,"state":"{{state}}","merged":{{(merged ? "true" : "false")}},"head":{"sha":"{{Pushed}}"} }""";

    private static string Head(string commit) => $$"""{"object":{"sha":"{{commit}}"} }""";

    private GitHubPullRequestMerges GitHub()
    {
        forge.Answers("GET /repos/payments/order-api/installation", 200, "{\"id\":1,\"permissions\":{\"contents\":\"write\",\"pull_requests\":\"write\"}}");
        forge.Answers("POST /app/installations/1/access_tokens", 201, "{\"token\":\"tok\"}");
        using var pair = RSA.Create(2048);
        var file = Path.Combine(folder.FullName, "app.pem");
        File.WriteAllText(file, pair.ExportRSAPrivateKeyPem());
        return new GitHubPullRequestMerges(new GitHubApp(new GitHubApi(forge.Uri, TimeSpan.FromSeconds(5)), GitHubAppKey.FromFile("1", file), TimeProvider.System), log);
    }

    private AzureDevOpsPullRequestMerges AzureDevOps()
    {
        forge.Answers("GET /contoso/Payments/_apis/git/repositories/order-api", 200, "{\"id\":\"repo-id\",\"project\":{\"id\":\"project-id\"}}");
        var file = Path.Combine(folder.FullName, "token");
        File.WriteAllText(file, "secret-token");
        return new AzureDevOpsPullRequestMerges(new AzureDevOpsApi(forge.Uri, TimeSpan.FromSeconds(5), AzureDevOpsToken.FromFile(file, "pat")), log);
    }

    private sealed class CollectedForgeLog : IForgeLog
    {
        public List<string> Lines { get; } = [];

        public void Info(string message) => Lines.Add(message);

        public void Warn(string message) => Lines.Add(message);
    }

    /// <summary>A loopback forge: each method and path answers what a test said, 404 otherwise, and is kept with its body.</summary>
    private sealed class LoopbackForge : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Dictionary<string, (int Status, string Body)> answers = [];
        private readonly List<string> asked = [];

        public LoopbackForge()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Uri = new Uri("http://127.0.0.1:" + ((IPEndPoint)probe.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");
            probe.Stop();
            listener.Prefixes.Add(Uri.AbsoluteUri);
            listener.Start();
            _ = ServeAsync();
        }

        public Uri Uri { get; }

        public void Answers(string request, int status, string body) => answers[request] = (status, body);

        /// <summary>The requests whose path holds one of these parts, in their order.</summary>
        public IReadOnlyList<string> Asked(params string[] parts) => [.. asked.Where(request => parts.Any(part => request.Contains(part, StringComparison.Ordinal)))];

        public void Dispose() => listener.Close();

        private async Task ServeAsync()
        {
            while (listener.IsListening)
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

                using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                var body = await reader.ReadToEndAsync();
                var request = context.Request.HttpMethod + " " + context.Request.Url!.AbsolutePath;
                asked.Add(body.Length == 0 ? request : request + " " + body);
                var (status, text) = answers.GetValueOrDefault(request, (404, "{}"));
                context.Response.StatusCode = status;
                context.Response.ContentType = "application/json";
                if (text.Length > 0)
                {
                    await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(text));
                }

                context.Response.Close();
            }
        }
    }
}
