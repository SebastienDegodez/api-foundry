using System.Net;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Microcks;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// How long an answer of Microcks or of a forge may be (#1205): the contract of the HTTP API tells it as the longest text Foundry gives of what others
/// wrote. A longer one is no answer, as when the server does not answer: nothing is cut, nothing is invented.
/// </summary>
public sealed class LongestAnswerTest : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-longest-answer-");

    private const int Most = 20_000_000;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public async Task An_answer_of_Microcks_is_read_up_to_its_limit()
    {
        using var server = new LocalAnswers(200, Json(Most));

        var read = await MicrocksOf(server).GetAsync("/api/services", TestContext.Current.CancellationToken);

        Assert.NotNull(read);
    }

    [Fact]
    public async Task A_longer_answer_of_Microcks_is_no_answer()
    {
        using var server = new LocalAnswers(200, Json(Most + 1));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => MicrocksOf(server).GetAsync("/api/services", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_answer_of_a_forge_is_read_up_to_its_limit()
    {
        using var server = new LocalAnswers(200, Json(Most));

        var (_, text, _) = await AskAsync(server);

        Assert.Equal(Most, text.Length);
    }

    [Fact]
    public async Task A_longer_answer_of_a_forge_is_no_answer()
    {
        using var server = new LocalAnswers(200, Json(Most + 1));

        var refused = await Record.ExceptionAsync(() => AskAsync(server));

        Assert.True(ForgeHttp.Unanswered(refused!));
    }

    /// <summary>What a forge sends past the limit is not waited for: an answer that never ends is refused as soon as it passes it.</summary>
    [Fact]
    public async Task An_answer_of_a_forge_that_never_ends_is_left_at_its_limit()
    {
        using var server = new HttpListener();
        var address = $"http://127.0.0.1:{ClientGenerateTests.FreePort()}/";
        server.Prefixes.Add(address);
        server.Start();
        var sending = SendWithoutEndAsync(server);

        using var request = ForgeHttp.Request(HttpMethod.Get, address, [], null);
        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => new ForgeHttp(TimeSpan.FromSeconds(5)).SendAsync(request, TestContext.Current.CancellationToken));

        Assert.Equal(HttpRequestError.ConfigurationLimitExceeded, refused.HttpRequestError);
        await sending;
    }

    /// <summary>Azure DevOps gives the files of a repository in one answer, longer than any text for a very large one.</summary>
    [Fact]
    public async Task The_list_of_the_files_of_a_repository_may_be_longer()
    {
        using var server = new LocalAnswers(200, $$"""{"value":[{"gitObjectType":"blob","path":"/openapi.yaml"}],"more":{{Json(Most)}}}""");

        var files = await new AzureDevOpsContracts(AzureOf(server)).FilesOnAsync(
            new RepositoryBranch(new RepositoryName(Forge.AzureDevOps, "acme/payments/contracts"), new BranchName("main")), TestContext.Current.CancellationToken);

        Assert.Equal(["openapi.yaml"], files!.Paths);
    }

    [Theory]
    [InlineData(Most, false)]
    [InlineData(Most + 1, true)]
    public async Task A_file_of_Azure_DevOps_longer_than_Foundry_reads_is_no_answer(int length, bool refused)
    {
        using var server = new LocalAnswers(200, new string('a', length));

        var thrown = await Record.ExceptionAsync(() => AzureOf(server).GetBytesAsync("/file", TestContext.Current.CancellationToken));

        Assert.Equal(refused, thrown is AzureDevOpsUnreachableException);
    }

    /// <summary>More than the limit, and no end after it.</summary>
    private static async Task SendWithoutEndAsync(HttpListener server)
    {
        var exchange = await server.GetContextAsync();
        try
        {
            await exchange.Response.OutputStream.WriteAsync(new byte[2 * Most]);
        }
        catch (Exception left) when (left is HttpListenerException or IOException or ObjectDisposedException)
        {
            exchange.Response.Abort();
        }
    }

    private AzureDevOpsApi AzureOf(LocalAnswers server)
    {
        var token = Path.Combine(folder.FullName, "token");
        File.WriteAllText(token, "a-token");
        return new(new Uri(server.Address), Patience, AzureDevOpsToken.FromFile(token, "pat"));
    }

    private static MicrocksReads MicrocksOf(LocalAnswers server) => new(new Uri(server.Address), Patience, new MicrocksServiceAccount(null, string.Empty, string.Empty));

    private static async Task<(int Status, string Text, Uri? Location)> AskAsync(LocalAnswers server)
    {
        using var request = ForgeHttp.Request(HttpMethod.Get, server.Address + "/repos", [], null);
        return await new ForgeHttp(Patience).SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>A JSON text of this many characters.</summary>
    private static string Json(int length) => $"\"{new string('a', length - 2)}\"";
}
