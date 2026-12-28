using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// What the teams write beside their contracts, their guides and the cards of their agents, read on both forges (PRD of the portal, §12) against the answers a test holds (<see cref="LocalAnswers"/>):
/// the files of the folder, the text of one and the date of its last change, by reads alone, with the rights Foundry has already.
/// </summary>
public sealed class RepositoryFilesForgesTests : IDisposable
{
    private const string Commit = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Written = "# Premier remboursement\r\n\r\nCréez un paiement.\r\n";
    private const string AzureRepository = "/contoso/payments/_apis/git/repositories/acme-payments";

    private static readonly RepositoryFile Guide = new("01 premier.md", new RepositoryContent(new BlobId("aa11"), 48));

    private readonly Dictionary<string, (int Status, string Body)> held = [];
    private readonly LocalAnswers server;

    public RepositoryFilesForgesTests() => server = new LocalAnswers(target => held.GetValueOrDefault(target, (404, "{}")));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => server.Dispose();

    [Theory]
    [InlineData(null, "", "")]
    [InlineData("release/v2", "?ref=release%2Fv2", "&sha=release%2Fv2")]
    public async Task GitHub_gives_the_files_of_the_folder_and_the_text_of_one_with_its_last_change(string? revision, string listed, string dated)
    {
        Installed();
        held["/repos/acme/payments/contents/apis/my%20payments/guides" + listed] = (200,
            """[{"type":"file","name":"01 premier.md","sha":"aa11","size":48},{"type":"dir","name":"images.md","sha":"bb22","size":0},{"type":"file","name":"schema.png","sha":"cc33","size":9}]""");
        held["/repos/acme/payments/git/blobs/aa11"] = (200, JsonSerializer.Serialize(new { encoding = "base64", content = Lines(Marked(Written)) }));
        held["/repos/acme/payments/commits?path=apis%2Fmy%20payments%2Fguides%2F01%20premier.md" + dated + "&per_page=1"] = (200, """[{"commit":{"author":{"date":"2026-12-01T08:00:00Z"},"committer":{"date":"2026-12-20T09:30:00+01:00"}}}]""");
        var folder = OnGitHub("apis/my payments/guides", revision);

        Assert.Equal([Guide, new RepositoryFile("schema.png", new RepositoryContent(new BlobId("cc33"), 9))], await GitHub().FilesInAsync(folder, Token));
        Assert.Equal(new RepositoryText(Written, new DateTimeOffset(2026, 12, 20, 8, 30, 0, TimeSpan.Zero)), await GitHub().TextOfAsync(folder, Guide, Token));
        var asked = server.Requests.Where(request => request.Line.StartsWith("POST", StringComparison.Ordinal)).Select(request => JsonNode.Parse(request.Body)!).ToList();
        Assert.Equal(2, asked.Count);
        Assert.All(asked, token => Assert.Equal("""{"contents":"read"}""", token["permissions"]!.ToJsonString()));
        Assert.All(server.Requests.Except(server.Requests.Where(request => request.Line.Contains("/app/installations/", StringComparison.Ordinal))), read => Assert.StartsWith("GET ", read.Line, StringComparison.Ordinal));
    }

    // The card of an agent is beside a contract that may be at the root of its repository.
    [Fact]
    public async Task The_root_of_a_repository_is_a_folder_on_both_forges()
    {
        Installed();
        held["/repos/acme/payments/contents/"] = (200, """[{"type":"file","name":"agent-card.json","sha":"aa11","size":2}]""");
        held["/repos/acme/payments/git/blobs/aa11"] = (200, """{"encoding":"base64","content":"e30="}""");
        held["/repos/acme/payments/commits?path=agent-card.json&per_page=1"] = (200, """[{"commit":{"committer":{"date":"2026-12-20T09:00:00Z"}}}]""");
        Azure(AzureRepository + "/items?scopePath=%2F&recursionLevel=OneLevel", (200, """{"value":[{"objectId":"aa11","gitObjectType":"blob","path":"/agent-card.json"}]}"""));
        Azure(AzureRepository + "/items?path=%2Fagent-card.json&$format=octetStream", (200, "{}"));
        Azure(AzureRepository + "/commits?searchCriteria.itemPath=%2Fagent-card.json&searchCriteria.$top=1", (200, """{"value":[{"committer":{"date":"2026-12-20T09:00:00Z"}}]}"""));
        var written = new RepositoryText("{}", new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero));

        foreach (var (forge, root) in new[] { (GitHub(), OnGitHub(string.Empty)), (AzureDevOps(), OnAzure(string.Empty)) })
        {
            var card = Assert.Single(await forge.FilesInAsync(root, Token));
            Assert.Equal("agent-card.json", card.Name);
            Assert.Equal(written, await forge.TextOfAsync(root, card, Token));
        }
    }

    [Theory]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(422)]
    public async Task A_folder_or_a_file_GitHub_does_not_hold_is_nothing(int status)
    {
        Installed();
        held["/repos/acme/payments/contents/guides"] = held["/repos/acme/payments/git/blobs/aa11"] = (status, "{}");

        Assert.Empty(await GitHub().FilesInAsync(OnGitHub("guides"), Token));
        Assert.Null(await GitHub().TextOfAsync(OnGitHub("guides"), Guide, Token));
    }

    [Fact]
    public async Task A_repository_the_App_is_not_installed_on_has_no_guide() => Assert.Empty(await GitHub().FilesInAsync(OnGitHub("guides"), Token));

    [Fact]
    public async Task A_file_named_as_the_folder_is_no_folder()
    {
        Installed();
        held["/repos/acme/payments/contents/guides"] = (200, """{"type":"file","name":"guides","sha":"aa11","size":4}""");

        Assert.Empty(await GitHub().FilesInAsync(OnGitHub("guides"), Token));
    }

    [Fact]
    public async Task A_guide_whose_commits_GitHub_does_not_tell_has_no_date()
    {
        Installed();
        held["/repos/acme/payments/git/blobs/aa11"] = (200, JsonSerializer.Serialize(new { encoding = "base64", content = Lines(Encoding.UTF8.GetBytes(Written)) }));

        Assert.Equal(new RepositoryText(Written, null), await GitHub().TextOfAsync(OnGitHub("guides"), Guide, Token));
    }

    [Theory]
    [InlineData(403)]
    [InlineData(500)]
    public async Task A_GitHub_that_does_not_answer_is_never_an_absence(int status)
    {
        Installed();
        held["/repos/acme/payments/contents/guides"] = (status, "{}");
        held["/repos/acme/payments/git/blobs/aa11"] = (200, """{"encoding":"base64","content":"not base64!"}""");

        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(() => GitHub().FilesInAsync(OnGitHub("guides"), Token));
        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(() => GitHub().TextOfAsync(OnGitHub("guides"), Guide, Token));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("release/v2", ".versionType=branch&{0}.version=release%2Fv2")]
    [InlineData("refs/tags/v2.4.0", ".versionType=tag&{0}.version=v2.4.0")]
    [InlineData(Commit, ".versionType=commit&{0}.version=" + Commit)]
    public async Task Azure_DevOps_gives_the_files_of_the_folder_and_the_text_of_one_with_its_last_change(string? revision, string version)
    {
        string On(string parameter) => version.Length == 0 ? string.Empty : "&" + parameter + version.Replace("{0}", parameter, StringComparison.Ordinal);
        Azure(AzureRepository + "/items?scopePath=%2Fapis%2Fguides&recursionLevel=OneLevel" + On("versionDescriptor"), (200,
            """{"value":[{"objectId":"00","gitObjectType":"tree","path":"/apis/guides","isFolder":true},{"objectId":"aa11","gitObjectType":"blob","path":"/apis/guides/01 premier.md"}]}"""));
        Azure(AzureRepository + "/items?path=%2Fapis%2Fguides%2F01%20premier.md" + On("versionDescriptor") + "&$format=octetStream", (200, '\uFEFF' + Written));
        Azure(AzureRepository + "/commits?searchCriteria.itemPath=%2Fapis%2Fguides%2F01%20premier.md" + On("searchCriteria.itemVersion") + "&searchCriteria.$top=1", (200, """{"value":[{"committer":{"date":"2026-12-20T08:30:00Z"}}]}"""));
        var folder = OnAzure("apis/guides", revision);
        var listed = Guide with { Content = new RepositoryContent(new BlobId("aa11"), null) };

        Assert.Equal([listed], await AzureDevOps().FilesInAsync(folder, Token));
        Assert.Equal(new RepositoryText(Written, new DateTimeOffset(2026, 12, 20, 8, 30, 0, TimeSpan.Zero)), await AzureDevOps().TextOfAsync(folder, listed, Token));
        Assert.All(server.Requests, read => Assert.StartsWith("GET ", read.Line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    public async Task What_Azure_DevOps_does_not_hold_is_nothing(int status)
    {
        Azure(AzureRepository + "/items?scopePath=%2Fguides&recursionLevel=OneLevel", (status, "{}"));
        Azure(AzureRepository + "/items?path=%2Fguides%2F01%20premier.md&$format=octetStream", (status, "{}"));

        Assert.Empty(await AzureDevOps().FilesInAsync(OnAzure("guides"), Token));
        Assert.Null(await AzureDevOps().TextOfAsync(OnAzure("guides"), Guide, Token));
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(500)]
    public async Task An_Azure_DevOps_that_does_not_answer_is_never_an_absence(int status)
    {
        Azure(AzureRepository + "/items?scopePath=%2Fguides&recursionLevel=OneLevel", (status, "{}"));
        Azure(AzureRepository + "/items?path=%2Fguides%2F01%20premier.md&$format=octetStream", (status, "{}"));

        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(() => AzureDevOps().FilesInAsync(OnAzure("guides"), Token));
        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(() => AzureDevOps().TextOfAsync(OnAzure("guides"), Guide, Token));
    }

    [Fact]
    public async Task A_file_of_Azure_DevOps_far_longer_than_a_guide_is_never_read_whole()
    {
        Azure(AzureRepository + "/items?path=%2Fguides%2F01%20premier.md&$format=octetStream", (200, new string('a', 5_000_000)));
        Azure(AzureRepository + "/commits?searchCriteria.itemPath=%2Fguides%2F01%20premier.md&searchCriteria.$top=1", (200, "{}"));

        var read = await AzureDevOps().TextOfAsync(OnAzure("guides"), Guide, Token);

        Assert.InRange(read!.Written.Length, (RepositoryText.LongestKilobytes * 1024) + 1, (RepositoryText.LongestKilobytes + 1) * 1024);
    }

    private static RepositoryFolder OnGitHub(string path, string? revision = null) => new(new RepositoryName(Forge.GitHub, "acme/payments"), path, revision);

    private static RepositoryFolder OnAzure(string path, string? revision = null) => new(new RepositoryName(Forge.AzureDevOps, "contoso/payments/acme-payments"), path, revision);

    private static byte[] Marked(string text) => [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(text)];

    private static string Lines(byte[] bytes) => Convert.ToBase64String(bytes, Base64FormattingOptions.InsertLineBreaks);

    private void Installed()
    {
        held["/repos/acme/payments/installation"] = (200, """{"id":1,"permissions":{"contents":"write"}}""");
        held["/app/installations/1/access_tokens"] = (201, """{"token":"installation-token"}""");
    }

    /// <summary>The answer to a read of Azure DevOps, which names the version of its API.</summary>
    private void Azure(string target, (int Status, string Body) answer) => held[target + "&api-version=7.1"] = answer;

    private IRepositoryFilesForge GitHub() => GitHubAccess.Of(new Uri(server.Address), TimeSpan.FromSeconds(5), GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).BesideContracts!;

    private IRepositoryFilesForge AzureDevOps() =>
        AzureDevOpsAccess.Of(new Uri(server.Address), TimeSpan.FromSeconds(5), AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.WriteToken), "pat")).BesideContracts!;
}
