using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>A pull request asked of Foundry is closed at the address it was asked at, followed by the identifier its opening gave (#1207).</summary>
public sealed class ClosedPullRequestsApiTest : IDisposable
{
    private const string Claire = "payments-team";
    private const string Folder = "/api/team-folder/confidence-threshold/pull-request";

    private readonly TeamSpaceDoublesHost host = new();

    public void Dispose() => host.Dispose();

    [Theory]
    [InlineData("/api/proposals/p-1/pull-request")]
    [InlineData("/api/audits/correction/pull-request")]
    [InlineData("/api/traffic/divergences/contract-update/pull-request")]
    [InlineData("/api/team-folder/dictionaries/pastry-names.csv/pull-request")]
    [InlineData(Folder)]
    [InlineData("/api/team-folder/memory/pull-request")]
    [InlineData("/api/team-folder/dictionary-value/pull-request")]
    [InlineData("/api/team-folder/settings/pull-request")]
    public async Task A_pull_request_is_closed_at_the_address_it_was_asked_at(string asked)
    {
        var id = await OpenedAsync();

        using var closed = await host.SendAsync(HttpMethod.Delete, $"{asked}/{id}", Claire);
        using var twice = await host.SendAsync(HttpMethod.Delete, $"{asked}/{id}", Claire);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (closed.StatusCode, twice.StatusCode));
        Assert.Equal(["43", "43"], host.Closings.Closed);
    }

    [Fact]
    public async Task A_pull_request_the_team_space_did_not_open_is_not_found()
    {
        var id = await OpenedAsync();

        using var unknown = await host.SendAsync(HttpMethod.Delete, $"{Folder}/never-opened", Claire);
        using var ofAnother = await host.SendAsync(HttpMethod.Delete, $"{Folder}/{id}", "claims-team");

        Assert.Equal(["never-opened"], (await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "PullRequestNotFound")).GetProperty("parameters").Strings());
        await ofAnother.AssertRefusedAsync(HttpStatusCode.NotFound, "PullRequestNotFound");
        Assert.Empty(host.Closings.Closed);
    }

    [Fact]
    public async Task A_merged_pull_request_is_refused_with_its_address()
    {
        var id = await OpenedAsync();
        host.Closings.Merged = true;

        using var refused = await host.SendAsync(HttpMethod.Delete, $"{Folder}/{id}", Claire);

        var refusal = await refused.AssertRefusedAsync(HttpStatusCode.Conflict, "PullRequestMerged");
        Assert.Equal(["https://github.com/payments/order-api/pull/43"], refusal.GetProperty("parameters").Strings());
        Assert.Contains("https://github.com/payments/order-api/pull/43", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    // Closed without its branch deleted, the same change could not be asked again.
    [Fact]
    public async Task A_pull_request_is_closed_though_the_caller_leaves()
    {
        var id = await OpenedAsync();
        using CancellationTokenSource leaves = new();
        using var client = host.CreateClient();
        using var call = new HttpRequestMessage(HttpMethod.Delete, $"{Folder}/{id}");
        call.Headers.Add(TestIdentity.Header, Claire);
        host.Closings.WhenAsked = leaves.Cancel;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.SendAsync(call, leaves.Token));

        for (var tries = 0; tries < 100 && host.Closings.Closed.Count == 0; tries++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(["43"], host.Closings.Closed);
    }

    /// <summary>The identifier of a pull request opened, as its opening gives it.</summary>
    private async Task<string> OpenedAsync()
    {
        using var opened = await host.SendAsync(HttpMethod.Post, Folder, Claire, new { threshold = "0.90", repository = "payments/order-api", @base = "main" });
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        return (await opened.JsonAsync()).GetProperty("id").GetString()!;
    }
}
